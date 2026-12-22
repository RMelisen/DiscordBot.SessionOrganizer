using ProjectSYNCS.Data;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// Counts the cailloux someone gave to the jar (<c>/jar give</c>), for the « Mécène » badge and the
/// « Mécènes » leaderboard tab. The jar is its only caller, on purpose (owner's call): being a patron
/// means giving to everyone, not buying for yourself. Before 7.73.0 every sink that leaves the
/// economy counted too; what it added then stays in the totals.
/// </summary>
/// <remarks>
/// Writes the totals + buckets pair behind /leaderboard (<see cref="MemberXp"/> and today's
/// <see cref="MemberDailyStat"/>). Never saves, like <see cref="EconomyLog.AddAsync"/>: the
/// action's own save carries it, so a refused or failed spend counts nothing.
/// </remarks>
public static class Patronage
{
    public static async Task AddAsync(AppDbContext db, ulong guildId, ulong userId, long amount, DateTimeOffset now)
    {
        if (amount <= 0) return;

        var total = await db.FindOrAddAsync(r => r.GuildId == guildId && r.UserId == userId,
            () => new MemberXp { GuildId = guildId, UserId = userId });
        total.CaillouxSpent += amount;

        var day = AppTime.DayKey(now);
        var bucket = await db.FindOrAddAsync(r => r.GuildId == guildId && r.UserId == userId && r.Day == day,
            () => new MemberDailyStat { GuildId = guildId, UserId = userId, Day = day });
        bucket.CaillouxSpent += amount;
    }
}
