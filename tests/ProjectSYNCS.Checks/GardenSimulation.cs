using ProjectSYNCS.Helpers;

// 78. Le potager's numbers: two players play a year against GardenCatalog and GardenRules, and the
// section fails when the economy leaves its bands. `-- garden-sim` prints the tables. Deterministic:
// no random, no clock.
//
// The bands (9.1.0, the garden-units spec):
//  - both players: plot 2 pays back in 30-75 days (the spec: an early animal plot in about a month);
//    any later plot in at most 120, since each costs half again the last (a plot bought with less
//    than 120 days left in the year is not judged). Later types may pay faster: no ordering band;
//  - regular owns 6 plots or more after a year, and is at least level 15 on day 365 (the top level
//    is wanted between day 240 and 365, printed when later);
//  - casual is at least level 3 on day 30;
//  - incomes are printed, not failed: the garden earns past /work after months, by design.
//
// Incomes and paybacks are net of the seeds (9.4.0): sowing pays GardenRules.SeedPrice, and the
// player starts with StartMoney so the first sowing can be paid.
//
// Policy of a look: (1) collect and sell everything ready, XP added; (2) buy whatever is the best
// buy (a plot of the best-paying open type, or an enlargement: the shortest price / daily gain)
// while it is affordable, and save for it when it is not; (3) sow every idle plot with the crop that
// pays the most per hour *until it is collected* (the first look at or after it is ready), which is
// "the most per hour among those ready by the next look" without a special case for when none is.
// Buying comes before sowing so a new plot starts at once. No helps: they only speed things up.
public static class GardenSimulation
{
    private static readonly DateTime Start = new(2027, 1, 4);
    private const int Days = 365;

    private sealed class Plot
    {
        public PlotType Type = null!;
        public int Size = 1;
        public long Price;
        public DateTimeOffset BoughtAt;
        public int BoughtDay;
        public Product? Crop;
        public int Units;
        public DateTimeOffset ReadyAt;
        public long Sales;      // net: harvests sold less the seeds sown
        public DateTimeOffset? PaidBackAt;
    }

    private sealed record Outcome(
        string Name, List<Plot> Plots, int[] LevelAt, double Income60To90, double Income335To365,
        int? MaxLevelDay, List<string> FirstEnlargements, DateTimeOffset End, int? CapDay);

    // A safety net: the simulation stops buying plots here, so a price that stops rising cannot make it
    // buy without end (the flat 9.0.0 price did, and the run hung). Hitting it is printed, a finding.
    private const int SimPlotCap = 100;

    // How long a plot after the second may take to pay back: plots get dearer (9.1.0), so later ones
    // are slower by design, but never past four months.
    private const int LaterPlotDays = 120;

    // A few cailloux from elsewhere (/work) to pay the first seeds: the garden alone starts at zero.
    private const long StartMoney = 20;

    private static readonly int[] MilestoneDays = { 30, 90, 180, 365 };

    private static List<DateTimeOffset> Looks(int[] hours) =>
        Enumerable.Range(0, Days)
            .SelectMany(d => hours.Select(h => AppTime.AtWallClock(Start.AddDays(d).AddHours(h))))
            .ToList();

    // The best crop for an idle plot sown at look `i`, and what it pays per day.
    private static (Product? Crop, double PerDay) Best(PlotType type, int size, int level, List<DateTimeOffset> looks, int i)
    {
        var now = looks[i];
        Product? best = null;
        var bestRate = 0.0;
        foreach (var crop in GardenCatalog.CropsFor(type.Key, level))
        {
            var ready = GardenRules.ReadyAt(crop, now);
            var at = looks.BinarySearch(i + 1, looks.Count - i - 1, ready, Comparer<DateTimeOffset>.Default);
            if (at < 0) at = ~at;
            var slotHours = at >= looks.Count ? crop.GrowHours : (looks[at] - now).TotalHours;
            // Net of the seeds (9.4.0): what the harvest sells for, less what sowing it cost.
            var perDay = (GardenRules.Units(crop, type, size) * (double)crop.Price - GardenRules.SeedPrice(crop, type, size)) * 24 / slotHours;
            if (perDay > bestRate) { bestRate = perDay; best = crop; }
        }
        return (best, bestRate);
    }

