using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

// Not stored. Each action checks in its own order (see the method), not in the order of this list.
public enum GardenOutcome
{
    Done, NotOwner, UnknownPlot, Locked, WrongType, Busy, NotReady, Idle, TooPoor, MaxSize,
    OwnGarden, AlreadyHelpedToday, HelpsFull, Bot,
    AlreadyReady,   // a help on a crop that is already ripe
    Stale,          // a purchase or an enlargement confirmed at a price that is no longer the next one; nothing charged
}

// A garden as shown: the profile, its plots by slot, and for each plot the neighbours who helped its
// current sowing.
public sealed record GardenView(GardenProfile Profile, IReadOnlyList<GardenPlot> Plots, IReadOnlyDictionary<int, IReadOnlyList<ulong>> HelpersByPlot);

public sealed record HarvestLine(string ProductKey, int Units, long Xp);

// Spent is what an accepted purchase cost (0 otherwise). NewLevel is the actor's new garden level when
// the action raised it, else 0. View is the garden acted on, after the change (null if it has none).
public sealed record GardenResult(GardenOutcome Outcome, GardenView? View, IReadOnlyList<HarvestLine> Harvested, long Spent, int NewLevel);

/// <summary>
/// Le potager: every garden action, each one unit of work through <see cref="EconomySave.RetryAsync"/>
/// (the profile's and plot's <c>Version</c>, the wallet's balance and the inventory rows are concurrency
/// tokens, the help's unique index the other race: a lost race re-runs and finds the new state).
/// Transient, it wraps AppDbContext. Logs the dashboard's garden metrics itself; the neighbour badge,
/// like any Discord-side effect, is the caller's, after the save.
/// </summary>
public class GardenService
{
    private readonly AppDbContext _db;

    private static readonly IReadOnlyList<HarvestLine> NoHarvest = Array.Empty<HarvestLine>();

    public GardenService(AppDbContext db) => _db = db;

    // ---- Reading -------------------------------------------------------------------------------

    /// <summary>The person's garden, created on first sight with a free size-1 Potager in slot 1.</summary>
    public Task<GardenView> GetOrStartAsync(ulong guildId, ulong userId, DateTimeOffset now) =>
        EconomySave.RetryAsync(_db, () => GetOrStartOnceAsync(guildId, userId));

    private async Task<GardenView> GetOrStartOnceAsync(ulong guildId, ulong userId)
    {
        await ProfileAsync(guildId, userId);
        var hadPlots = await _db.GardenPlots.AnyAsync(p => p.GuildId == guildId && p.UserId == userId);
        if (!hadPlots)
            _db.GardenPlots.Add(new GardenPlot { GuildId = guildId, UserId = userId, Slot = 1, TypeKey = GardenCatalog.StarterType, Size = 1 });
        if (_db.ChangeTracker.HasChanges()) await _db.SaveChangesAsync();
        return (await ViewAsync(guildId, userId))!;
    }

    /// <summary>Someone's garden without creating it: null when they have none.</summary>
    public Task<GardenView?> PeekAsync(ulong guildId, ulong userId, DateTimeOffset now) => ViewAsync(guildId, userId);

    // ---- Sowing and harvesting -----------------------------------------------------------------

    // Sowing costs the seed price (GardenRules.SeedPrice), which depends on the plot's size. expectedSize
    // is the size the sow menu priced (null: the plot's own, as in the checks); a plot enlarged since, or a
    // menu drawn before seeds were charged (-1), is Stale and charges nothing.
    public Task<GardenResult> SowAsync(ulong guildId, ulong userId, int plotId, string productKey, DateTimeOffset now, int? expectedSize = null) =>
        EconomySave.RetryAsync(_db, () => SowOnceAsync(guildId, userId, plotId, productKey, now, expectedSize));

