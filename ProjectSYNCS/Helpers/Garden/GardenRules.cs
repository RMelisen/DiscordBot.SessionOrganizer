namespace ProjectSYNCS.Helpers;

// The garden's rules: units, times, XP curve, prices. Pure, so the checks and the simulation can
// play them without a gateway. The numbers are tuned by GardenSimulation: change them there first.
public static class GardenRules
{
    // The last level that opens a type or a crop. The level is not capped (the owner's call): past
    // this it keeps counting on the same curve, and opens nothing.
    public const int LastUnlockLevel = 20;

    // Not a game cap: the highest level the curve computes, so XpFor never overflows a long
    // (XpFor(LevelCeiling) is about 2.5e16) and LevelFor's search is bounded.
    public const int LevelCeiling = 1_000_000;

    // A neighbour helps once per garden per Paris day; at most this many helps count on one sowing.
    public const int MaxHelps = 3;

    // Each help removes this share of the time still left.
    public const double HelpCut = 0.10;

    // Garden XP for helping someone else's plot, earned on a helper's first HelpXpPerDay helps of a
    // Paris day only: helps past that still cut the time but pay no XP, so helping every garden on
    // the server cannot rush the levels.
    public const int HelpXp = 15;
    public const int HelpXpPerDay = 5;

    // Cumulative XP to be at `level` (1-based): XpFor(1) == 0.
    public static long XpFor(int level) =>
        level <= 1 ? 0 : XpMultiplier * (long)Math.Round(XpScale * Math.Pow(Math.Min(level, LevelCeiling) - 1, XpExponent));

    // ×10 in 9.1.0 (with harvest and help XP ×5, the owner's call): finer steps, each level twice as
    // slow as before. The multiplier applies after the rounding, so every threshold is exactly ten
    // times the old one: stored XP was multiplied by 10 then (ScaleGardenXp) and nobody changed level.
    private const long XpMultiplier = 10;
    private const double XpScale = 2.5;
    private const double XpExponent = 2.5;

    // The highest level whose threshold is <= xp, by binary search (no cap, so no linear walk).
    public static int LevelFor(long xp)
    {
        int lo = 1, hi = LevelCeiling;
        while (lo < hi)
        {
            var mid = lo + (hi - lo + 1) / 2;
            if (XpFor(mid) <= xp) lo = mid; else hi = mid - 1;
        }
        return lo;
    }

    // Units at sowing: base units × a size factor (+50 % per size step) × the type's YieldFactor when
    // the crop is a guest there (its home, Types[0], is another type: a carrot in a Champ), never under 1;
    // halves round to even (banker's: 4.5 gives 4, 7.5 gives 8). `size` runs from 1 to the type's MaxSize (clamped).
    public static int Units(Product p, PlotType t, int size)
    {
        var s = Math.Clamp(size, 1, t.MaxSize);
        var guest = p.Types[0] == t.Key ? 1.0 : t.YieldFactor;
        return Math.Max(1, (int)Math.Round(p.BaseUnits * guest * SizeFactor(s)));
    }

    // What sowing this crop costs on this plot: the crop's Seed × the same size factor and guest factor as
    // its units (more ground sown, more seed), never under 1 caillou; halves round up. Charged at sowing.
    public static long SeedPrice(Product p, PlotType t, int size)
    {
        var s = Math.Clamp(size, 1, t.MaxSize);
        var guest = p.Types[0] == t.Key ? 1.0 : t.YieldFactor;
        return Math.Max(1, (long)Math.Round(p.Seed * guest * SizeFactor(s), MidpointRounding.AwayFromZero));
    }

    // The area of a plot of this size, in the type's AreaUnit: it grows with the harvest (+50 % a step).
    public static double Area(PlotType t, int size) => t.AreaOne * SizeFactor(Math.Clamp(size, 1, t.MaxSize));

    private static double SizeFactor(int size) => 1 + 0.5 * (size - 1);

    public static DateTimeOffset ReadyAt(Product p, DateTimeOffset sownAt) => sownAt.AddHours(p.GrowHours);

    // A help cuts HelpCut of the time left; a crop already ready is not moved.
    public static DateTimeOffset AfterHelp(DateTimeOffset readyAt, DateTimeOffset now)
    {
        if (readyAt <= now) return readyAt;
        var left = readyAt - now;
        return now + TimeSpan.FromTicks((long)Math.Round(left.Ticks * (1 - HelpCut)));
    }

    public static bool IsReady(DateTimeOffset? readyAt, DateTimeOffset now) => readyAt is { } r && r <= now;

    // The price of the next plot for someone who owns `plotsOwned` (1 = just the free one): 2,560 for the
    // second, then half again for each one after, rounded to tens (9.1.0, the owner's pick over a plot cap:
    // with a flat price plots paid back in a month and a player bought them without end). The exponent
    // stops at MaxPricedPlots so the price never overflows.
    public static long PlotPrice(int plotsOwned)
    {
        var n = Math.Clamp(plotsOwned, 1, MaxPricedPlots);
        return (long)Math.Round(SecondPlotPrice * Math.Pow(PlotPriceGrowth, n - 1) / 10) * 10;
    }

    public const long SecondPlotPrice = 2560;
    public const double PlotPriceGrowth = 1.5;
    private const int MaxPricedPlots = 80;

    // The price of enlarging a plot up to `toSize` (2..MaxSize, clamped): the same for every type. Sizes
    // 2–4 are the owner's figures (8.35.0); 5 and 6 (9.1.0) keep doubling. A late-game sink.
    public static long EnlargePrice(PlotType t, int toSize) =>
        EnlargePrices[Math.Clamp(toSize, 2, Math.Min(t.MaxSize, EnlargePrices.Length + 1)) - 2];

    private static readonly long[] EnlargePrices = { 2560, 10240, 20480, 40960, 81920 };

    // The type and product keys that open at exactly this level (types first).
    public static IReadOnlyList<string> UnlocksAt(int level) =>
        GardenCatalog.Types.Where(t => t.UnlockLevel == level).Select(t => t.Key)
            .Concat(GardenCatalog.Products.Where(p => p.UnlockLevel == level).Select(p => p.Key))
            .ToList();
}