    private static Outcome Play(string name, int[] hours)
    {
        var looks = Looks(hours);
        var first = looks[0];
        var plots = new List<Plot> { new() { Type = GardenCatalog.Type(GardenCatalog.StarterType)!, BoughtAt = first, BoughtDay = 0 } };
        long money = StartMoney, xp = 0;
        var dayIncome = new long[Days];
        var levelAt = new int[MilestoneDays.Length];
        int? maxLevelDay = null;
        var firstEnlargements = new List<string>();
        int? capDay = null;

        for (var i = 0; i < looks.Count; i++)
        {
            var now = looks[i];
            var day = Math.Min((int)Math.Floor((now - first).TotalDays + 1e-9), Days - 1);

            // 1. Collect and sell.
            foreach (var p in plots.Where(p => p.Crop is not null && GardenRules.IsReady(p.ReadyAt, now)))
            {
                var value = p.Units * p.Crop!.Price;
                money += value;
                dayIncome[day] += value;
                xp += p.Crop.Xp;
                p.Sales += value;
                if (p.PaidBackAt is null && p.Price > 0 && p.Sales >= p.Price) p.PaidBackAt = now;
                p.Crop = null;
            }

            var level = GardenRules.LevelFor(xp);
            if (level >= GardenRules.LastUnlockLevel) maxLevelDay ??= day + 1;

            // 2. Buy the best buy while it is affordable.
            while (true)
            {
                var (type, plotGain) = GardenCatalog.Types.Where(t => t.UnlockLevel <= level)
                    .Select(t => (Type: t, Gain: Best(t, 1, level, looks, i).PerDay))
                    .MaxBy(x => x.Gain);
                var plotPrice = GardenRules.PlotPrice(plots.Count);
                var bestDays = plotGain > 0 ? plotPrice / plotGain : double.MaxValue;
                Plot? enlarge = null;
                long enlargePrice = 0;
                double enlargeGain = 0;
                foreach (var p in plots.Where(p => p.Size < p.Type.MaxSize))
                {
                    var price = GardenRules.EnlargePrice(p.Type, p.Size + 1);
                    var gain = Best(p.Type, p.Size + 1, level, looks, i).PerDay - Best(p.Type, p.Size, level, looks, i).PerDay;
                    if (gain <= 0) continue;
                    if (price / gain < bestDays) { bestDays = price / gain; enlarge = p; enlargePrice = price; enlargeGain = gain; }
                }

                if (enlarge is null)
                {
                    if (plots.Count >= SimPlotCap) { capDay ??= day + 1; break; }
                    if (money < plotPrice) break;
                    money -= plotPrice;
                    plots.Add(new Plot { Type = type, Price = plotPrice, BoughtAt = now, BoughtDay = day });
                }
                else
                {
                    if (money < enlargePrice) break;
                    money -= enlargePrice;
                    if (enlarge.Size == 1)
                        firstEnlargements.Add($"{enlarge.Type.Name} on day {day + 1}: {enlargePrice} for +{enlargeGain:0.0}/day = {enlargePrice / enlargeGain:0} days");
                    enlarge.Size++;
                }
            }

            // 3. Sow the idle plots the purse can seed (the seeds are paid now, counted against the plot).
            foreach (var p in plots.Where(p => p.Crop is null))
            {
                var (crop, _) = Best(p.Type, p.Size, level, looks, i);
                var seed = GardenRules.SeedPrice(crop!, p.Type, p.Size);
                if (money < seed) continue;
                money -= seed;
                dayIncome[day] -= seed;
                p.Sales -= seed;
                p.Crop = crop;
                p.Units = GardenRules.Units(crop!, p.Type, p.Size);
                p.ReadyAt = GardenRules.ReadyAt(crop!, now);
            }

            // End of a milestone day: the level then.
            var endOfDay = i + 1 == looks.Count || (int)Math.Floor((looks[i + 1] - first).TotalDays + 1e-9) != day;
            if (endOfDay)
                for (var m = 0; m < MilestoneDays.Length; m++)
                    if (day + 1 == MilestoneDays[m]) levelAt[m] = level;
        }

        return new Outcome(name, plots, levelAt, dayIncome.Skip(60).Take(30).Average(), dayIncome.Skip(335).Take(30).Average(),
            maxLevelDay, firstEnlargements, looks[^1], capDay);
    }

    // `-- garden-guide` prints guide/potager.md's two tables from the catalogue, so the page is pasted, never
    // retyped (64 products).
    private static void PrintGuideTables()
    {
        var types = GardenCatalog.Types.OrderBy(t => t.UnlockLevel).ToList();
        string Home(Product p) => GardenCatalog.Type(p.Types[0])!.Name;
        Console.WriteLine("| Type | Niveau | Surface (taille 1) | Ce qu'il produit |");
        Console.WriteLine("|---|:-:|---|---|");
        foreach (var t in types)
        {
            var own = GardenCatalog.Products.Where(p => p.Types[0] == t.Key).OrderBy(p => p.UnlockLevel).Select(p => p.Name.ToLowerInvariant());
            var guests = GardenCatalog.Types.Where(h => GardenCatalog.Products.Any(p => p.Types[0] == h.Key && p.Types.Skip(1).Contains(t.Key))).Select(h => h.Name).ToList();
            var lead = guests.Count > 0 ? $"**tout ce que fait le {string.Join(" et le ", guests)}**, plus " : "";
            Console.WriteLine($"| {t.Emoji} **{t.Name}** | {t.UnlockLevel} | {GardenText.AreaLabel(t, 1)} | {lead}{string.Join(", ", own)} |");
        }
        Console.WriteLine();
        Console.WriteLine("| Culture | Parcelle | Niveau | Pousse en | Semer (taille 1) | Récolte (taille 1) | Prix |");
        Console.WriteLine("|---|---|:-:|:-:|---|---|---|");
        foreach (var p in GardenCatalog.Products.OrderBy(p => types.FindIndex(t => t.Key == p.Types[0])).ThenBy(p => p.UnlockLevel).ThenBy(p => p.GrowHours))
        {
            var home = GardenCatalog.Type(p.Types[0])!;
            Console.WriteLine($"| {p.Emoji} {p.Name.ToLowerInvariant()} | {home.Name} | {p.UnlockLevel} | {p.GrowHours} h | {PebbleEconomy.Cailloux(GardenRules.SeedPrice(p, home, 1))} | {GardenText.Amount(p, GardenRules.Units(p, home, 1))} | {GardenText.PriceLabel(p)} |");
        }
        Console.WriteLine();
    }