    private async Task<GardenResult> SowOnceAsync(ulong guildId, ulong userId, int plotId, string productKey, DateTimeOffset now, int? expectedSize)
    {
        if (await OwnPlotAsync(guildId, userId, plotId) is not { } plot) return await RefusedAsync(GardenOutcome.NotOwner, guildId, userId);
        var profile = await ProfileAsync(guildId, userId);
        if (GardenCatalog.Product(productKey) is not { } product || !product.Types.Contains(plot.TypeKey))
            return await RefusedAsync(GardenOutcome.WrongType, guildId, userId);
        if (product.UnlockLevel > GardenRules.LevelFor(profile.Xp)) return await RefusedAsync(GardenOutcome.Locked, guildId, userId);
        if (plot.CropKey is not null) return await RefusedAsync(GardenOutcome.Busy, guildId, userId);
        if (expectedSize is { } shown && shown != plot.Size) return await RefusedAsync(GardenOutcome.Stale, guildId, userId);

        var type = GardenCatalog.Type(plot.TypeKey)!;
        var price = GardenRules.SeedPrice(product, type, plot.Size);
        var wallet = await PebbleService.GetOrCreateWalletAsync(_db, guildId, userId);
        if (wallet.Balance < price) return await RefusedAsync(GardenOutcome.TooPoor, guildId, userId);

        wallet.Balance -= price;
        plot.CropKey = product.Key;
        plot.SownAt = now;
        plot.ReadyAt = GardenRules.ReadyAt(product, now);
        plot.Units = GardenRules.Units(product, type, plot.Size);
        plot.Sowing++;
        plot.Helps = 0;
        await EconomyLog.AddAsync(_db, guildId, EconomyLog.SpendGarden, price, now);
        Ledger(guildId, userId, GardenEntryKind.Seed, product.Key, plot.TypeKey, plot.Id, 0, price, now);
        await _db.SaveChangesAsync();
        return new(GardenOutcome.Done, await ViewAsync(guildId, userId), NoHarvest, price, 0);
    }

    public Task<GardenResult> HarvestAsync(ulong guildId, ulong userId, int plotId, DateTimeOffset now) =>
        EconomySave.RetryAsync(_db, () => HarvestOnceAsync(guildId, userId, plotId, now));

    private async Task<GardenResult> HarvestOnceAsync(ulong guildId, ulong userId, int plotId, DateTimeOffset now)
    {
        if (await OwnPlotAsync(guildId, userId, plotId) is not { } plot) return await RefusedAsync(GardenOutcome.NotOwner, guildId, userId);
        if (plot.CropKey is null) return await RefusedAsync(GardenOutcome.Idle, guildId, userId);
        if (!GardenRules.IsReady(plot.ReadyAt, now)) return await RefusedAsync(GardenOutcome.NotReady, guildId, userId);
        return await CollectAsync(guildId, userId, new[] { plot }, now);
    }

    public Task<GardenResult> HarvestAllAsync(ulong guildId, ulong userId, DateTimeOffset now) =>
        EconomySave.RetryAsync(_db, () => HarvestAllOnceAsync(guildId, userId, now));

    private async Task<GardenResult> HarvestAllOnceAsync(ulong guildId, ulong userId, DateTimeOffset now)
    {
        var plots = await _db.GardenPlots.Where(p => p.GuildId == guildId && p.UserId == userId).ToListAsync();
        var ready = plots.Where(p => p.CropKey is not null && GardenRules.IsReady(p.ReadyAt, now)).OrderBy(p => p.Slot).ToList();
        if (ready.Count == 0)
            return await RefusedAsync(plots.Any(p => p.CropKey is not null) ? GardenOutcome.NotReady : GardenOutcome.Idle, guildId, userId);
        return await CollectAsync(guildId, userId, ready, now);
    }

