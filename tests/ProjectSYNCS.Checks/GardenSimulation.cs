using ProjectSYNCS.Helpers;

// 78. Le potager's numbers: two players play a year against GardenCatalog and GardenRules, and the
// section fails when the economy leaves its bands. `-- garden-sim` prints the tables. Deterministic:
// no random, no clock.
//
// The bands (controller's ruling, Dec 2026):
//  - plot prices climb by at most 2x per step (n = 1..10);
//  - casual: plots 2-5 pay back in 14-21 days, plots 6-10 in at most 60, never faster than the one
//    before; casual owns 7 plots or more after a year;
//  - regular: income days 60-90 at most half of /work, days 335-365 at most /work; owns 8 plots or
//    more after a year; each first enlargement pays back within 60 days on the plot's best crop;
//  - regular reaches the top level between day 120 and 240; casual is level 5 by day 30.
//
// Policy of a look: (1) collect and sell everything ready, XP added; (2) buy whatever is the best
// buy (plot or enlargement: the shortest price / daily gain) while it is affordable, and save for it
// when it is not; (3) sow every idle plot with the crop that pays the most per hour *until it is
// collected* (the first look at or after it is ready), which is "the most per hour among those ready
// by the next look" without a special case for when none is. Buying comes before sowing so a new
// plot starts at once. No helps: they only speed things up.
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
        public long Sales;
        public DateTimeOffset? PaidBackAt;
    }

    private sealed record Outcome(
        string Name, List<Plot> Plots, int[] LevelAt, double Income60To90, double Income335To365,
        int? MaxLevelDay, List<string> FirstEnlargements, DateTimeOffset End);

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
            var perDay = GardenRules.Units(crop, type, size) * (double)crop.Price * 24 / slotHours;
            if (perDay > bestRate) { bestRate = perDay; best = crop; }
        }
        return (best, bestRate);
    }

    private static Outcome Play(string name, int[] hours)
    {
        var looks = Looks(hours);
        var first = looks[0];
        var plots = new List<Plot> { new() { Type = GardenCatalog.Type(GardenCatalog.StarterType)!, BoughtAt = first, BoughtDay = 0 } };
        long money = 0, xp = 0;
        var dayIncome = new long[Days];
        var levelAt = new int[MilestoneDays.Length];
        int? maxLevelDay = null;
        var firstEnlargements = new List<string>();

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
            if (level == GardenRules.MaxLevel) maxLevelDay ??= day + 1;

            // 2. Buy the best buy while it is affordable.
            while (true)
            {
                var type = GardenCatalog.Types.Last(t => t.UnlockLevel <= level);
                var plotPrice = GardenRules.PlotPrice(plots.Count);
                var plotGain = Best(type, 1, level, looks, i).PerDay;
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

            // 3. Sow the idle plots.
            foreach (var p in plots.Where(p => p.Crop is null))
            {
                var (crop, _) = Best(p.Type, p.Size, level, looks, i);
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
            maxLevelDay, firstEnlargements, looks[^1]);
    }

    private static string Back(Plot p) => p.PaidBackAt is { } at ? $"{(at - p.BoughtAt).TotalDays:0.0}" : "-";

    public static void Run(Action<string> fail, string[] args)
    {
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
                Console.WriteLine($"level at day 30/90/180/365: {string.Join("/", o.LevelAt)}; max level on day {o.MaxLevelDay?.ToString() ?? "-"}; "
                    + $"income days 60-90: {o.Income60To90:0.0}/day (half of /work: {halfWork:0.0}); days 335-365: {o.Income335To365:0.0}/day (/work: {work:0.0}); "
                    + $"plots at the end: {o.Plots.Count}");
                Console.WriteLine("sizes at the end: " + string.Join(" ", o.Plots.Select(p => p.Size)));
                foreach (var line in o.FirstEnlargements) Console.WriteLine("  first enlargement: " + line);
            }
        }

        // Prices climb gently.
        for (var n = 1; n <= 10; n++)
        {
            var ratio = (double)GardenRules.PlotPrice(n + 1) / GardenRules.PlotPrice(n);
            if (ratio > 2.0) fail($"garden sim: plot price {n + 1} is {ratio:0.00}x plot price {n} (2.0 at most)");
        }

        // Casual: paybacks.
        if (casual.Plots.Count < 7) fail($"garden sim: the casual player owns {casual.Plots.Count} plots after a year (7 wanted)");
        double? previous = null;
        for (var n = 2; n <= Math.Min(10, casual.Plots.Count); n++)
        {
            var p = casual.Plots[n - 1];
            if (p.PaidBackAt is not { } at)
            {
                // Bought too late to be judged: only a plot that had 60 days and still has not paid back fails.
                if ((casual.End - p.BoughtAt).TotalDays >= 60) fail($"garden sim: casual plot {n} has not paid back after {(casual.End - p.BoughtAt).TotalDays:0} days");
                continue;
            }
            var days = (at - p.BoughtAt).TotalDays;
            if (n <= 5 && (days < 14 || days > 21)) fail($"garden sim: casual plot {n} pays back in {days:0.0} days (14–21)");
            if (n >= 6 && days > 60) fail($"garden sim: casual plot {n} pays back in {days:0.0} days (60 at most)");
            if (previous is { } before && days < before - 1e-9) fail($"garden sim: casual plot {n} pays back in {days:0.0} days, faster than the plot before ({before:0.0})");
            previous = days;
        }

        // Regular: income, plots, enlargements, level.
        if (regular.Income60To90 > halfWork)
            fail($"garden sim: the regular player's income is {regular.Income60To90:0.0}/day on days 60–90 (more than {halfWork:0.0}, half of /work)");
        if (regular.Income335To365 > work)
            fail($"garden sim: the regular player's income is {regular.Income335To365:0.0}/day on days 335–365 (more than {work:0.0}, /work)");
        if (regular.Plots.Count < 8) fail($"garden sim: the regular player owns {regular.Plots.Count} plots after a year (8 wanted)");
        foreach (var line in regular.FirstEnlargements)
        {
            var days = double.Parse(line[(line.LastIndexOf('=') + 1)..].Replace("days", "").Trim());
            if (days > 60) fail($"garden sim: a first enlargement pays back too slowly ({line}; 60 days at most)");
        }
        if (regular.MaxLevelDay is not { } maxDay) fail("garden sim: the regular player never reaches the top level");
        else if (maxDay < 120 || maxDay > 240) fail($"garden sim: the regular player reaches level {GardenRules.MaxLevel} on day {maxDay} (120–240)");

        // Casual: level 5 by day 30.
        if (casual.LevelAt[0] < 5) fail($"garden sim: the casual player is only level {casual.LevelAt[0]} on day 30 (level 5 wanted)");
    }
}