    private static string Back(Plot p) => p.PaidBackAt is { } at ? $"{(at - p.BoughtAt).TotalDays:0.0}" : "-";

    public static void Run(Action<string> fail, string[] args)
    {
        if (args.Contains("garden-guide")) PrintGuideTables();
        var casual = Play("casual (19:00)", new[] { 19 });
        var regular = Play("regular (08:00, 13:00, 20:00)", new[] { 8, 13, 20 });
        var halfWork = 0.5 * PebbleEconomy.ShiftsPerDay * (PebbleEconomy.WorkMin + PebbleEconomy.WorkMax) / 2.0;
        var work = 2 * halfWork;
        var print = args.Contains("garden-sim");

        if (print)
        {
            Console.WriteLine("plot prices (next plot, n owned): " + string.Join(", ", Enumerable.Range(1, 11).Select(n => $"{n}:{GardenRules.PlotPrice(n)}")));
            foreach (var o in new[] { casual, regular })
            {
                Console.WriteLine($"== {o.Name}");
                Console.WriteLine("plot n | type     | day bought | days to pay back");
                for (var n = 1; n < o.Plots.Count; n++)
                {
                    var p = o.Plots[n];
                    Console.WriteLine($"{n + 1,6} | {p.Type.Name,-8} | {p.BoughtDay + 1,10} | {Back(p),16}");
                }
                Console.WriteLine($"level at day 30/90/180/365: {string.Join("/", o.LevelAt)}; level {GardenRules.LastUnlockLevel} (last unlock) on day {o.MaxLevelDay?.ToString() ?? "-"}; "
                    + $"income days 60-90: {o.Income60To90:0.0}/day (half of /work: {halfWork:0.0}); days 335-365: {o.Income335To365:0.0}/day (/work: {work:0.0}); "
                    + $"plots at the end: {o.Plots.Count}");
                if (o.CapDay is { } cd) Console.WriteLine($"plot count hit the simulation cap of {SimPlotCap} on day {cd}");
                Console.WriteLine("sizes at the end: " + string.Join(" ", o.Plots.Select(p => p.Size)));
                foreach (var line in o.FirstEnlargements) Console.WriteLine("  first enlargement: " + line);
            }
        }

        // Paybacks, both players.
        foreach (var o in new[] { casual, regular })
            for (var n = 2; n <= o.Plots.Count; n++)
            {
                var p = o.Plots[n - 1];
                var left = (o.End - p.BoughtAt).TotalDays;
                var cap = n == 2 ? 75 : LaterPlotDays;
                if (p.PaidBackAt is not { } at)
                {
                    if (left >= cap) fail($"garden sim: {o.Name} plot {n} has not paid back after {left:0} days ({cap} at most)");
                    continue;
                }
                var days = (at - p.BoughtAt).TotalDays;
                if (n == 2 && (days < 30 || days > 75)) fail($"garden sim: {o.Name} plot 2 pays back in {days:0.0} days (30–75)");
                if (n > 2 && days > LaterPlotDays) fail($"garden sim: {o.Name} plot {n} pays back in {days:0.0} days ({LaterPlotDays} at most)");
            }

        // Regular: plots and level. Incomes are printed only.
        if (regular.Plots.Count < 6) fail($"garden sim: the regular player owns {regular.Plots.Count} plots after a year (6 wanted)");
        if (regular.LevelAt[^1] < 15) fail($"garden sim: the regular player is only level {regular.LevelAt[^1]} on day 365 (15 wanted)");
        if (print && regular.MaxLevelDay is { } maxDay && maxDay < 240)
            Console.WriteLine($"note: the regular player reaches level {GardenRules.LastUnlockLevel} (the last unlock) early, on day {maxDay} (240–365 wanted)");

        // Casual: level 3 by day 30.
        if (casual.LevelAt[0] < 3) fail($"garden sim: the casual player is only level {casual.LevelAt[0]} on day 30 (level 3 wanted)");
    }
}
