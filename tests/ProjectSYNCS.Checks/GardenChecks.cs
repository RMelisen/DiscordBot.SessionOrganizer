using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

// 77. Le potager: the catalogue (types, products, the stored keys pinned append-only) and the pure
// rules (levels, units, help, prices). The numbers' balance is GardenSimulation's (section 78).
public static class GardenChecks
{
    private static Action<string> _fail = _ => { };

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("garden: " + what);
    }

    public static void Run(Action<string> fail)
    {
        _fail = fail;
        Catalog();
        Rules();
        try { Items(); }
        catch (Exception ex) { Expect(false, "items threw: " + ex); }
        try { Service().GetAwaiter().GetResult(); }
        catch (Exception ex) { Expect(false, "service threw: " + ex); }
        GardenCardChecks.Cards(_fail);
        GardenFoodChecks.Run(_fail);
        GardenStatsChecks.Run(_fail);
    }

    // A fresh in-memory database per scenario; the connection keeps it alive.
    internal sealed class Db : IDisposable
    {
        private readonly Microsoft.Data.Sqlite.SqliteConnection _conn = new("DataSource=:memory:");
        private readonly DbContextOptions<AppDbContext> _opts;

        public Db()
        {
            _conn.Open();
            _opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
            using var c = New();
            c.Database.EnsureCreated();
        }

        public AppDbContext New() => new(_opts);
        public GardenService Svc(AppDbContext c) => new(c);

        public void Fund(ulong user, long balance)
        {
            using var c = New();
            var w = c.PebbleWallets.FirstOrDefault(x => x.GuildId == Guild && x.UserId == user);
            if (w is null) c.PebbleWallets.Add(new PebbleWallet { GuildId = Guild, UserId = user, Balance = balance });
            else w.Balance = balance;
            c.SaveChanges();
        }

        public long Balance(ulong user)
        {
            using var c = New();
            return c.PebbleWallets.Where(x => x.GuildId == Guild && x.UserId == user).Select(x => x.Balance).FirstOrDefault();
        }

        public void SetXp(ulong user, long xp)
        {
            using var c = New();
            var p = c.GardenProfiles.FirstOrDefault(x => x.GuildId == Guild && x.UserId == user);
            if (p is null) c.GardenProfiles.Add(new GardenProfile { GuildId = Guild, UserId = user, Xp = xp });
            else p.Xp = xp;
            c.SaveChanges();
        }

        public async Task<GardenView> Start(ulong user, DateTimeOffset now)
        {
            using var c = New();
            return await Svc(c).GetOrStartAsync(Guild, user, now);
        }

        public async Task<GardenResult> Do(Func<GardenService, Task<GardenResult>> act)
        {
            using var c = New();
            return await act(Svc(c));
        }

        public async Task<T> Run<T>(Func<GardenService, Task<T>> act)
        {
            using var c = New();
            return await act(Svc(c));
        }

        public GardenPlot Plot(int id)
        {
            using var c = New();
            return c.GardenPlots.AsNoTracking().Single(p => p.Id == id);
        }

        public GardenProfile Profile(ulong user)
        {
            using var c = New();
            return c.GardenProfiles.AsNoTracking().Single(p => p.GuildId == Guild && p.UserId == user);
        }

        public int Held(ulong user, string key)
        {
            using var c = New();
            return c.InventoryItems.Where(i => i.GuildId == Guild && i.UserId == user && i.Key == key).Select(i => i.Quantity).FirstOrDefault();
        }

        public Dictionary<string, long> Dashboard()
        {
            using var c = New();
            return c.EconomyDailyStats.Where(s => s.GuildId == Guild).GroupBy(s => s.Metric).ToDictionary(g => g.Key, g => g.Sum(s => s.Value));
        }

        public void Dispose() => _conn.Dispose();
    }

    internal const ulong Guild = 10, A = 1, B = 2, C = 3, D = 4, E = 5;

    // GardenService against a real in-memory SQLite: start, sow, harvest, the races, buying, enlarging, helping.
    public static async Task Service()
    {
        var t0 = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        var potager = GardenCatalog.Type("potager")!;
        var carotte = GardenCatalog.Product("prod.carotte")!;
        var ready = GardenRules.ReadyAt(carotte, t0);

        // Start
        using (var db = new Db())
        {
            var v = await db.Start(A, t0);
            Expect(v.Plots.Count == 1 && v.Plots[0] is { TypeKey: "potager", Size: 1, Slot: 1, CropKey: null }, "a free Potager");
            await db.Start(A, t0);
            Expect(db.New().GardenPlots.Count() == 1, "starting twice makes one plot");
            using var c = db.New();
            Expect(await db.Svc(c).PeekAsync(Guild, B, t0) is null && !c.GardenProfiles.Any(p => p.UserId == B), "peeking creates nothing");
            Expect(await db.Svc(c).PeekAsync(Guild, A, t0) is { } peek && peek.Plots.Count == 1, "peeking sees a garden");
        }

        // Sow, harvest, units fixed at sowing
        using (var db = new Db())
        {
            var plot = (await db.Start(A, t0)).Plots[0].Id;
            await db.Start(B, t0);
            db.Fund(A, 1_000);
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.ble", t0))).Outcome == GardenOutcome.WrongType, "no wheat in a Potager");
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.poireau", t0))).Outcome == GardenOutcome.Locked, "level gate");
            Expect((await db.Do(s => s.SowAsync(Guild, B, plot, "prod.carotte", t0))).Outcome == GardenOutcome.NotOwner, "not your plot");
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0))).Outcome == GardenOutcome.Done, "sown");
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.salade", t0))).Outcome == GardenOutcome.Busy, "one crop at a time");
            Expect(db.Plot(plot) is { CropKey: "prod.carotte", Sowing: 1, ReadyAt: { } r } && r == ready, "ready after the grow time");

            Expect((await db.Do(s => s.HarvestAsync(Guild, A, plot, t0.AddHours(1)))).Outcome == GardenOutcome.NotReady, "too soon");
            Expect((await db.Do(s => s.HarvestAsync(Guild, B, plot, ready))).Outcome == GardenOutcome.NotOwner, "not yours to harvest");

            // Enlarging after sowing changes nothing for this crop, only for the next one.
            db.Fund(A, 1_000_000);
            Expect((await db.Do(s => s.EnlargeAsync(Guild, A, plot, 2, t0))).Outcome == GardenOutcome.Done, "enlarged");
            Expect(db.Plot(plot).Units == GardenRules.Units(carotte, potager, 1), "units fixed at sowing");

            var h = await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));
            Expect(h.Outcome == GardenOutcome.Done && h.Harvested.Single().Units == GardenRules.Units(carotte, potager, 1), "units as sown");
            Expect(db.Held(A, "prod.carotte") == h.Harvested.Single().Units, "into the inventory");
            Expect(db.Profile(A) is { Harvests: 1 } p && p.Xp == carotte.Xp, "the harvest's XP");
            Expect(db.Plot(plot) is { CropKey: null, ReadyAt: null, Units: 0 }, "the plot is idle again");
            Expect((await db.Do(s => s.HarvestAsync(Guild, A, plot, ready))).Outcome == GardenOutcome.Idle, "nothing to harvest twice");

            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", ready));
            Expect(db.Plot(plot) is { Sowing: 2 } q && q.Units == GardenRules.Units(carotte, potager, 2), "the next sowing uses the new size");
            var d = db.Dashboard();
            Expect(d.GetValueOrDefault(EconomyLog.ActHarvest) == 1 && d.GetValueOrDefault(EconomyLog.ItemHarvested) == h.Harvested.Single().Units, "harvest logged");
        }

        // Seeds (9.4.0): sowing costs SeedPrice for the plot's size, refused when too poor or when the menu
        // priced another size (or none: the pre-9.4.0 gdn:sow), nothing charged then.
        using (var db = new Db())
        {
            var plot = (await db.Start(A, t0)).Plots[0].Id;
            var seed1 = GardenRules.SeedPrice(carotte, potager, 1);
            db.Fund(A, seed1 - 1);
            var poor = await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0, 1));
            Expect(poor.Outcome == GardenOutcome.TooPoor && db.Balance(A) == seed1 - 1 && db.Plot(plot).CropKey is null, "seeds: too poor to sow, nothing charged");
            db.Fund(A, 1_000_000);
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0, -1))).Outcome == GardenOutcome.Stale && db.Balance(A) == 1_000_000,
                "seeds: a menu without a price (old gdn:sow) is Stale, nothing charged");
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0, 2))).Outcome == GardenOutcome.Stale && db.Plot(plot).CropKey is null,
                "seeds: a menu priced for another size is Stale");
            var sown = await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0, 1));
            Expect(sown.Outcome == GardenOutcome.Done && sown.Spent == seed1 && db.Balance(A) == 1_000_000 - seed1, "seeds: sowing charges the seed price");
            Expect(db.Dashboard().GetValueOrDefault(EconomyLog.SpendGarden) == seed1, "seeds: logged as garden spending");
            Expect((await db.Do(s => s.SowAsync(Guild, A, plot, "prod.salade", t0, 1))).Outcome == GardenOutcome.Busy && db.Balance(A) == 1_000_000 - seed1,
                "seeds: a busy plot charges nothing");
            await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));
            await db.Do(s => s.EnlargeAsync(Guild, A, plot, 2, ready));
            var before = db.Balance(A);
            var big = await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", ready, 2));
            Expect(big.Outcome == GardenOutcome.Done && big.Spent == GardenRules.SeedPrice(carotte, potager, 2) && before - db.Balance(A) == big.Spent
                   && big.Spent > seed1, "seeds: a bigger plot costs more to sow");
        }

        // HarvestTwiceOnce: the second context read the plot before the first one harvested it.
        using (var db = new Db())
        {
            var plot = (await db.Start(A, t0)).Plots[0].Id;
            db.Fund(A, 1_000);
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0));
            using var c1 = db.New();
            using var c2 = db.New();
            _ = c2.GardenPlots.Single(p => p.Id == plot);   // stale copy: ripe and full
            var r1 = await db.Svc(c1).HarvestAsync(Guild, A, plot, ready);
            var r2 = await db.Svc(c2).HarvestAsync(Guild, A, plot, ready);
            Expect(r1.Outcome == GardenOutcome.Done && r2.Outcome == GardenOutcome.Idle, "exactly one harvest wins the race");
            Expect(db.Held(A, "prod.carotte") == r1.Harvested.Single().Units, "counted once");
            Expect(db.Profile(A).Harvests == 1, "one harvest recorded");
        }

        // HarvestAll
        using (var db = new Db())
        {
            var plot1 = (await db.Start(A, t0)).Plots[0].Id;
            Expect((await db.Do(s => s.HarvestAllAsync(Guild, A, ready))).Outcome == GardenOutcome.Idle, "all idle");
            db.Fund(A, 10_000);
            var bought = await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0));
            var plot2 = bought.View!.Plots.Single(p => p.Slot == 2).Id;
            await db.Do(s => s.SowAsync(Guild, A, plot1, "prod.carotte", t0));
            await db.Do(s => s.SowAsync(Guild, A, plot2, "prod.salade", t0));
            Expect((await db.Do(s => s.HarvestAllAsync(Guild, A, t0.AddHours(1)))).Outcome == GardenOutcome.NotReady, "all growing");
            var some = await db.Do(s => s.HarvestAllAsync(Guild, A, ready));   // carotte 8 h, salade 12 h
            Expect(some.Outcome == GardenOutcome.Done && some.Harvested.Count == 1 && some.Harvested[0].ProductKey == "prod.carotte", "only the ripe plot");
            var rest = await db.Do(s => s.HarvestAllAsync(Guild, A, t0.AddHours(13)));
            Expect(rest.Outcome == GardenOutcome.Done && rest.Harvested.Single().ProductKey == "prod.salade", "the rest later");
        }

        // HarvestAll on two plots growing the same crop: one inventory stack with the summed count
        using (var db = new Db())
        {
            var plot1 = (await db.Start(A, t0)).Plots[0].Id;
            db.Fund(A, 10_000);
            var plot2 = (await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0))).View!.Plots.Single(p => p.Slot == 2).Id;
            await db.Do(s => s.SowAsync(Guild, A, plot1, "prod.carotte", t0));
            await db.Do(s => s.SowAsync(Guild, A, plot2, "prod.carotte", t0));
            GardenResult? both = null;
            try { both = await db.Do(s => s.HarvestAllAsync(Guild, A, ready)); }
            catch (Exception ex) { Expect(false, "harvest-all of one crop on two plots threw: " + ex.Message); }
            if (both is not null)
            {
                var sum = both.Harvested.Sum(h => h.Units);
                Expect(both.Outcome == GardenOutcome.Done && sum > 0, "harvest-all of one crop on two plots succeeds");
                Expect(db.Held(A, "prod.carotte") == sum, "the two plots' carottes are the summed count in the inventory");
                using var c = db.New();
                Expect(c.InventoryItems.Count(i => i.GuildId == Guild && i.UserId == A && i.Key == "prod.carotte") == 1, "one inventory stack, not two rows");
            }
        }

        // Level-up
        using (var db = new Db())
        {
            var plot = (await db.Start(A, t0)).Plots[0].Id;
            db.SetXp(A, GardenRules.XpFor(2) - carotte.Xp);
            db.Fund(A, 1_000);
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0));
            var h = await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));
            Expect(h.NewLevel == 2, "the harvest that crosses a level says so");
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", ready));
            Expect((await db.Do(s => s.HarvestAsync(Guild, A, plot, ready.AddHours(8)))).NewLevel == 0, "no level-up, no level");
        }

        // Buy and enlarge
        using (var db = new Db())
        {
            await db.Start(A, t0);
            Expect((await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0))).Outcome == GardenOutcome.TooPoor && db.Balance(A) == 0, "too poor, nothing charged");
            Expect((await db.Do(s => s.BuyAsync(Guild, A, "champ", 1, t0))).Outcome == GardenOutcome.Locked, "a locked type");
            Expect((await db.Do(s => s.BuyAsync(Guild, A, "nope", 1, t0))).Outcome == GardenOutcome.WrongType, "an unknown type");
            // Enough for the first plot and one cailloux short of a second: the stale copy still clears the
            // second price, so its save must hit the Balance token and the re-run must refuse.
            db.Fund(A, GardenRules.PlotPrice(1) + GardenRules.PlotPrice(2) - 1);
            using var c1 = db.New();
            using var c2 = db.New();
            _ = c2.PebbleWallets.Single(w => w.UserId == A);
            var r1 = await db.Svc(c1).BuyAsync(Guild, A, "potager", 1, t0);
            var r2 = await db.Svc(c2).BuyAsync(Guild, A, "potager", 1, t0);
            Expect(r1.Outcome == GardenOutcome.Done && r2.Outcome == GardenOutcome.Stale, "one purchase wins the race, the other finds the price moved");
            Expect(db.New().GardenPlots.Count() == 2 && db.Balance(A) == GardenRules.PlotPrice(2) - 1, "two plots, charged once");
            Expect(r1.Spent == GardenRules.PlotPrice(1) && r1.View!.Plots.Select(p => p.Slot).SequenceEqual(new[] { 1, 2 }), "the next slot");
            Expect(db.Dashboard().GetValueOrDefault(EconomyLog.SpendGarden) == GardenRules.PlotPrice(1), "logged");

            var plot = r1.View!.Plots[0].Id;
            db.Fund(A, GardenRules.EnlargePrice(potager, 2) - 1);
            Expect((await db.Do(s => s.EnlargeAsync(Guild, A, plot, 2, t0))).Outcome == GardenOutcome.TooPoor && db.Plot(plot).Size == 1, "enlarging too poor charges nothing");
            db.Fund(A, 1_000_000);
            for (var size = 2; size <= potager.MaxSize; size++)
            {
                var before = db.Balance(A);
                var e = await db.Do(s => s.EnlargeAsync(Guild, A, plot, size, t0));
                Expect(e.Outcome == GardenOutcome.Done && e.Spent == GardenRules.EnlargePrice(potager, size) && before - db.Balance(A) == e.Spent, $"enlarged to {size}");
            }
            Expect((await db.Do(s => s.EnlargeAsync(Guild, A, plot, potager.MaxSize + 1, t0))).Outcome == GardenOutcome.MaxSize, "no more than MaxSize");
            Expect((await db.Do(s => s.EnlargeAsync(Guild, B, plot, 2, t0))).Outcome == GardenOutcome.NotOwner, "not yours to enlarge");
            // A confirmation carries the price it showed: a repeat, or a step left open, charges nothing.
            var fresh = (await db.Do(s => s.BuyAsync(Guild, A, "potager", 2, t0))).View!.Plots.Single(p => p.Slot == 3).Id;
            Expect((await db.Do(s => s.EnlargeAsync(Guild, A, fresh, 2, t0))).Outcome == GardenOutcome.Done, "first growok");
            var afterFirst = db.Balance(A);
            var repeat = await db.Do(s => s.EnlargeAsync(Guild, A, fresh, 2, t0));
            Expect(repeat.Outcome == GardenOutcome.Stale && db.Balance(A) == afterFirst && db.Plot(fresh).Size == 2, "a second growok with the same toSize is Stale, nothing charged");
            Expect(repeat.View is not null, "a Stale refusal still carries the garden to redraw");
            var staleBuy = await db.Do(s => s.BuyAsync(Guild, A, "potager", 2, t0));   // three plots now
            Expect(staleBuy.Outcome == GardenOutcome.Stale && db.Balance(A) == afterFirst && db.New().GardenPlots.Count(p => p.UserId == A) == 3,
                "a buy at a stale plot count is Stale, nothing charged");
            // The step also pins the price it showed: a card drawn before a price change is Stale too.
            var wrongPrice = await db.Do(s => s.BuyAsync(Guild, A, "potager", 3, t0, expectedPrice: GardenRules.PlotPrice(3) - 10));
            Expect(wrongPrice.Outcome == GardenOutcome.Stale && db.Balance(A) == afterFirst && db.New().GardenPlots.Count(p => p.UserId == A) == 3,
                "a buy at a price no longer the next one is Stale, nothing charged");
        }

        // Help XP: a helper's first HelpXpPerDay helps of a Paris day pay XP, across gardens; later ones
        // still cut the time and count for the badge, but pay nothing.
        using (var db = new Db())
        {
            const ulong helper = 7000;
            var gardens = new List<(ulong Owner, int Plot)>();
            for (var i = 1; i <= GardenRules.HelpXpPerDay + 1; i++)
            {
                var owner = helper + (ulong)i;
                var p = (await db.Start(owner, t0)).Plots[0].Id;
                db.Fund(owner, 1_000);
                await db.Do(s => s.SowAsync(Guild, owner, p, "prod.carotte", t0));
                gardens.Add((owner, p));
            }
            foreach (var (owner, p) in gardens)
                Expect((await db.Do(s => s.HelpAsync(Guild, helper, owner, p, false, false, t0))).Outcome == GardenOutcome.Done, $"help in garden {owner}");
            Expect(db.Profile(helper) is { } hp && hp.HelpsGiven == GardenRules.HelpXpPerDay + 1 && hp.Xp == GardenRules.HelpXpPerDay * GardenRules.HelpXp,
                "help XP stops after HelpXpPerDay helps a day");
            Expect(db.Plot(gardens[^1].Plot).Helps == 1, "a help past the XP cap still cuts the time");
        }

        // The owner's test tools (/debug garden): ripen, level, forget today's helps, reset.
        using (var db = new Db())
        {
            const ulong owner = 7100, helper = 7101;
            var plot = (await db.Start(owner, t0)).Plots[0].Id;
            db.Fund(owner, 1_000);
            Expect(await db.Run(s => s.DebugRipenAsync(Guild, owner, t0)) == 0, "ripen: nothing growing, nothing ripened");
            await db.Do(s => s.SowAsync(Guild, owner, plot, "prod.carotte", t0));
            Expect(await db.Run(s => s.DebugRipenAsync(Guild, owner, t0.AddMinutes(1))) == 1 && GardenRules.IsReady(db.Plot(plot).ReadyAt, t0.AddMinutes(1)),
                "ripen: the growing crop is ripe now");
            Expect((await db.Do(s => s.HarvestAsync(Guild, owner, plot, t0.AddMinutes(1)))).Outcome == GardenOutcome.Done, "ripen: and it harvests");

            Expect(await db.Run(s => s.DebugSetLevelAsync(Guild, owner, 7)) > 0 && GardenRules.LevelFor(db.Profile(owner).Xp) == 7
                   && db.Profile(owner).Xp == GardenRules.XpFor(7), "level: the XP is the start of the level");
            await db.Run(s => s.DebugSetLevelAsync(Guild, owner, 99));
            Expect(GardenRules.LevelFor(db.Profile(owner).Xp) == 99, "level: past the last unlock, no cap");

            await db.Do(s => s.SowAsync(Guild, owner, plot, "prod.carotte", t0.AddMinutes(2)));
            Expect((await db.Do(s => s.HelpAsync(Guild, helper, owner, plot, false, false, t0.AddMinutes(3)))).Outcome == GardenOutcome.Done, "a help to forget");
            Expect(await db.Run(s => s.HelpsGivenOnAsync(Guild, helper, t0.AddMinutes(3))) == 1, "helps given today: one");
            Expect(await db.Run(s => s.DebugForgetHelpsTodayAsync(Guild, helper, t0.AddMinutes(3))) == 1 && db.Plot(plot).Helps == 1,
                "helps: today's row forgotten, the plot keeps its count");
            Expect((await db.Do(s => s.HelpAsync(Guild, helper, owner, plot, false, false, t0.AddMinutes(4)))).Outcome == GardenOutcome.Done,
                "helps: the same garden can be helped again the same day");

            var text = DebugModule.GardenToolsModule.Describe((await db.Do(s => s.SowAsync(Guild, owner, plot, "prod.carotte", t0))).View, "Quelqu'un", 7, t0);
            Expect(text.Contains("5/5 avec XP") && text.Contains($"#{plot}"), $"show: the XP cap and the plot id ({text})");

            Expect(await db.Run(s => s.DebugResetAsync(Guild, owner)) == 1, "reset: one plot removed");
            using (var c = db.New())
                Expect(!c.GardenPlots.Any(p => p.UserId == owner) && !c.GardenProfiles.Any(p => p.UserId == owner) && !c.GardenHelps.Any(h => h.OwnerId == owner),
                    "reset: profile, plots and helps received are gone");
            Expect((await db.Start(owner, t0)).Plots.Single() is { Slot: 1, Size: 1, CropKey: null }, "reset: the next view starts afresh");
            Expect(DebugModule.GardenToolsModule.Describe(null, "Personne", 0, t0).Contains("pas de potager"), "show: no garden");
        }

        // Help
        using (var db = new Db())
        {
            var plot = (await db.Start(A, t0)).Plots[0].Id;
            var idle = (await db.Start(B, t0)).Plots[0].Id;
            db.Fund(A, 1_000);
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0));
            Expect((await db.Do(s => s.HelpAsync(Guild, A, A, plot, false, false, t0))).Outcome == GardenOutcome.OwnGarden, "never your own");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, plot, true, false, t0))).Outcome == GardenOutcome.Bot, "no bots");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, 9999, false, false, t0))).Outcome == GardenOutcome.UnknownPlot, "no such plot");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, idle, false, false, t0))).Outcome == GardenOutcome.UnknownPlot, "a plot of someone else's garden");
            Expect((await db.Do(s => s.HelpAsync(Guild, A, B, idle, false, false, t0))).Outcome == GardenOutcome.Idle, "an idle plot");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, plot, false, false, ready.AddHours(1)))).Outcome == GardenOutcome.AlreadyReady, "a ripe crop");
            Expect(db.New().GardenHelps.Count() == 0 && !db.New().GardenProfiles.Any(p => p.UserId == B && p.HelpsGiven > 0), "stale helps leave no trace");

            var before = db.Plot(plot).ReadyAt!.Value;
            var h = await db.Do(s => s.HelpAsync(Guild, B, A, plot, false, false, t0));
            Expect(h.Outcome == GardenOutcome.Done && db.Plot(plot).ReadyAt == GardenRules.AfterHelp(before, t0) && db.Plot(plot).Helps == 1, "the cut applied");
            Expect(h.View!.HelpersByPlot[plot].SequenceEqual(new[] { B }), "the helper is listed on the plot");
            using (var c = db.New())
                Expect(c.GardenHelps.Single() is { } row && row.CutSeconds == (long)Math.Round((before - db.Plot(plot).ReadyAt!.Value).TotalSeconds) && row.Sowing == 1 && row.Day == AppTime.DayKey(t0), "the help row");
            Expect(db.Profile(B) is { HelpsGiven: 1 } pb && pb.Xp == GardenRules.HelpXp, "the helper's XP");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, plot, false, false, t0.AddHours(1)))).Outcome == GardenOutcome.AlreadyHelpedToday, "once a day per garden");
            Expect((await db.Do(s => s.HelpAsync(Guild, C, A, plot, false, false, t0))).Outcome == GardenOutcome.Done, "a second helper");
            using (var c = db.New())
            {
                Expect(db.Profile(C).HelpsGiven == 1, "the helper has a profile");
                Expect(await db.Svc(c).PeekAsync(Guild, C, t0) is null, "a helper who never started a garden has none to peek");
            }
            Expect((await db.Do(s => s.HelpAsync(Guild, D, A, plot, false, false, t0))).Outcome == GardenOutcome.Done, "a third helper");
            Expect((await db.Do(s => s.HelpAsync(Guild, E, A, plot, false, false, t0))).Outcome == GardenOutcome.HelpsFull, "the fourth finds it full");
            Expect(db.Dashboard().GetValueOrDefault(EconomyLog.ActGardenHelp) == 3, "helps logged");
            Expect((await db.Do(s => s.HarvestAsync(Guild, A, plot, ready))).Outcome == GardenOutcome.Done, "the cut crop ripens earlier or equal");
        }

        // The help day is the Paris day, not the UTC one; a new sowing starts its helps over.
        using (var db = new Db())
        {
            var late = new DateTimeOffset(2026, 12, 7, 22, 0, 0, TimeSpan.Zero);   // 23:00 in Paris
            db.SetXp(A, GardenRules.XpFor(3));
            var plot = (await db.Start(A, late)).Plots[0].Id;
            db.Fund(A, 1_000);
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.tomate", late));
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, plot, false, false, late.AddMinutes(30)))).Outcome == GardenOutcome.Done, "helped at 23:30 Paris");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, plot, false, false, late.AddMinutes(45)))).Outcome == GardenOutcome.AlreadyHelpedToday, "still the same Paris day");
            Expect((await db.Do(s => s.HelpAsync(Guild, B, A, plot, false, false, late.AddHours(1.5)))).Outcome == GardenOutcome.Done, "00:30 Paris is a new day, though still the same UTC day");
            var rdy = db.Plot(plot).ReadyAt!.Value;
            await db.Do(s => s.HarvestAsync(Guild, A, plot, rdy));
            await db.Do(s => s.SowAsync(Guild, A, plot, "prod.tomate", rdy));
            var view = await db.Do(s => s.HelpAsync(Guild, C, A, plot, false, false, rdy.AddHours(1)));
            Expect(view.Outcome == GardenOutcome.Done && view.View!.HelpersByPlot[plot].SequenceEqual(new[] { C }) && db.Plot(plot).Helps == 1, "a new sowing counts its own helps");
        }
    }

    // The harvest as inventory items: kind, price, shop, names, emoji names, the sale on a real
    // in-memory SQLite, and the « Récoltes » page against the 6000 cap with every icon uploaded.
    public static void Items()
    {
        foreach (var p in GardenCatalog.Products)
        {
            var item = ItemCatalog.ByKey(p.Key);
            Expect(item is { Kind: ItemKind.Produce }, $"{p.Key} is a produce item");
            Expect(item is not null && ItemCatalog.UnitSellPrice(item) == p.Price, $"{p.Key} sells at its own price");
        }
        Expect(ItemCatalog.Produce.Count() == GardenCatalog.Products.Count, "one item per product");
        Expect(ItemCatalog.UnitSellPrice(ItemCatalog.ByKey("col.galet")!) == ItemCatalog.SellPrice(ItemRarity.Common), "collectibles keep the rarity table");
        Expect(ItemCatalog.UnitSellPrice(ItemCatalog.ByKey(ItemCatalog.SoapKey)!) == ItemCatalog.SellPrice(ItemRarity.Common), "care items keep the rarity table");
        Expect(ItemCatalog.Shop.All(s => s.Item.Kind != ItemKind.Produce), "produce is never in the shop");
        Expect(ItemCatalog.Collectibles.All(i => i.Kind == ItemKind.Collectible), "produce is not a collectible");

        // Case ignored: « tulipe » and the « Tulipe » accessory read the same in a picker.
        var clear = ItemCatalog.Produce.Select(ItemCatalog.ClearName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var clashes = ItemCatalog.All.Where(i => i.Kind != ItemKind.Produce && clear.Contains(ItemCatalog.ClearName(i))).Select(i => i.Key).ToList();
        Expect(clashes.Count == 0, $"no produce shares a printed name with another item, case ignored: {string.Join(", ", clashes)}");
        Expect(clear.Count == GardenCatalog.Products.Count, "produce names are distinct");
        // A whole harvest at size 6 goes in one /inventory sell, give or trade (9.1.0: harvests run to hundreds).
        var biggest = GardenCatalog.Products.Max(p => GardenRules.Units(p, GardenCatalog.Type(p.Types[0])!, 6));
        var quantityCaps = typeof(ProjectSYNCS.Commands.InventoryModule).GetMethods()
            .SelectMany(m => m.GetParameters()).Where(p => p.Name is "quantity" or "giveQuantity" or "wantQuantity")
            .Select(p => p.GetCustomAttributes(typeof(Discord.Interactions.MaxValueAttribute), false).Cast<Discord.Interactions.MaxValueAttribute>().Single().Value).ToList();
        Expect(quantityCaps.Count == 4 && quantityCaps.All(c => c >= biggest), $"sell, give and trade take a whole size-6 harvest ({biggest}): caps {string.Join(", ", quantityCaps)}");
        // No drawn icons for now: a product shows its catalogue emoji, and its old pr_ emoji is stale.
        Expect(GardenCatalog.Products.All(p => ItemEmojis.EmojiName(p.Key) is null), "products have no emoji name");
        Expect(GardenCatalog.Products.All(p => GardenText.ProductEmoji(p) == p.Emoji && p.Emoji.Length > 0), "products show their catalogue emoji");
        var noSprites = new[] { new IconSource("x.png", "col.galet", "c_galet") };
        Expect(ItemEmojis.StaleNames(new[] { "pr_carotte", "pr_orge_v2" }, noSprites).Count == 2, "the old produce emojis are stale");
        var iconDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "ProjectSYNCS", "Assets", "Icons");
        if (Directory.Exists(iconDir))
            Expect(GardenCatalog.Products.All(p => !File.Exists(Path.Combine(iconDir, p.Key + ".png"))), "no product icon file is shipped");

        SellAsync().GetAwaiter().GetResult();
        ProducePage();
    }

    private const ulong G = 2000, Me = 77;

    private static async Task SellAsync()
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        using (var c = new AppDbContext(opts)) c.Database.EnsureCreated();
        var now = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        var carotte = GardenCatalog.Product("prod.carotte")!;
        var porc = GardenCatalog.Product("prod.porc")!;

        using (var c = new AppDbContext(opts))
        {
            await InventoryService.AddAsync(c, G, Me, carotte.Key, 3, now);
            await InventoryService.AddAsync(c, G, Me, porc.Key, 2, now);
            await InventoryService.AddAsync(c, G, Me, "col.galet", 4, now);
            await c.SaveChangesAsync();
        }

        (InventoryService.GiveOutcome Outcome, long Earned, long Balance) r;
        using (var c = new AppDbContext(opts)) r = await new InventoryService(c, null!).SellAsync(G, Me, carotte.Key, 3);
        Expect(r.Outcome == InventoryService.GiveOutcome.Given, "selling produce goes through");
        Expect(r.Earned == 3 * carotte.Price, "paid per product");
        using (var c = new AppDbContext(opts)) r = await new InventoryService(c, null!).SellAsync(G, Me, porc.Key, 2);
        Expect(r.Earned == 2 * porc.Price && r.Balance == 3 * carotte.Price + 2 * porc.Price, "the dearer product pays its own price, and the wallet adds up");
        long produce;
        using (var c = new AppDbContext(opts)) r = await new InventoryService(c, null!).SellAsync(G, Me, "col.galet", 4);
        Expect(r.Earned == 4 * ItemCatalog.SellPrice(ItemRarity.Common), "a collectible still sells by rarity");

        using (var c = new AppDbContext(opts))
        {
            var dashboard = await c.EconomyDailyStats.Where(s => s.GuildId == G).GroupBy(s => s.Metric).ToDictionaryAsync(g => g.Key, g => g.Sum(s => s.Value));
            produce = 3 * carotte.Price + 2 * porc.Price;
            Expect(dashboard.GetValueOrDefault(EconomyLog.EarnProduce) == produce, "logged as produce");
            Expect(dashboard.GetValueOrDefault(EconomyLog.EarnSale) == 4 * ItemCatalog.SellPrice(ItemRarity.Common), "a collectible is logged as a sale, apart");
            var held = await c.InventoryItems.Where(i => i.GuildId == G && i.UserId == Me && i.Key == carotte.Key).SingleAsync();
            Expect(held.Quantity == 0, "the sold crop is gone (the row stays)");
        }
        using (var c = new AppDbContext(opts)) r = await new InventoryService(c, null!).SellAsync(G, Me, carotte.Key, 1);
        Expect(r.Outcome == InventoryService.GiveOutcome.NotEnough, "no selling what is not held");

        Expect(new[] { EconomyLog.EarnProduce }.All(EconomyLog.Earnings.Contains) && EconomyLog.Spendings.Contains(EconomyLog.SpendGarden)
               && EconomyLog.Activities.Contains(EconomyLog.ActHarvest) && EconomyLog.Activities.Contains(EconomyLog.ActGardenHelp)
               && EconomyLog.Findings.Contains(EconomyLog.ItemHarvested), "the five metrics are on the dashboard's lists");
    }

    // The « Récoltes » page, every product held in bulk and every icon uploaded (the longest markup):
    // under Discord's 6000 across the embed, plain when empty.
    private static void ProducePage()
    {
        var held = GardenCatalog.Products
            .Select(p => new InventoryItem { GuildId = G, UserId = Me, Key = p.Key, Quantity = 99 }).ToList();
        try
        {
            foreach (var p in GardenCatalog.Products)
                ItemEmojis.Set(p.Key, ItemEmojis.Markup(ItemEmojis.EmojiName(p.Key)!, 123456789012345678UL));
            var (embed, components) = InventoryModule.BuildInventoryPage(held, 0, 123456789, InventoryPage.Produce);
            Expect(embed.Length <= 6000, $"the produce page fits Discord's cap ({embed.Length})");
            Expect(embed.Fields.Sum(f => f.Value.Length) > 0 && embed.Fields.All(f => f.Value.Length <= 1024), "the produce page's field fits 1024");
            Expect(embed.Title.Contains("récoltes"), "the produce page is titled");
            Expect(components.Components.OfType<Discord.ActionRowComponent>().Sum(r => r.Components.Count) <= 5, "the page row holds at most five buttons");
        }
        finally { ItemEmojis.Clear(); }

        var (empty, _) = InventoryModule.BuildInventoryPage(new List<InventoryItem>(), 0, 0, InventoryPage.Produce);
        Expect(empty.Fields.Length == 0 && empty.Description.Contains("Aucune récolte"), "an empty page says so plainly");
    }

    // Append-only: a stored key never moves nor goes; new ones go at the end of the catalogue.
    private static readonly string[] OldKeys =
    {
        "prod.carotte", "prod.salade", "prod.poireau", "prod.tomate", "prod.potiron",
        "prod.ble", "prod.orge", "prod.lin", "prod.sarrasin", "prod.riz",
        "prod.pomme", "prod.poire", "prod.prune", "prod.noix",
        "prod.oeufs", "prod.lait", "prod.poulet", "prod.porc",
        "prod.miel", "prod.cire",
        "prod.poisson", "prod.ecrevisses", "prod.crevettes", "prod.huitres",
    };

    private static Product Get(string key) => GardenCatalog.Product(key)!;
    private static PlotType TypeOf(string key) => GardenCatalog.Type(key)!;

    public static void Catalog()
    {
        Expect(GardenCatalog.Types.Select(t => t.Key).SequenceEqual(new[] { "potager", "champ", "verger", "elevage", "rucher", "pecherie", "aromates", "bassecour", "parterre", "vigne", "simples" }), "the eleven types, appended");
        Expect(GardenCatalog.Products.Count == 102, $"102 products ({GardenCatalog.Products.Count})");
        Expect(GardenCatalog.Products.Take(24).Select(p => p.Key).SequenceEqual(OldKeys), "the 24 old keys keep their order");
        Expect(GardenRules.Units(Get("prod.carotte"), TypeOf("potager"), 1) == 16 && GardenRules.Units(Get("prod.carotte"), TypeOf("champ"), 1) == 24, "16 kg at home, ×1.5 in a Champ");
        Expect(GardenRules.Units(Get("prod.ble"), TypeOf("champ"), 1) == 16, "a Champ crop at home is not multiplied");
        Expect(GardenRules.Area(TypeOf("aromates"), 2) == 1.5 && GardenRules.Area(TypeOf("potager"), 6) == 14, "areas follow the +50 % steps");
        Expect(GardenCatalog.CropsFor("champ", 20).Count == 25 && GardenCatalog.Types.All(t => GardenCatalog.CropsFor(t.Key, 20).Count <= 25), "every sow menu fits 25");
        Expect(GardenCatalog.CropsFor("potager", 1).Count == 5 && GardenCatalog.CropsFor("aromates", 1).Count == 3, "eight crops at level 1");
        Expect(Get("prod.oeufs").Types.SequenceEqual(new[] { "bassecour" }) && Get("prod.poulet").Types.SequenceEqual(new[] { "bassecour" }), "œufs and poulet moved to the Basse-cour");
        var emojis = GardenCatalog.Products.Where(p => p.Emoji != "🌰").Select(p => p.Emoji).ToList();
        Expect(emojis.Distinct().Count() == emojis.Count && GardenCatalog.Products.Count(p => p.Emoji == "🌰") == 2, "one emoji per product but the two nuts");
        Expect(ItemCatalog.ByKey("col.cerise")!.Name == "Cerise sauvage" && ItemCatalog.ByKey("col.chataigne")!.Name == "Châtaigne sauvage", "the foraged cherry and chestnut are « sauvage »");
        Expect(GardenCatalog.Types.Where(t => t.Key != "champ").All(t => t.YieldFactor == 1.0) && TypeOf("champ").YieldFactor == 1.5, "only the Champ multiplies a guest crop");
        Expect(GardenCatalog.Type("potager")!.UnlockLevel == 1, "the starter is open at level 1");
        Expect(GardenCatalog.StarterType == "potager", "the starter type");
        Expect(GardenCatalog.Type("nope") is null && GardenCatalog.Product("prod.nope") is null, "unknown keys give null");
        Expect(GardenCatalog.Products.Select(p => p.Key).Distinct().Count() == GardenCatalog.Products.Count, "product keys unique");
        Expect(GardenCatalog.Products.All(p => p.Key.StartsWith("prod.")), "prod. prefix");
        Expect(GardenCatalog.Products.All(p => p.Types.Count > 0 && p.Types.All(t => GardenCatalog.Type(t) is not null)), "every product grows somewhere real");
        Expect(GardenCatalog.Products.Where(p => p.Types.Contains("potager")).All(p => p.Types.Contains("champ")), "the Champ grows every Potager crop");
        Expect(new[] { "prod.ble", "prod.orge", "prod.lin", "prod.sarrasin", "prod.riz" }.All(k => !GardenCatalog.Product(k)!.Types.Contains("potager")), "never the other way round");
        Expect(GardenCatalog.Products.All(p => p.GrowHours is >= 8 and <= 120), "8 h to 120 h");
        Expect(Enumerable.Range(2, GardenRules.LastUnlockLevel - 1).All(l => GardenRules.UnlocksAt(l).Count > 0), "every level up to the last unlock opens something");
        Expect(GardenRules.UnlocksAt(GardenRules.LastUnlockLevel + 1).Count == 0, "LastUnlockLevel is the last level that opens something");
        Expect(GardenCatalog.Products.All(p => p.Price > 0 && p.BaseUnits > 0 && p.Xp > 0), "positive numbers");
        Expect(GardenCatalog.Products.All(p => p.Unit is not null && p.Noun.Length > 0), "every product has a unit and its words");

        // Unlocks: types and products by level 15 / 20, a product never before its type.
        Expect(GardenCatalog.Types.All(t => t.UnlockLevel <= 15), "every type open by level 15");
        Expect(GardenCatalog.Products.All(p => p.UnlockLevel <= GardenRules.LastUnlockLevel), "every product open by level 20");
        Expect(GardenCatalog.Products.All(p => p.Types.Any(t => GardenCatalog.Type(t)!.UnlockLevel <= p.UnlockLevel)), "no crop before a type that grows it");
        Expect(GardenCatalog.Types.All(t => t.MaxSize >= 2 && t.YieldFactor > 0 && t.AreaOne > 0 && t.AreaUnit.Length > 0), "every type can be enlarged and has an area");

        // Long crops pay slightly less per hour than short ones, per run more.
        var short8 = GardenCatalog.Products.Where(p => p.GrowHours <= 12).ToList();
        var long72 = GardenCatalog.Products.Where(p => p.GrowHours >= 72).ToList();
        Expect(short8.Count > 0 && long72.Count > 0, "short and long crops exist");
        double Hourly(Product p) => (double)p.BaseUnits * p.Price / p.GrowHours;
        Expect(long72.Average(Hourly) < short8.Average(Hourly), "long crops pay less per hour");
        Expect(long72.Average(p => (double)p.BaseUnits * p.Price) > short8.Average(p => (double)p.BaseUnits * p.Price), "long crops pay more per run");
    }

    public static void Rules()
    {
        var t0 = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        var ready = t0.AddHours(10);

        // Seeds (9.4.0): every crop has a price, every sowing pays at least 1, a bigger plot never pays less,
        // and no sowing anywhere costs as much as its harvest sells for.
        foreach (var p in GardenCatalog.Products)
        {
            Expect(p.Seed >= 1, $"{p.Key}: a seed price");
            foreach (var t in p.Types.Select(k => GardenCatalog.Type(k)!))
                for (var size = 1; size <= t.MaxSize; size++)
                {
                    var seed = GardenRules.SeedPrice(p, t, size);
                    Expect(seed >= 1 && (size == 1 || seed >= GardenRules.SeedPrice(p, t, size - 1)), $"{p.Key} in {t.Key} size {size}: seed {seed} rises with size");
                    Expect(seed < GardenRules.Units(p, t, size) * p.Price, $"{p.Key} in {t.Key} size {size}: seed {seed} under the harvest's value");
                }
        }
        var carrot = GardenCatalog.Product("prod.carotte")!;
        Expect(GardenRules.SeedPrice(carrot, GardenCatalog.Type("potager")!, 1) == carrot.Seed, "size 1 at home pays the catalogue seed price");

        Expect(GardenRules.AfterHelp(ready, t0) == t0.AddHours(9), "−10 % of the time left");
        Expect(GardenRules.AfterHelp(ready, ready.AddHours(1)) == ready, "a ready crop is not moved");
        Expect(GardenRules.AfterHelp(ready, ready) == ready, "ready exactly now is not moved");
        Expect(GardenRules.LevelFor(0) == 1 && GardenRules.LevelFor(-5) == 1, "level 1 at the bottom");
        Expect(GardenRules.LevelFor(GardenRules.XpFor(GardenRules.LastUnlockLevel + 1)) == GardenRules.LastUnlockLevel + 1
               && GardenRules.LevelFor(GardenRules.XpFor(500)) == 500, "no cap: the level keeps rising past the last unlock");
        Expect(GardenRules.LevelFor(long.MaxValue) == GardenRules.LevelCeiling && GardenRules.XpFor(GardenRules.LevelCeiling) > 0,
            "the overflow ceiling: no wrap, no hang");
        Expect(GardenRules.XpFor(1) == 0, "level 1 costs nothing");
        // ScaleGardenXp multiplied stored XP by 10: every threshold must be exactly ten times the 9.0.0 one,
        // or someone sitting on a threshold loses a level.
        Expect(Enumerable.Range(2, GardenRules.LastUnlockLevel - 1).All(l => GardenRules.XpFor(l) == 10 * (long)Math.Round(2.5 * Math.Pow(l - 1, 2.5))),
            "every level threshold is ten times the 9.0.0 one (ScaleGardenXp)");
        Expect(GardenRules.HelpXp == 15 && GardenCatalog.Product("prod.carotte")!.Xp == 5, "harvest and help XP are five times the 9.0.0 values");
        Expect(Enumerable.Range(1, 999).All(l => GardenRules.XpFor(l + 1) > GardenRules.XpFor(l)), "XP strictly rising");
        Expect(Enumerable.Range(1, 1000).All(l => GardenRules.LevelFor(GardenRules.XpFor(l)) == l && (l == 1 || GardenRules.LevelFor(GardenRules.XpFor(l) - 1) == l - 1)), "LevelFor inverts XpFor");
        // 9.1.0: each new plot costs half again the one before (the owner chose a rising price over a cap).
        Expect(new[] { 1, 2, 3, 4, 5 }.Select(GardenRules.PlotPrice).SequenceEqual(new[] { 2560L, 3840, 5760, 8640, 12960 }),
            "the second plot costs 2 560, then each new plot half again the last");
        Expect(Enumerable.Range(1, 60).All(n => GardenRules.PlotPrice(n + 1) > GardenRules.PlotPrice(n) && GardenRules.PlotPrice(n) % 10 == 0),
            "every new plot dearer than the last, in round tens");
        Expect(GardenRules.PlotPrice(0) == 2560 && GardenRules.PlotPrice(10_000) > 0 && GardenRules.PlotPrice(10_000) == GardenRules.PlotPrice(1_000),
            "no overflow however many plots, and none cheaper than the second");
        Expect(GardenCatalog.Types.All(t => Enumerable.Range(1, t.MaxSize).All(s => GardenRules.Units(GardenCatalog.CropsFor(t.Key, GardenRules.LastUnlockLevel)[0], t, s) >= 1)), "never zero units");
        Expect(GardenCatalog.Types.All(t => Enumerable.Range(2, t.MaxSize - 2).All(s => GardenRules.EnlargePrice(t, s + 1) > GardenRules.EnlargePrice(t, s))), "each enlargement dearer");
        var prices = new[] { 2560L, 10240, 20480, 40960, 81920 };
        Expect(GardenCatalog.Types.All(t => t.MaxSize == 6 && Enumerable.Range(2, 5).All(s => GardenRules.EnlargePrice(t, s) == prices[s - 2])),
            "size 6; enlarging costs 2 560, 10 240, 20 480, 40 960, 81 920 on every type");

        // Units in French (9.1.0).
        Expect(GardenText.Amount(Get("prod.carotte"), 16) == "16 kg de carottes" && GardenText.Amount(Get("prod.carotte"), 1) == "1 kg de carottes", "kg");
        Expect(GardenText.Amount(Get("prod.salade"), 1) == "1 salade" && GardenText.Amount(Get("prod.salade"), 24) == "24 salades", "pieces");
        Expect(GardenText.Amount(Get("prod.oeufs"), 20) == "20 boîtes d'œufs" && GardenText.Amount(Get("prod.miel"), 1) == "1 pot de miel", "units, elision");
        Expect(GardenText.Amount(Get("prod.riz"), 1260) == $"{LevelCardUi.Xp(1260)} kg de riz", "thousands are grouped like every number she prints");
        Expect(GardenText.PriceLabel(Get("prod.carotte")) == "1 caillou le kg" && GardenText.PriceLabel(Get("prod.potiron")) == "12 cailloux pièce", "price per unit");
        Expect(GardenText.AreaLabel(TypeOf("aromates"), 2) == "1,5 m²" && GardenText.AreaLabel(TypeOf("verger"), 6) == "7 arbres" && GardenText.AreaLabel(TypeOf("potager"), 1) == "4 m²", "areas");
        Expect(GardenCatalog.Products.All(p => GardenText.Amount(p, 2).StartsWith("2 ") && !GardenText.Amount(p, 2).Contains("  ")), "every product reads");
        Expect(GardenText.Harvested(new[] { new HarvestLine("prod.carotte", 16, 5), new HarvestLine("prod.carotte", 8, 5) }) == "🥕 24 kg de carottes", "a harvest line sums and reads in units");
        var bag = ItemCatalog.ByKey("prod.oeufs")!;
        Expect(ItemCatalog.Amount(bag, 3) == "🥚 3 boîtes d'œufs" && ItemCatalog.Amount(ItemCatalog.ByKey("col.galet")!, 3) == "🪨 Galet ×3", "items: produce in units, the rest ×n");
        // Review minors (9.1.0): pickers and the trade's holdings count produce in its unit.
        var carotteItem = ItemCatalog.ByKey("prod.carotte")!;
        var galet = ItemCatalog.ByKey("col.galet")!;
        Expect(ItemCatalog.CountLabel(carotteItem, 16) == "16 kg" && ItemCatalog.CountLabel(bag, 1) == "1 boîte" && ItemCatalog.CountLabel(ItemCatalog.ByKey("prod.salade")!, 24) == "24"
            && ItemCatalog.CountLabel(galet, 3) == "3" && ItemCatalog.CountLabel(carotteItem, 1260) == $"{LevelCardUi.Xp(1260)} kg", "a count: the unit for produce, a bare number otherwise");
        Expect(ItemCatalog.HeldLine(carotteItem, 16) == "🥕 carotte · 16 kg" && ItemCatalog.HeldLine(ItemCatalog.ByKey("prod.salade")!, 24) == "🥬 salade ×24"
            && ItemCatalog.HeldLine(galet, 3) == "🪨 Galet ×3", "a picker line: produce in its unit, pieces and the rest ×n");
        Expect(PlynlingText.TradeHolding(carotteItem, 1, 16, 2, 0).Contains("**16 kg**") && PlynlingText.TradeHolding(galet, 1, 3, 2, 0).Contains("**3**"), "trade holdings in units");
        // A long field goes on in more fields, every line kept, in order, none past the cap.
        var many = Enumerable.Range(0, 120).Select(i => $"ligne {i} " + new string('x', 30)).ToList();
        var chunks = FieldChunks.Split(many, 1024);
        Expect(chunks.Count > 1 && chunks.All(c => c.Length <= 1024) && string.Join("\n", chunks) == string.Join("\n", many), "a long field splits at 1024, nothing lost");
        Expect(FieldChunks.Split(new[] { "a", "b" }, 1024).SequenceEqual(new[] { "a\nb" }), "a short field stays one");
        // Sow menus read by level (stable: catalogue order within a level).
        Expect(GardenCatalog.Types.All(t => GardenCatalog.CropsFor(t.Key, 20).Select(p => p.UnlockLevel).SequenceEqual(GardenCatalog.CropsFor(t.Key, 20).Select(p => p.UnlockLevel).OrderBy(l => l))),
            "every sow menu lists crops by level");

        var potager = GardenCatalog.Type("potager")!;
        var carotte = GardenCatalog.Product("prod.carotte")!;
        Expect(GardenRules.Units(carotte, potager, 2) > GardenRules.Units(carotte, potager, 1), "enlarging pays");
        Expect(GardenRules.ReadyAt(carotte, t0) == t0.AddHours(carotte.GrowHours), "ready after the grow time");
        Expect(!GardenRules.IsReady(null, t0) && !GardenRules.IsReady(ready, t0) && GardenRules.IsReady(ready, ready), "IsReady");
        Expect(GardenRules.UnlocksAt(1).Contains("potager") && GardenRules.UnlocksAt(1).Contains("prod.carotte"), "level 1 opens the Potager and its first crops");
        Expect(GardenRules.UnlocksAt(4).Contains("champ") && GardenRules.UnlocksAt(4).Contains("prod.ble"), "level 4 opens the Champ");
    }
}