    // Empties the ripe plots into the inventory, pays each plot's Product.Xp (per plot harvested), logs, saves once.
    private async Task<GardenResult> CollectAsync(ulong guildId, ulong userId, IReadOnlyList<GardenPlot> ripe, DateTimeOffset now)
    {
        var profile = await ProfileAsync(guildId, userId);
        var before = GardenRules.LevelFor(profile.Xp);
        var lines = new List<HarvestLine>();
        foreach (var plot in ripe)
        {
            var product = GardenCatalog.Product(plot.CropKey!)!;
            lines.Add(new HarvestLine(product.Key, plot.Units, product.Xp));
            await InventoryService.AddAsync(_db, guildId, userId, product.Key, plot.Units, now);
            await EconomyLog.AddAsync(_db, guildId, EconomyLog.ActHarvest, 1, now);
            await EconomyLog.AddAsync(_db, guildId, EconomyLog.ItemHarvested, plot.Units, now);
            Ledger(guildId, userId, GardenEntryKind.Harvest, product.Key, plot.TypeKey, plot.Id, plot.Units,
                plot.Units * ItemCatalog.UnitSellPrice(ItemCatalog.ByKey(product.Key)!), now);
            plot.CropKey = null;
            plot.SownAt = null;
            plot.ReadyAt = null;
            plot.Units = 0;
            plot.Helps = 0;
            profile.Xp += product.Xp;
            profile.Harvests++;
        }
        await _db.SaveChangesAsync();
        var after = GardenRules.LevelFor(profile.Xp);
        return new(GardenOutcome.Done, await ViewAsync(guildId, userId), lines, 0, after > before ? after : 0);
    }

    // ---- Stats ---------------------------------------------------------------------------------

