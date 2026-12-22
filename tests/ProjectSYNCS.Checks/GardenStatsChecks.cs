using Discord;
using ProjectSYNCS.Commands;
using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using static GardenChecks;

// Part of 77. Le potager: its stats. The ledger GardenService writes (one row per harvest, seed, plot
// and enlargement, none for a refusal), GardenStats.Compute over hand-built rows, and the stats card.
public static class GardenStatsChecks
{
    private static Action<string> _fail = _ => { };

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("garden stats: " + what);
    }

    public static void Run(Action<string> fail)
    {
        _fail = fail;
        try { Ledger().GetAwaiter().GetResult(); }
        catch (Exception ex) { Expect(false, "ledger threw: " + ex); }
        try { Compute(); }
        catch (Exception ex) { Expect(false, "compute threw: " + ex); }
        try { Card(); }
        catch (Exception ex) { Expect(false, "card threw: " + ex); }
        try { Service().GetAwaiter().GetResult(); }
        catch (Exception ex) { Expect(false, "service threw: " + ex); }
    }

    private static List<GardenLedgerEntry> Rows(Db db, ulong user)
    {
        using var c = db.New();
        return c.GardenLedger.AsNoTracking().Where(x => x.GuildId == Guild && x.UserId == user).OrderBy(x => x.Id).ToList();
    }

    // GardenService writes one ledger row per paid action, in the action's own save; refusals write none.
    private static async Task Ledger()
    {
        var t0 = new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
        var potager = GardenCatalog.Type("potager")!;
        var carotte = GardenCatalog.Product("prod.carotte")!;
        var salade = GardenCatalog.Product("prod.salade")!;
        var ready = GardenRules.ReadyAt(carotte, t0);

        using (var db = new Db())
        {
            var plot = (await db.Start(A, t0)).Plots[0].Id;
            await db.Start(B, t0);
            db.Fund(A, 1_000_000);
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0));
            Expect(Rows(db, A).SingleOrDefault() is { Kind: GardenEntryKind.Seed, ProductKey: "prod.carotte", TypeKey: "potager", Units: 0 } r
                   && r.Cailloux == GardenRules.SeedPrice(carotte, potager, 1) && r.PlotId == plot && r.Day == AppTime.DayKey(t0) && r.At == t0,
                "a Seed row");

            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.salade", t0));   // Busy
            await db.Do(s => s.EnlargeAsync(Guild, A, plot, 3, t0));           // Stale: size 1 → 3
            db.Fund(A, 0);
            await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0));          // TooPoor
            await db.Do(s => s.HarvestAsync(Guild, A, plot, t0.AddHours(1)));  // NotReady
            Expect(Rows(db, A).Count == 1, "refusals write nothing");

            db.Fund(A, 1_000_000);
            var h = await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));
            Expect(Rows(db, A).Last() is { Kind: GardenEntryKind.Harvest, ProductKey: "prod.carotte", TypeKey: "potager" } hr
                   && hr.PlotId == plot && hr.Units == h.Harvested.Single().Units && hr.Cailloux == hr.Units * carotte.Price,
                "a Harvest row at the day's price");
            await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));            // Idle
            Expect(Rows(db, A).Count(x => x.Kind == GardenEntryKind.Harvest) == 1, "no second harvest row");

            await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0));
            await db.Do(s => s.EnlargeAsync(Guild, A, plot, 2, t0));
            Expect(Rows(db, A).Count(x => x.Kind == GardenEntryKind.Plot && x.PlotId == null && x.ProductKey == null && x.TypeKey == "potager"
                                          && x.Cailloux == GardenRules.PlotPrice(1)) == 1, "a Plot row");
            Expect(Rows(db, A).Count(x => x.Kind == GardenEntryKind.Enlarge && x.PlotId == plot && x.Cailloux == GardenRules.EnlargePrice(potager, 2)) == 1,
                "an Enlarge row");
            Expect(Rows(db, A).Count == 4 && Rows(db, B).Count == 0, "four rows, all A's");

            // The reset wipes A's rows and nobody else's.
            db.Fund(B, 1_000_000);
            var plotB = (await db.Start(B, t0)).Plots[0].Id;
            await db.Do(s => s.SowAsync(Guild, B, plotB, "prod.carotte", t0));
            await db.Run(s => s.DebugResetAsync(Guild, A));
            Expect(Rows(db, A).Count == 0 && Rows(db, B).Count == 1, "the reset wipes the person's rows only");
        }

        // Harvest-all: one Harvest row per plot, each with its own units and value.
        using (var db = new Db())
        {
            var plot1 = (await db.Start(A, t0)).Plots[0].Id;
            db.Fund(A, 1_000_000);
            var plot2 = (await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0))).View!.Plots.Single(p => p.Slot == 2).Id;
            await db.Do(s => s.SowAsync(Guild, A, plot1, "prod.carotte", t0));
            await db.Do(s => s.SowAsync(Guild, A, plot2, "prod.salade", t0));
            var all = await db.Do(s => s.HarvestAllAsync(Guild, A, t0.AddDays(10)));
            var rows = Rows(db, A).Where(x => x.Kind == GardenEntryKind.Harvest).ToList();
            Expect(all.Harvested.Count == 2 && rows.Count == 2, "two plots, two Harvest rows");
            Expect(rows.Any(x => x.PlotId == plot1 && x.ProductKey == "prod.carotte" && x.Units == GardenRules.Units(carotte, potager, 1) && x.Cailloux == x.Units * carotte.Price)
                   && rows.Any(x => x.PlotId == plot2 && x.ProductKey == "prod.salade" && x.Units == GardenRules.Units(salade, potager, 1) && x.Cailloux == x.Units * salade.Price),
                "each plot's own units and value");
        }
    }

    // ---- GardenStats.Compute over hand-built rows ---------------------------------------------------

    private static GardenLedgerEntry Row(GardenEntryKind kind, string? key, int units, long cailloux, DateTimeOffset at) =>
        new() { GuildId = Guild, UserId = A, Kind = kind, ProductKey = key, TypeKey = "potager", Units = units, Cailloux = cailloux, Day = AppTime.DayKey(at), At = at };

    private static GardenLedgerEntry Seed(string key, long cailloux, DateTimeOffset at) => Row(GardenEntryKind.Seed, key, 0, cailloux, at);
    private static GardenLedgerEntry Harvest(string key, int units, long value, DateTimeOffset at) => Row(GardenEntryKind.Harvest, key, units, value, at);
    private static GardenLedgerEntry Spend(GardenEntryKind kind, long cailloux, DateTimeOffset at) => Row(kind, null, 0, cailloux, at);

    private static GardenHelp Help(ulong owner, ulong helper, long cutSeconds, DateTimeOffset at) =>
        new() { GuildId = Guild, OwnerId = owner, HelperId = helper, CutSeconds = cutSeconds, At = at, Day = AppTime.DayKey(at) };

    private static void Compute()
    {
        var t0 = new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
        var (t1, t2) = (t0.AddDays(1), t0.AddDays(2));

        var received = new[] { Help(A, B, 3600, t0), Help(A, B, 1800, t1), Help(A, C, 600, t1.AddHours(1)), Help(A, C, 600, t2) };
        var given = new[] { Help(D, A, 7200, t1) };
        var s = GardenStats.Compute(new GardenProfile { UserId = A, Harvests = 312, Xp = 50 }, new[]
        {
            Seed("prod.carotte", 10, t0), Harvest("prod.carotte", 16, 16, t0.AddHours(8)),
            Seed("prod.carotte", 10, t1), Harvest("prod.carotte", 16, 16, t1.AddHours(8)),
            Seed("prod.salade", 5, t1), Harvest("prod.salade", 4, 40, t1.AddHours(9)),
            Seed("prod.ail", 20, t2),
            Spend(GardenEntryKind.Plot, 2560, t1), Spend(GardenEntryKind.Enlarge, 10240, t2),
        }, given, received);

        Expect(s.UserId == A && s.Xp == 50 && s.Harvests == 312, "harvest count from the profile");
        Expect(s.Value == 72 && s.SpentSeeds == 45 && s.SpentPlots == 2560 && s.SpentEnlarge == 10240 && s.Spent == 12845 && s.Balance == 72 - 12845, "totals and balance");
        Expect(s.CountedSince == t0, "counted since the first row");
        Expect(s.CropsTried == 2 && s.CropsInCatalogue == GardenCatalog.Products.Count, "crops tried: the sown-only ail does not count");
        Expect(s.Crops.Select(c => c.ProductKey).SequenceEqual(new[] { "prod.salade", "prod.carotte", "prod.ail" }), "best value first, the sown-only crop last");
        Expect(s.Crops.Single(c => c.ProductKey == "prod.carotte") is { Harvests: 2, Units: 32, Value: 32, Seeds: 20, Balance: 12 } c && c.LastHarvest == t1.AddHours(8), "a crop's sums");
        Expect(s.Crops.Single(c => c.ProductKey == "prod.ail") is { Harvests: 0, Balance: -20, LastHarvest: null }, "a sown crop's seeds count against it");
        Expect(s.Favourite?.ProductKey == "prod.carotte" && s.MostProfitable?.ProductKey == "prod.salade", "favourite and most profitable");
        Expect(s.HelpsReceived == 4 && s.SecondsReceived == 6600 && s.HelpsGiven == 1 && s.SecondsGiven == 7200, "helps and time saved");
        Expect(s.TopHelper is { UserId: C, Helps: 2, CutSeconds: 1200 } th && th.Last == t2, "best neighbour: a tie goes to the latest help");
        Expect(s.TopHelped is { UserId: D, Helps: 1 }, "the one you helped most");

        // Ties on harvests (favourite) and on balance (most profitable) go to the latest harvest.
        var tie = GardenStats.Compute(new GardenProfile { UserId = A }, new[]
        {
            Harvest("prod.carotte", 10, 10, t0), Harvest("prod.radis", 5, 10, t1),
        }, [], []);
        Expect(tie.Favourite?.ProductKey == "prod.radis" && tie.MostProfitable?.ProductKey == "prod.radis", "ties go to the latest harvest");

        // Nothing earned more than its seeds: no « plus rentable » to name (the final review).
        var losing = GardenStats.Compute(new GardenProfile { UserId = A }, new[]
        {
            Seed("prod.carotte", 30, t0), Harvest("prod.carotte", 10, 10, t1), Seed("prod.radis", 10, t0), Harvest("prod.radis", 5, 10, t1),
        }, [], []);
        Expect(losing.MostProfitable is null && losing.Favourite is not null, "no most profitable crop when none made a profit");

        var empty = GardenStats.Compute(new GardenProfile { UserId = A, Harvests = 5 }, [], [], []);
        Expect(empty is { Harvests: 5, CountedSince: null, CropsTried: 0, Favourite: null, MostProfitable: null, TopHelper: null, TopHelped: null, Value: 0, Spent: 0 }
               && empty.Crops.Count == 0, "no rows: no crash, nothing counted");

        Expect(GardenText.SavedTime(45 * 60) == "45 min" && GardenText.SavedTime(7 * 3600) == "7 h"
               && GardenText.SavedTime(76 * 3600) == "3 j 4 h" && GardenText.SavedTime(72 * 3600) == "3 j" && GardenText.SavedTime(0) == "0 min", "time saved");
        Expect(GardenText.SavedTime(1234L * 86400) == FrenchText.Number(1234) + " j", "the days grouped like every number");
        Expect(GardenText.Signed(1234) == "+" + PebbleEconomy.Cailloux(1234) && GardenText.Signed(-560) == "−" + PebbleEconomy.Cailloux(560)
               && GardenText.Signed(0) == PebbleEconomy.Cailloux(0), "signed cailloux");
    }

    // ---- The service read and the card -------------------------------------------------------------

    private static async Task Service()
    {
        var t0 = new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
        var potager = GardenCatalog.Type("potager")!;
        var carotte = GardenCatalog.Product("prod.carotte")!;
        using var db = new Db();
        var plot = (await db.Start(A, t0)).Plots[0].Id;
        db.Fund(A, 1_000_000);
        await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0));
        var h = await db.Do(s => s.HarvestAsync(Guild, A, plot, t0.AddDays(2)));
        await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0.AddDays(2)));
        var s = await db.Run(g => g.StatsAsync(Guild, A));
        var units = h.Harvested.Single().Units;
        Expect(s is { Harvests: 1, CropsTried: 1 } && s.Value == units * carotte.Price && s.SpentSeeds == GardenRules.SeedPrice(carotte, potager, 1)
               && s.SpentPlots == GardenRules.PlotPrice(1) && s.SpentEnlarge == 0 && s.CountedSince == t0, "StatsAsync reads the ledger");
        Expect(await db.Run(g => g.StatsAsync(Guild, B)) is null, "no garden, no stats");

        // Two clicks racing on one ripe plot: one harvest, one ledger row (the final review).
        await db.Do(g => g.SowAsync(Guild, A, plot, "prod.carotte", t0.AddDays(2)));
        using (var c1 = db.New())
        using (var c2 = db.New())
        {
            _ = c2.GardenPlots.Single(p => p.Id == plot);   // a stale copy, still ripe and full
            var r1 = await db.Svc(c1).HarvestAsync(Guild, A, plot, t0.AddDays(4));
            var r2 = await db.Svc(c2).HarvestAsync(Guild, A, plot, t0.AddDays(4));
            Expect(r1.Outcome == GardenOutcome.Done && r2.Outcome == GardenOutcome.Idle && Rows(db, A).Count(x => x.Kind == GardenEntryKind.Harvest) == 2,
                "a race writes one Harvest row");
        }

        // C only helped A: a profile with no plot is no garden, as /garden view says (the final review).
        var growing = (await db.Start(A, t0)).Plots[0].Id;
        await db.Do(g => g.SowAsync(Guild, A, growing, "prod.carotte", t0.AddDays(3)));
        await db.Do(g => g.HelpAsync(Guild, C, A, growing, false, false, t0.AddDays(3).AddHours(1)));
        Expect(db.New().GardenProfiles.Any(p => p.UserId == C) && await db.Run(g => g.StatsAsync(Guild, C)) is null, "a helper with no plot has no stats card");
    }

    private static GardenStatsView Worst()
    {
        var big = 123_456_789L;
        var crops = GardenCatalog.Products.Select((p, i) => new CropStat(p.Key, 9_999, big, big, big + i, DateTimeOffset.UnixEpoch.AddDays(i))).ToList();
        return new GardenStatsView(A, GardenRules.XpFor(20), 99_999, DateTimeOffset.UnixEpoch, big * 102, big, big, big, crops, crops.Count,
            GardenCatalog.Products.Count, crops[0], crops[^1], 9_999, big, 9_999, big,
            new NeighbourStat(123456789012345678, 9_999, big, DateTimeOffset.UnixEpoch), new NeighbourStat(876543210987654321, 9_999, big, DateTimeOffset.UnixEpoch));
    }

    private static void Card()
    {
        var name = "Un nom \\ *long* " + new string('x', 32);
        var worst = 0;
        var w = Worst();
        var summary = GardenCards.BuildStats(w, name, 0, 0);
        GardenCardChecks.Shape("stats/résumé", summary, ref worst);
        var pages = (w.Crops.Count + GardenCards.StatsCropsPerPage - 1) / GardenCards.StatsCropsPerPage;
        for (var page = 0; page < pages; page++)
        {
            var card = GardenCards.BuildStats(w, name, 1, page);
            GardenCardChecks.Shape($"stats/cultures/page {page + 1}", card, ref worst);
            Expect(GardenCardChecks.Buttons(card).Count(b => b.CustomId.StartsWith("gdn:statpg:")) == 2, $"stats/cultures/page {page + 1}: a pager");
        }
        Expect(string.Join("\n", GardenCardChecks.Texts(GardenCards.BuildStats(w, name, 1, pages + 3))) == string.Join("\n", GardenCardChecks.Texts(GardenCards.BuildStats(w, name, 1, pages - 1))),
            "a page past the end shows the last");
        Expect(GardenCardChecks.Texts(summary).All(t => !t.StartsWith("## 🌱")) && GardenCardChecks.Texts(summary).Any(t => t.Contains("## Statistiques du potager de")), "the title, no emoji");
        Expect(GardenCardChecks.Buttons(summary).Any(b => b.CustomId == $"gdn:page:{A}:0" && b.Label == "Retour"), "Retour to the overview");
        Expect(GardenCardChecks.Buttons(summary).Any(b => b.CustomId == $"gdn:stats:{A}:0:0:0" && b.Style == ButtonStyle.Primary)
               && GardenCardChecks.Buttons(summary).Any(b => b.CustomId == $"gdn:stats:{A}:1:0:0" && b.Style == ButtonStyle.Secondary), "the selected tab is blurple");
        Expect(!GardenCardChecks.Buttons(summary).Any(b => b.CustomId.StartsWith("gdn:statpg:")), "no pager on the summary");

        var empty = GardenStats.Compute(new GardenProfile { UserId = A, Harvests = 5 }, [], [], []);
        var emptyText = string.Join("\n", GardenCardChecks.Texts(GardenCards.BuildStats(empty, "A", 0, 0)));
        Expect(emptyText.Contains("Rien n'est encore compté") && emptyText.Contains("5"), "an empty ledger says so, the harvest count still shows");
        Expect(emptyText.Contains("prochain semis") && !emptyText.Contains("prochaine récolte"), "the details start at the next sowing or purchase, not the next harvest");
        Expect(!emptyText.Contains("eilleur voisin"), "no neighbour line without a neighbour");
        // The card is shown to visitors too: it never says « ton » / « tu » about the garden's owner (the final review).
        var summaryText = string.Join("\n", GardenCardChecks.Texts(summary));
        Expect(summaryText.Contains("Meilleur voisin : <@") && summaryText.Contains("Voisin le plus aidé : <@")
               && !summaryText.Contains("Ton ") && !summaryText.Contains("Tu as"), "neighbour lines in the third person");
        Expect(GardenCardChecks.Texts(GardenCards.BuildStats(empty, "A", 1, 0)).Any(t => t.Contains("Aucune culture comptée")), "an empty Cultures tab says so");
        var one = GardenCards.BuildStats(empty, "A", 1, 0);
        Expect(!GardenCardChecks.Buttons(one).Any(b => b.CustomId.StartsWith("gdn:statpg:")), "one page, no pager");

        // « Statistiques » on the overview, for the owner and a visitor.
        var view = new GardenView(new GardenProfile { UserId = A }, new[] { new GardenPlot { Id = 7, UserId = A, Slot = 1, TypeKey = "potager", Size = 1 } },
            new Dictionary<int, IReadOnlyList<ulong>>());
        // « Retour » lands on the overview page « Statistiques » was clicked on (the final review).
        var back = GardenCards.BuildStats(w, name, 1, 2, 3);
        Expect(GardenCardChecks.Buttons(back).Any(b => b.CustomId == $"gdn:page:{A}:3" && b.Label == "Retour")
               && GardenCardChecks.AllIds(back).Where(i => i.StartsWith("gdn:stat")).All(i => i.EndsWith(":3")), "the overview page rides every stats id");
        var seven = new GardenView(new GardenProfile { UserId = A }, Enumerable.Range(1, 7).Select(i => new GardenPlot { Id = i, UserId = A, Slot = i, TypeKey = "potager", Size = 1 }).ToList(),
            new Dictionary<int, IReadOnlyList<ulong>>());
        Expect(GardenCardChecks.Buttons(GardenCards.Build(seven, A, "A", 1, DateTimeOffset.UnixEpoch)).Any(b => b.CustomId == $"gdn:stats:{A}:0:0:1"), "« Statistiques » carries its overview page");
        foreach (var viewer in new[] { A, B })
            Expect(GardenCardChecks.Buttons(GardenCards.Build(view, viewer, "A", 0, DateTimeOffset.UnixEpoch)).Any(b => b.CustomId == $"gdn:stats:{A}:0:0:0" && b.Label == "Statistiques"),
                $"« Statistiques » on the overview ({(viewer == A ? "owner" : "visitor")})");
    }
}
