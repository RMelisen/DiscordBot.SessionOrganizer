using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>Which metric the leaderboard is ranking by.</summary>
/// <remarks>
/// Several views over one row rather than several leaderboards: the numbers all live
/// on MemberXp (Collections excepted, ranked from the inventory's tables), so switching
/// view is a re-order, not a different query shape.
/// </remarks>
public enum LeaderboardView
{
    /// <summary>Total XP earned — the original ranking.</summary>
    Xp,
    /// <summary>Reactions added.</summary>
    Reactions,
    /// <summary>Eligible minutes spent in voice.</summary>
    Voice,
    /// <summary>Collection sets completed (discoveries and turn-ins) — read from InventoryService, not here.</summary>
    Collections,
    /// <summary>Cailloux given to the jar (Helpers/Economy/Patronage).</summary>
    Patrons,
    /// <summary>
    /// The Plynlings' hidden score (PlynlingScore): ranks Plynlings, not people, read from PlynlingService.
    /// Only ever in custom-ids, never stored; appended last like the rest.
    /// </summary>
    Plynlings,
}

/// <summary>One person's standing, carrying every metric the views rank by.</summary>
public readonly record struct MemberTally(ulong UserId, long TotalXp, long ReactionsUsed, long VoiceMinutes, long Completions = 0, long CaillouxSpent = 0)
{
    public int Level => LevelCurve.LevelForXp(TotalXp);

    /// <summary>The number this row is ranked and rendered by, for a given view.</summary>
    public long ValueFor(LeaderboardView view) => view switch
    {
        LeaderboardView.Reactions => ReactionsUsed,
        LeaderboardView.Voice => VoiceMinutes,
        LeaderboardView.Collections => Completions,
        LeaderboardView.Patrons => CaillouxSpent,
        _ => TotalXp,
    };
}

/// <summary>Where one person sits in the ranking, and their raw numbers.</summary>
public readonly record struct XpRank(int Rank, long TotalXp, int Level);

// Persists XP. Deliberately dumb, like BotFeedbackService/EmoteStatsService: it
// records what it's told and reads it back. Deciding *whether* XP should be granted —
// cooldowns, which signals count, the bot-interaction bonus — belongs to XpTracker,
// which is the piece that watches the gateway.
//
// Transient, like every other service wrapping AppDbContext.
public class XpService
{
    private readonly AppDbContext _db_context;

    public XpService(AppDbContext db_context)
    {
        _db_context = db_context;
    }

    /// <summary>
    /// The last day before <paramref name="beforeDay"/> (an <c>AppTime.DayKey</c>) on which they did
    /// anything that leaves a trace: XP, a reaction, a voice minute. Null when there is none.
    /// For « ça faisait longtemps » (<see cref="LongAbsence"/>). Days are ints, so it filters in SQL.
    /// </summary>
    public Task<int?> LastActiveDayBeforeAsync(ulong guildId, ulong userId, int beforeDay) =>
        _db_context.MemberDailyStats.AsNoTracking()
            .Where(x => x.GuildId == guildId && x.UserId == userId && x.Day < beforeDay
                        && (x.XpEarned > 0 || x.ReactionsUsed > 0 || x.VoiceMinutes > 0))
            .MaxAsync(x => (int?)x.Day);

    /// <summary>
    /// Adds XP to the (guild, user) row, creating it if needed. Returns the level
    /// before and after the grant, so the caller can detect a crossed threshold
    /// without a second read.
    /// </summary>
    public async Task<(int OldLevel, int NewLevel)> AddXpAsync(ulong guildId, ulong userId, long amount)
    {
        var result = await AdjustXpAsync(guildId, userId, amount);
        return (result.OldLevel, result.NewLevel);
    }