    /// <summary>
    /// Someone's garden stats (/garden stats): their ledger rows and the helps they gave and received, read
    /// by ids (SQLite cannot compare DateTimeOffset), computed in memory. Null when they have no garden: no
    /// profile, or a helper's profile with no plot, which /garden view (PeekAsync) treats as no garden too.
    /// </summary>
    public async Task<GardenStatsView?> StatsAsync(ulong guildId, ulong userId)
    {
        var profile = await _db.GardenProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.GuildId == guildId && p.UserId == userId);
        if (profile is null || !await _db.GardenPlots.AnyAsync(p => p.GuildId == guildId && p.UserId == userId)) return null;
        var entries = await _db.GardenLedger.AsNoTracking().Where(x => x.GuildId == guildId && x.UserId == userId).ToListAsync();
        var given = await _db.GardenHelps.AsNoTracking().Where(h => h.GuildId == guildId && h.HelperId == userId).ToListAsync();
        var received = await _db.GardenHelps.AsNoTracking().Where(h => h.GuildId == guildId && h.OwnerId == userId).ToListAsync();
        return GardenStats.Compute(profile, entries, given, received);
    }

    // ---- Buying and enlarging ------------------------------------------------------------------

    // expectedPrice is the price the step showed (null: the count alone pins it, as in the checks).
    public Task<GardenResult> BuyAsync(ulong guildId, ulong userId, string typeKey, int expectedPlotsOwned, DateTimeOffset now, long? expectedPrice = null) =>
        EconomySave.RetryAsync(_db, () => BuyOnceAsync(guildId, userId, typeKey, expectedPlotsOwned, now, expectedPrice));

    private async Task<GardenResult> BuyOnceAsync(ulong guildId, ulong userId, string typeKey, int expectedPlotsOwned, DateTimeOffset now, long? expectedPrice)
    {
        var profile = await ProfileAsync(guildId, userId);
        if (GardenCatalog.Type(typeKey) is not { } type) return await RefusedAsync(GardenOutcome.WrongType, guildId, userId);
        if (type.UnlockLevel > GardenRules.LevelFor(profile.Xp)) return await RefusedAsync(GardenOutcome.Locked, guildId, userId);

        var slots = await _db.GardenPlots.Where(p => p.GuildId == guildId && p.UserId == userId).Select(p => p.Slot).ToListAsync();
        // The price shown was for this many plots: a stale step (another purchase since) charges nothing.
        if (slots.Count != expectedPlotsOwned) return await RefusedAsync(GardenOutcome.Stale, guildId, userId);
        var price = GardenRules.PlotPrice(slots.Count);
        if (expectedPrice is { } shown && shown != price) return await RefusedAsync(GardenOutcome.Stale, guildId, userId);
        var wallet = await PebbleService.GetOrCreateWalletAsync(_db, guildId, userId);
        if (wallet.Balance < price) return await RefusedAsync(GardenOutcome.TooPoor, guildId, userId);

        wallet.Balance -= price;
        _db.GardenPlots.Add(new GardenPlot { GuildId = guildId, UserId = userId, Slot = (slots.Count == 0 ? 0 : slots.Max()) + 1, TypeKey = type.Key, Size = 1 });
        await EconomyLog.AddAsync(_db, guildId, EconomyLog.SpendGarden, price, now);
        Ledger(guildId, userId, GardenEntryKind.Plot, null, type.Key, null, 0, price, now);
        await _db.SaveChangesAsync();
        return new(GardenOutcome.Done, await ViewAsync(guildId, userId), NoHarvest, price, 0);
    }

    public Task<GardenResult> EnlargeAsync(ulong guildId, ulong userId, int plotId, int expectedToSize, DateTimeOffset now) =>
        EconomySave.RetryAsync(_db, () => EnlargeOnceAsync(guildId, userId, plotId, expectedToSize, now));

    private async Task<GardenResult> EnlargeOnceAsync(ulong guildId, ulong userId, int plotId, int expectedToSize, DateTimeOffset now)
    {
        if (await OwnPlotAsync(guildId, userId, plotId) is not { } plot) return await RefusedAsync(GardenOutcome.NotOwner, guildId, userId);
        var type = GardenCatalog.Type(plot.TypeKey)!;
        // The price shown was for this size: a double click or a second open step charges nothing.
        if (plot.Size + 1 != expectedToSize) return await RefusedAsync(GardenOutcome.Stale, guildId, userId);
        if (plot.Size >= type.MaxSize) return await RefusedAsync(GardenOutcome.MaxSize, guildId, userId);

        var price = GardenRules.EnlargePrice(type, plot.Size + 1);
        var wallet = await PebbleService.GetOrCreateWalletAsync(_db, guildId, userId);
        if (wallet.Balance < price) return await RefusedAsync(GardenOutcome.TooPoor, guildId, userId);

        wallet.Balance -= price;
        plot.Size++;   // a crop in the ground keeps the units fixed at its sowing
        await EconomyLog.AddAsync(_db, guildId, EconomyLog.SpendGarden, price, now);
        Ledger(guildId, userId, GardenEntryKind.Enlarge, null, plot.TypeKey, plot.Id, 0, price, now);
        await _db.SaveChangesAsync();
        return new(GardenOutcome.Done, await ViewAsync(guildId, userId), NoHarvest, price, 0);
    }

    // ---- Helping -------------------------------------------------------------------------------

    /// <summary>
    /// A neighbour helps a growing plot: the time left drops by <see cref="GardenRules.HelpCut"/>, the
    /// helper earns garden XP (on their first <see cref="GardenRules.HelpXpPerDay"/> helps of the day;
    /// the profile's Version token makes two simultaneous helps recount). Once per day per garden, three helps per sowing, never on one's own or a
    /// bot's garden. The result's View is the owner's garden; NewLevel the helper's.
    /// </summary>
    public Task<GardenResult> HelpAsync(ulong guildId, ulong helperId, ulong ownerId, int plotId, bool helperIsBot, bool ownerIsBot, DateTimeOffset now) =>
        EconomySave.RetryAsync(_db, () => HelpOnceAsync(guildId, helperId, ownerId, plotId, helperIsBot, ownerIsBot, now));

    private async Task<GardenResult> HelpOnceAsync(ulong guildId, ulong helperId, ulong ownerId, int plotId, bool helperIsBot, bool ownerIsBot, DateTimeOffset now)
    {
        if (helperIsBot || ownerIsBot) return await RefusedAsync(GardenOutcome.Bot, guildId, ownerId);
        if (helperId == ownerId) return await RefusedAsync(GardenOutcome.OwnGarden, guildId, ownerId);
        if (await OwnPlotAsync(guildId, ownerId, plotId) is not { } plot) return await RefusedAsync(GardenOutcome.UnknownPlot, guildId, ownerId);
        if (plot.CropKey is null || plot.ReadyAt is not { } readyAt) return await RefusedAsync(GardenOutcome.Idle, guildId, ownerId);
        if (GardenRules.IsReady(readyAt, now)) return await RefusedAsync(GardenOutcome.AlreadyReady, guildId, ownerId);
        if (plot.Helps >= GardenRules.MaxHelps) return await RefusedAsync(GardenOutcome.HelpsFull, guildId, ownerId);

        var day = AppTime.DayKey(now);
        var already = _db.GardenHelps.Local.Any(h => h.GuildId == guildId && h.OwnerId == ownerId && h.HelperId == helperId && h.Day == day)
                      || await _db.GardenHelps.AnyAsync(h => h.GuildId == guildId && h.OwnerId == ownerId && h.HelperId == helperId && h.Day == day);
        if (already) return await RefusedAsync(GardenOutcome.AlreadyHelpedToday, guildId, ownerId);

        var newReady = GardenRules.AfterHelp(readyAt, now);
        _db.GardenHelps.Add(new GardenHelp
        {
            PlotId = plot.Id, Sowing = plot.Sowing, GuildId = guildId, OwnerId = ownerId, HelperId = helperId,
            Day = day, At = now, CutSeconds = (long)Math.Round((readyAt - newReady).TotalSeconds),
        });
        plot.ReadyAt = newReady;
        plot.Helps++;

        // XP on the helper's first HelpXpPerDay helps of the day, across every garden; this one not counted yet.
        var helpedToday = await _db.GardenHelps.CountAsync(h => h.GuildId == guildId && h.HelperId == helperId && h.Day == day);
        var helper = await ProfileAsync(guildId, helperId);
        var before = GardenRules.LevelFor(helper.Xp);
        if (helpedToday < GardenRules.HelpXpPerDay) helper.Xp += GardenRules.HelpXp;
        helper.HelpsGiven++;
        await EconomyLog.AddAsync(_db, guildId, EconomyLog.ActGardenHelp, 1, now);
        await _db.SaveChangesAsync();
        var after = GardenRules.LevelFor(helper.Xp);
        return new(GardenOutcome.Done, await ViewAsync(guildId, ownerId), NoHarvest, 0, after > before ? after : 0);
    }

    // ---- The owner's test tools (/debug garden) -------------------------------------------------
    // Nothing here is a player action: no XP, no metrics, no badge. Each is one unit of work.

    /// <summary>How many helps <paramref name="helperId"/> gave on <paramref name="now"/>'s Paris day, in any garden.</summary>
    public Task<int> HelpsGivenOnAsync(ulong guildId, ulong helperId, DateTimeOffset now)
    {
        var day = AppTime.DayKey(now);
        return _db.GardenHelps.CountAsync(h => h.GuildId == guildId && h.HelperId == helperId && h.Day == day);
    }

    /// <summary>Every crop of the garden still growing becomes ripe now. Returns how many.</summary>
    public Task<int> DebugRipenAsync(ulong guildId, ulong userId, DateTimeOffset now) =>
        EconomySave.RetryAsync(_db, async () =>
        {
            var plots = await _db.GardenPlots.Where(p => p.GuildId == guildId && p.UserId == userId && p.CropKey != null).ToListAsync();
            var growing = plots.Where(p => !GardenRules.IsReady(p.ReadyAt, now)).ToList();
            foreach (var p in growing) p.ReadyAt = now;
            if (growing.Count > 0) await _db.SaveChangesAsync();
            return growing.Count;
        });

    /// <summary>Sets the garden XP to the start of <paramref name="level"/> (the profile is made if missing). Returns the XP before.</summary>
    public Task<long> DebugSetLevelAsync(ulong guildId, ulong userId, int level) =>
        EconomySave.RetryAsync(_db, async () =>
        {
            var profile = await ProfileAsync(guildId, userId);
            var before = profile.Xp;
            profile.Xp = GardenRules.XpFor(Math.Clamp(level, 1, GardenRules.LevelCeiling));
            await _db.SaveChangesAsync();
            return before;
        });

    /// <summary>
    /// Forgets the helps <paramref name="helperId"/> gave today, so the once-a-day rule and the daily
    /// XP cap can be tried again. The plots keep their help counts and cuts. Returns how many.
    /// </summary>
    public async Task<int> DebugForgetHelpsTodayAsync(ulong guildId, ulong helperId, DateTimeOffset now)
    {
        var day = AppTime.DayKey(now);
        return await _db.GardenHelps.Where(h => h.GuildId == guildId && h.HelperId == helperId && h.Day == day).ExecuteDeleteAsync();
    }

    /// <summary>
    /// Wipes a garden: its profile, plots and the helps received, so the next /garden view starts it
    /// afresh, and its ledger, so its stats start over. Harvests already in the inventory, cailloux and the
    /// voisin badge stay. Returns the plots removed.
    /// </summary>
    public async Task<int> DebugResetAsync(ulong guildId, ulong userId)
    {
        await _db.GardenLedger.Where(x => x.GuildId == guildId && x.UserId == userId).ExecuteDeleteAsync();
        await _db.GardenHelps.Where(h => h.GuildId == guildId && h.OwnerId == userId).ExecuteDeleteAsync();
        var plots = await _db.GardenPlots.Where(p => p.GuildId == guildId && p.UserId == userId).ExecuteDeleteAsync();
        await _db.GardenProfiles.Where(p => p.GuildId == guildId && p.UserId == userId).ExecuteDeleteAsync();
        return plots;
    }

    // ---- Helpers -------------------------------------------------------------------------------

    // One ledger row, added to the unit of work in progress: it rides the action's single save, so a
    // refusal or a failed attempt records nothing (a retry starts from a cleared tracker).
    private void Ledger(ulong guildId, ulong userId, GardenEntryKind kind, string? productKey, string typeKey, int? plotId,
        int units, long cailloux, DateTimeOffset now) =>
        _db.GardenLedger.Add(new GardenLedgerEntry
        {
            GuildId = guildId, UserId = userId, Kind = kind, ProductKey = productKey, TypeKey = typeKey, PlotId = plotId,
            Units = units, Cailloux = cailloux, Day = AppTime.DayKey(now), At = now,
        });

    // The person's profile, created (not saved) when missing.
    private async Task<GardenProfile> ProfileAsync(ulong guildId, ulong userId)
    {
        var profile = _db.GardenProfiles.Local.FirstOrDefault(p => p.GuildId == guildId && p.UserId == userId)
                      ?? await _db.GardenProfiles.FirstOrDefaultAsync(p => p.GuildId == guildId && p.UserId == userId);
        if (profile is null)
        {
            profile = new GardenProfile { GuildId = guildId, UserId = userId };
            _db.GardenProfiles.Add(profile);
        }
        return profile;
    }

    // The plot, only when it is this person's in this guild.
    private async Task<GardenPlot?> OwnPlotAsync(ulong guildId, ulong userId, int plotId)
    {
        var plot = await _db.GardenPlots.FirstOrDefaultAsync(p => p.Id == plotId);
        return plot is not null && plot.GuildId == guildId && plot.UserId == userId ? plot : null;
    }

    private async Task<GardenResult> RefusedAsync(GardenOutcome outcome, ulong guildId, ulong viewOf) =>
        new(outcome, await ViewAsync(guildId, viewOf), NoHarvest, 0, 0);

    // A saved garden as shown, or null when the person has none. Reads only what the database holds.
    private async Task<GardenView?> ViewAsync(ulong guildId, ulong userId)
    {
        var profile = await _db.GardenProfiles.FirstOrDefaultAsync(p => p.GuildId == guildId && p.UserId == userId);
        if (profile is null) return null;
        var plots = (await _db.GardenPlots.Where(p => p.GuildId == guildId && p.UserId == userId).ToListAsync()).OrderBy(p => p.Slot).ToList();
        if (plots.Count == 0) return null;   // a profile made by helping is not yet a garden
        var ids = plots.Select(p => p.Id).ToList();
        var helps = (await _db.GardenHelps.Where(h => h.GuildId == guildId && h.OwnerId == userId && ids.Contains(h.PlotId)).ToListAsync())
            .OrderBy(h => h.At).ToList();
        var byPlot = new Dictionary<int, IReadOnlyList<ulong>>();
        foreach (var plot in plots)
            byPlot[plot.Id] = helps.Where(h => h.PlotId == plot.Id && h.Sowing == plot.Sowing).Select(h => h.HelperId).ToList();
        return new GardenView(profile, plots, byPlot);
    }
}
