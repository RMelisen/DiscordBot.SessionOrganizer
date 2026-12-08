namespace ProjectSYNCS.Helpers;

// The garden's rules: units, times, XP curve, prices. Pure, so the checks and the simulation can
// play them without a gateway. The numbers are tuned by GardenSimulation: change them there first.
public static class GardenRules
{
    public const int MaxLevel = 20;

    // A neighbour helps once per garden per Paris day; at most this many helps count on one sowing.
    public const int MaxHelps = 3;

    // Each help removes this share of the time still left.
    public const double HelpCut = 0.10;

    // Garden XP for helping someone else's plot, earned on a helper's first HelpXpPerDay helps of a
    // Paris day only: helps past that still cut the time but pay no XP, so helping every garden on
    // the server cannot rush the levels.
    public const int HelpXp = 3;
    public const int HelpXpPerDay = 5;

    // Cumulative XP to be at `level` (1-based): XpFor(1) == 0.
    public static long XpFor(int level) =>
        level <= 1 ? 0 : (long)Math.Round(XpScale * Math.Pow(Math.Min(level, MaxLevel) - 1, XpExponent));

    private const double XpScale = 2.5;
    private const double XpExponent = 2.5;

    public static int LevelFor(long xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= XpFor(level + 1)) level++;
        return level;
    }

    // Units at sowing: base units × the type's yield × a size factor (+50 % per size step), never
    // under 1; halves round to even (banker's: 4.5 gives 4, 7.5 gives 8), as the simulation was tuned with. `size` runs from 1 to the type's MaxSize (clamped).
    public static int Units(Product p, PlotType t, int size)
    {
        var s = Math.Clamp(size, 1, t.MaxSize);
        return Math.Max(1, (int)Math.Round(p.BaseUnits * t.YieldFactor * (1 + 0.5 * (s - 1))));
    }

    public static DateTimeOffset ReadyAt(Product p, DateTimeOffset sownAt) => sownAt.AddHours(p.GrowHours);

    // A help cuts HelpCut of the time left; a crop already ready is not moved.
    public static DateTimeOffset AfterHelp(DateTimeOffset readyAt, DateTimeOffset now)
    {
        if (readyAt <= now) return readyAt;
        var left = readyAt - now;
        return now + TimeSpan.FromTicks((long)Math.Round(left.Ticks * (1 - HelpCut)));
    }

    public static bool IsReady(DateTimeOffset? readyAt, DateTimeOffset now) => readyAt is { } r && r <= now;

    // The price of the next plot for someone who owns `plotsOwned` (1 = just the free one). Strictly
    // rising, never more than 2x a step up to the 12th plot, then PlotWall x each.
    public static long PlotPrice(int plotsOwned)
    {
        var n = Math.Max(1, plotsOwned);
        if (n <= PlotPrices.Length) return PlotPrices[n - 1];
        return PlotPrice(n - 1) * PlotWall;
    }

    // Plots 2..5 pay back in about 18-21 days of ordinary play, 6..10 in 33-60 (they climb about
    // 1.1-1.6x a step, the one jump 2x at the 5th), the 13th plot and on cost PlotWall times the one before. Never more than 2x a
    // step up to the 12th. Tuned by GardenSimulation: change them there first.
    private static readonly long[] PlotPrices = { 70, 75, 80, 85, 170, 260, 320, 380, 400, 470, 900 };
    private const long PlotWall = 6;

    // The price of enlarging a plot up to `toSize` (2..MaxSize, clamped): the same for every type,
    // the owner's figures. A late-game sink: the first step costs what the 12th plot or so does.
    public static long EnlargePrice(PlotType t, int toSize) =>
        EnlargePrices[Math.Clamp(toSize, 2, Math.Min(t.MaxSize, EnlargePrices.Length + 1)) - 2];

    private static readonly long[] EnlargePrices = { 2560, 10240, 20480 };

    // The type and product keys that open at exactly this level (types first).
    public static IReadOnlyList<string> UnlocksAt(int level) =>
        GardenCatalog.Types.Where(t => t.UnlockLevel == level).Select(t => t.Key)
            .Concat(GardenCatalog.Products.Where(p => p.UnlockLevel == level).Select(p => p.Key))
            .ToList();
}
