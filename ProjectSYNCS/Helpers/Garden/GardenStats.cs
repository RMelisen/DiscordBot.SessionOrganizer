using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

/// <summary>One crop in someone's garden history: its harvests, quantity and value, and the seeds sown for it.</summary>
public sealed record CropStat(string ProductKey, int Harvests, long Units, long Value, long Seeds, DateTimeOffset? LastHarvest)
{
    public long Balance => Value - Seeds;
}

/// <summary>A neighbour and the helps between them: how many, the time they saved, the latest.</summary>
public sealed record NeighbourStat(ulong UserId, int Helps, long CutSeconds, DateTimeOffset Last);

/// <summary>
/// Everything the stats card shows. <see cref="Harvests"/> is the profile's count (complete since the
/// garden opened); the per-crop figures, value and spending come from the ledger, counted from
/// <see cref="CountedSince"/> (null: nothing counted yet). Helps come from GardenHelp, complete too.
/// </summary>
public sealed record GardenStatsView(
    ulong UserId, long Xp, long Harvests, DateTimeOffset? CountedSince,
    long Value, long SpentSeeds, long SpentPlots, long SpentEnlarge,
    IReadOnlyList<CropStat> Crops, int CropsTried, int CropsInCatalogue,
    CropStat? Favourite, CropStat? MostProfitable,
    int HelpsGiven, long SecondsGiven, int HelpsReceived, long SecondsReceived,
    NeighbourStat? TopHelper, NeighbourStat? TopHelped)
{
    public long Spent => SpentSeeds + SpentPlots + SpentEnlarge;
    public long Balance => Value - Spent;
}

/// <summary>Someone's garden stats from their ledger rows and the helps they gave and received. Pure: the checks feed it rows.</summary>
public static class GardenStats
{
    public static GardenStatsView Compute(GardenProfile profile, IReadOnlyList<GardenLedgerEntry> entries,
        IReadOnlyList<GardenHelp> given, IReadOnlyList<GardenHelp> received)
    {
        long Sum(GardenEntryKind kind) => entries.Where(e => e.Kind == kind).Sum(e => e.Cailloux);

        var crops = entries
            .Where(e => e.ProductKey is not null && e.Kind is GardenEntryKind.Harvest or GardenEntryKind.Seed)
            .GroupBy(e => e.ProductKey!)
            .Select(g =>
            {
                var harvests = g.Where(e => e.Kind == GardenEntryKind.Harvest).ToList();
                return new CropStat(g.Key, harvests.Count, harvests.Sum(e => (long)e.Units), harvests.Sum(e => e.Cailloux),
                    g.Where(e => e.Kind == GardenEntryKind.Seed).Sum(e => e.Cailloux),
                    harvests.Count == 0 ? null : harvests.Max(e => e.At));
            })
            .OrderByDescending(c => c.Value).ThenByDescending(c => c.Harvests).ThenBy(c => c.ProductKey, StringComparer.Ordinal)
            .ToList();

        // Ties go to the crop harvested most recently.
        var harvested = crops.Where(c => c.Harvests > 0).ToList();
        var favourite = harvested.OrderByDescending(c => c.Harvests).ThenByDescending(c => c.LastHarvest).FirstOrDefault();
        // Only a crop that earned more than its seeds is « la plus rentable »; none when every crop lost.
        var profitable = harvested.Where(c => c.Balance > 0)
            .OrderByDescending(c => c.Balance).ThenByDescending(c => c.LastHarvest).FirstOrDefault();

        return new GardenStatsView(
            profile.UserId, profile.Xp, profile.Harvests,
            entries.Count == 0 ? null : entries.Min(e => e.At),
            Sum(GardenEntryKind.Harvest), Sum(GardenEntryKind.Seed), Sum(GardenEntryKind.Plot), Sum(GardenEntryKind.Enlarge),
            crops, harvested.Count, GardenCatalog.Products.Count, favourite, profitable,
            given.Count, given.Sum(h => h.CutSeconds), received.Count, received.Sum(h => h.CutSeconds),
            Top(received, h => h.HelperId), Top(given, h => h.OwnerId));
    }

    // The neighbour with the most helps; a tie goes to the latest help.
    private static NeighbourStat? Top(IReadOnlyList<GardenHelp> helps, Func<GardenHelp, ulong> who) =>
        helps.GroupBy(who)
            .Select(g => new NeighbourStat(g.Key, g.Count(), g.Sum(h => h.CutSeconds), g.Max(h => h.At)))
            .OrderByDescending(n => n.Helps).ThenByDescending(n => n.Last)
            .FirstOrDefault();
}