    /// <summary>
    /// Moves a person's XP by <paramref name="delta"/>, which may be negative, and
    /// reports where they ended up. Both the all-time total and today's bucket are
    /// clamped at zero.
    /// </summary>
    /// <remarks>
    /// The earning paths go through <see cref="AddXpAsync"/>, which is this method with
    /// its return value narrowed — one implementation, so a manual adjustment and an
    /// earned grant can never write the two tables differently. The clamp is inert for
    /// the positive amounts every earning path passes.
    ///
    /// Today's bucket moves too, so a manual adjustment shows up in
    /// <c>/leaderboard</c>'s rolling windows rather than only in all-time. Clamping it
    /// separately means removing more than was earned today leaves the window at zero
    /// instead of going negative — the totals and the buckets already do not sum to
    /// each other by design, so this costs nothing that was ever guaranteed.
    /// </remarks>
    public async Task<(int OldLevel, int NewLevel, long NewTotal)> AdjustXpAsync(
        ulong guildId, ulong userId, long delta)
    {
        var row = await GetOrCreateAsync(guildId, userId);
        var oldLevel = LevelCurve.LevelForXp(row.TotalXp);

        row.TotalXp = Math.Max(0, row.TotalXp + delta);

        var bucket = await GetOrCreateDailyAsync(guildId, userId);
        bucket.XpEarned = Math.Max(0, bucket.XpEarned + delta);

        await _db_context.SaveChangesAsync();

        return (oldLevel, LevelCurve.LevelForXp(row.TotalXp), row.TotalXp);
    }

    /// <summary>
    /// Adds eligible voice minutes to a person's all-time total and to today's bucket,
    /// and returns how many minutes today's bucket held <em>before</em> this call.
    /// </summary>
    /// <remarks>
    /// That return value is what <see cref="Helpers.VoiceXpCurve"/> tapers on, so the
    /// caller gets it from the same round trip that records the minutes — no second
    /// read, and no way for the figure the rate was computed from to differ from the
    /// one that was stored.
    /// </remarks>
    public async Task<long> AddVoiceMinutesAsync(ulong guildId, ulong userId, long minutes)
    {
        var row = await GetOrCreateAsync(guildId, userId);
        row.VoiceMinutes += minutes;

        var bucket = await GetOrCreateDailyAsync(guildId, userId);
        var before = bucket.VoiceMinutes;
        bucket.VoiceMinutes += minutes;

        await _db_context.SaveChangesAsync();
        return before;
    }

    /// <summary>
    /// The guild's ranking for one view, highest first. Returns the whole ranking;
    /// callers page it themselves, like EmoteStatsService/BotFeedbackService.
    /// </summary>
    /// <remarks>
    /// Ordering is applied in memory because the metric is chosen at runtime and the
    /// row count is one per member who has ever earned anything — far below the size
    /// where that matters, and the same shape EmoteStatsService already uses. Rows
    /// scoring zero on the chosen metric are dropped: a row exists for anyone who earned XP,
    /// reacted or spent cailloux, and most of them have never touched a voice channel.
    ///
    /// All-time reads the totals; a window sums the daily buckets. The two are not
    /// interchangeable — see MemberDailyStat — and a windowed tally deliberately
    /// carries no meaningful level, since a level is a property of the lifetime total.
    /// </remarks>
    public async Task<List<MemberTally>> GetRankingAsync(
        ulong guildId, LeaderboardView view, StatsPeriod period)
    {
        var tallies = period == StatsPeriod.AllTime
            ? await AllTimeTalliesAsync(guildId)
            : await WindowTalliesAsync(guildId, period);

        return tallies
            .Where(t => t.ValueFor(view) > 0)
            // Ties break on ascending user id, the same rule GetRankAsync counts by, so
            // a rank shown in one place never disagrees with the row it points at.
            .OrderByDescending(t => t.ValueFor(view))
            .ThenBy(t => t.UserId)
            .ToList();
    }

    private async Task<IEnumerable<MemberTally>> AllTimeTalliesAsync(ulong guildId)
    {
        var rows = await _db_context.MemberXps
            .Where(x => x.GuildId == guildId)
            .ToListAsync();

        return rows.Select(x => new MemberTally(x.UserId, x.TotalXp, x.ReactionsUsed, x.VoiceMinutes, CaillouxSpent: x.CaillouxSpent));
    }

    private async Task<IEnumerable<MemberTally>> WindowTalliesAsync(ulong guildId, StatsPeriod period)
    {
        // Inclusive lower bound: 6 days ago plus today is a week. Day is an int, so
        // unlike every DateTimeOffset window in this project this really is filtered
        // by the database rather than in memory.
        var since = AppTime.KeyDaysAgo(period == StatsPeriod.Week ? 6 : 29);

        var buckets = await _db_context.MemberDailyStats
            .Where(b => b.GuildId == guildId && b.Day >= since)
            .ToListAsync();

        return buckets
            .GroupBy(b => b.UserId)
            .Select(g => new MemberTally(
                g.Key,
                g.Sum(b => b.XpEarned),
                g.Sum(b => b.ReactionsUsed),
                g.Sum(b => b.VoiceMinutes),
                CaillouxSpent: g.Sum(b => b.CaillouxSpent)));
    }

    private async Task<MemberXp> GetOrCreateAsync(ulong guildId, ulong userId)
    {
        var row = await _db_context.MemberXps
            .FirstOrDefaultAsync(x => x.GuildId == guildId && x.UserId == userId);

        if (row is null)
        {
            row = new MemberXp { GuildId = guildId, UserId = userId };
            _db_context.MemberXps.Add(row);
        }
        return row;
    }

    // Today's bucket for this member. Always written in the same call as the totals
    // above, so every bucketed member necessarily has a MemberXp row.
    private async Task<MemberDailyStat> GetOrCreateDailyAsync(ulong guildId, ulong userId)
    {
        var day = AppTime.TodayKey;

        var row = await _db_context.MemberDailyStats
            .FirstOrDefaultAsync(b => b.GuildId == guildId && b.UserId == userId && b.Day == day);

        if (row is null)
        {
            row = new MemberDailyStat { GuildId = guildId, UserId = userId, Day = day };
            _db_context.MemberDailyStats.Add(row);
        }
        return row;
    }

    /// <summary>
    /// One person's rank, matching the position <see cref="GetRankingAsync"/> would
    /// show them at. Ties are broken by ascending user id in both places, so the
    /// number in a leaderboard footer never disagrees with the row it points at —
    /// a plain "how many people have more XP, plus one" would silently drift apart
    /// from the ranking's own ordering the moment two totals tie exactly.
    /// </summary>
    public async Task<XpRank?> GetRankAsync(ulong guildId, ulong userId)
    {
        var row = await _db_context.MemberXps
            .FirstOrDefaultAsync(x => x.GuildId == guildId && x.UserId == userId);
        // 0 XP is unranked, as the XP leaderboard leaves it out: a jar gift (Patronage) or a reaction
        // creates this row without earning anything.
        if (row is null || row.TotalXp == 0) return null;

        var ahead = await _db_context.MemberXps.CountAsync(x =>
            x.GuildId == guildId
            && (x.TotalXp > row.TotalXp || (x.TotalXp == row.TotalXp && x.UserId < row.UserId)));

        return new XpRank(ahead + 1, row.TotalXp, LevelCurve.LevelForXp(row.TotalXp));
    }

    /// <summary>Everyone in this guild who has reached <paramref name="level"/> (the level roles).</summary>
    /// <summary>
    /// Everyone in this guild whose level is at least <paramref name="from"/> and below
    /// <paramref name="until"/> (no end when null): one level tier's band.
    /// </summary>
    public async Task<HashSet<ulong>> GetMembersInLevelBandAsync(ulong guildId, int from, int? until)
    {
        // Level 0 is everyone, row or not; a tier never sits there (its option starts at 1).
        long low = Math.Max(1, LevelCurve.ThresholdForLevel(from));
        long high = until is { } u ? LevelCurve.ThresholdForLevel(u) : long.MaxValue;
        var ids = await _db_context.MemberXps.AsNoTracking()
            .Where(x => x.GuildId == guildId && x.TotalXp >= low && x.TotalXp < high)
            .Select(x => x.UserId)
            .ToListAsync();
        return ids.ToHashSet();
    }

    // The levels of a handful of people (/teams' balanced mode). Anyone without a row is level 0.
    public async Task<Dictionary<ulong, int>> GetLevelsAsync(ulong guildId, IReadOnlyCollection<ulong> userIds)
    {
        // The guild's rows, filtered in memory: one small server, and it keeps the converted ulong
        // out of an IN clause.
        var rows = await _db_context.MemberXps.AsNoTracking()
            .Where(x => x.GuildId == guildId)
            .Select(x => new { x.UserId, x.TotalXp })
            .ToListAsync();
        var wanted = userIds.ToHashSet();
        return rows.Where(r => wanted.Contains(r.UserId))
            .ToDictionary(r => r.UserId, r => LevelCurve.LevelForXp(r.TotalXp));
    }
}
