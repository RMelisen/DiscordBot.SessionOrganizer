using Microsoft.EntityFrameworkCore;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using Db = StatsChecks.Db;

// 76. Ping-Qilin's care made visible and her own visits (docs/agents/plynling/mascot.md): Tend's
// top-ups counted, the card's care line, the unseen-badge notice, the one-time rebuild, and her outings'
// schedule, option and candidates.
public static class MascotCareChecks
{
    private static Action<string> _fail = _ => { };
    private static readonly DateTimeOffset Now = StatsChecks.Now;   // 13:00 Paris, a Friday
    private const ulong G = StatsChecks.G, Owner = StatsChecks.Owner, Other = StatsChecks.Other, Bot = StatsChecks.Bot;

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("mascot care: " + what);
    }

    public static async Task Run(Action<string> fail)
    {
        _fail = fail;
        PlynlingMascot.Bind(Bot);
        try
        {
            Tend();
            await CareStoredAsync();
            CardLine();
            await BadgeNoticeAsync();
            await NoticeSkipsShownAsync();
            await ShownDuringSweepAsync();
            BadgeLines();
            History();
            await RebuildOnceAsync();
            Outing();
            await MascotKnockAsync();
            KnockedToday();
            NobodyChosen();
        }
        catch (Exception ex) { Expect(false, "threw: " + ex); }
        finally { PlynlingMascot.Bind(0); }
    }

    // A Ping-Qilin row whose needs are as given at Now, today's morning played.
    private static Plynling Mascot(double hunger = 0.9, double happiness = 0.9, double hygiene = 0.9)
    {
        var p = PlynlingLife.Create(G, Bot, PlynlingMascot.Name, PlynlingMascot.Species, PlynlingMascot.Gender, Now.AddDays(-30));
        p.Hunger = hunger;
        p.Happiness = happiness;
        p.Hygiene = hygiene;
        p.NeedsAsOf = Now;
        p.LastMorningDay = AppTime.DayKey(Now);
        MascotWardrobe.Wear(p, MascotWardrobe.For(AppTime.DayKey(Now)));
        return p;
    }

    // ---- Task 1: Tend counts its top-ups -------------------------------------------------------------------------

    private static void Tend()
    {
        var p = Mascot(hunger: 0.4);
        Expect(PlynlingLife.Tend(p, Now), "a top-up changes the row");
        Expect(p.Meals == 1 && p.Pets == 0, $"one meal counted: {p.Meals} meals, {p.Pets} pets");
        Expect(p.PendingCounters.Contains((PlynlingCounters.Food(PlynlingLife.TendFood), 1)), "meal.food.mushroom pending");
        Expect(p.PendingCarers.SequenceEqual(new[] { (Bot, 1L, 0L) }), "SYNCS a carer for the meal");
        Expect(p.LastTendMealAt == Now && p.LastTendPetAt is null && p.LastTendBathAt is null, "meal time stamped");

        p = Mascot(happiness: 0.4);
        PlynlingLife.Tend(p, Now);
        Expect(p.Pets == 1 && p.Meals == 0, "one pet counted");
        Expect(p.PendingCounters.Contains((PlynlingCounters.PetOwner, 1)), "pet.owner pending");
        Expect(p.PendingCarers.SequenceEqual(new[] { (Bot, 0L, 1L) }), "SYNCS a carer for the pet");
        Expect(p.LastTendPetAt == Now && p.LastTendMealAt is null, "pet time stamped");

        p = Mascot(hygiene: 0.4);
        PlynlingLife.Tend(p, Now);
        Expect(p.PendingCounters.Contains((PlynlingCounters.BathFree, 1)), "bath.free pending");
        Expect(p.PendingCarers.Count == 0, "a bath makes no carer entry");
        Expect(p.LastTendBathAt == Now && p.Meals == 0 && p.Pets == 0, "bath time stamped");

        p = Mascot();
        PlynlingLife.Tend(p, Now);
        Expect(p.Meals == 0 && p.Pets == 0 && p.PendingCounters.Count == 0 && p.PendingCarers.Count == 0
               && p.LastTendMealAt is null && p.LastTendPetAt is null && p.LastTendBathAt is null, "nothing due: nothing counted");

        p = Mascot(hunger: 0.4, happiness: 0.4, hygiene: 0.4);
        p.FrozenAt = Now.AddDays(-1);
        p.FrozenByStaff = true;
        PlynlingLife.Tend(p, Now);
        Expect(p.Meals == 0 && p.PendingCounters.Count == 0, "frozen: nothing counted");
    }

    private static async Task CareStoredAsync()
    {
        using var db = new Db();
        var id = db.Add(Bot, PlynlingMascot.Name, Now.AddDays(-30), r =>
        {
            r.Hunger = 0.4;
            r.Happiness = r.Hygiene = 0.9;
            r.Species = PlynlingMascot.Species;
            r.Gender = PlynlingMascot.Gender;
        });
        using (var c = db.New())
            await db.Plynlings(c).GetByIdAsync(id, Now);
        Expect(db.Count(id, PlynlingCounters.Food(PlynlingLife.TendFood)) == 1, "meal.food.mushroom stored");
        Expect(db.Carer(id, Bot)?.Meals == 1, "SYNCS stored as a carer");
        using (var c = db.New())
        {
            Expect(c.Plynlings.AsNoTracking().Single(x => x.Id == id).Meals == 1, "Meals stored");
            Expect(!c.EconomyDailyStats.Any(x => x.Metric == EconomyLog.ActMeal), "no act.meal on the dashboard");
        }
    }

    // ---- Task 2: the care line on her card --------------------------------------------------------------------------

    private static void CardLine()
    {
        var meal = Now.AddHours(-3);
        var pet = Now.AddMinutes(-40);
        var p = Mascot();
        p.LastTendMealAt = meal;
        p.LastTendPetAt = pet;
        Expect(PlynlingCardUi.MascotCareLine(p) == $"🤍 Repas de SYNCS <t:{meal.ToUnixTimeSeconds()}:R> · Câlin <t:{pet.ToUnixTimeSeconds()}:R>",
            "both parts: " + PlynlingCardUi.MascotCareLine(p));
        p.LastTendPetAt = null;
        Expect(PlynlingCardUi.MascotCareLine(p) == $"🤍 Repas de SYNCS <t:{meal.ToUnixTimeSeconds()}:R>", "meal only");
        p.LastTendPetAt = pet;
        p.LastTendMealAt = null;
        Expect(PlynlingCardUi.MascotCareLine(p) == $"🤍 Câlin de SYNCS <t:{pet.ToUnixTimeSeconds()}:R>", "pet only");
        p.LastTendPetAt = null;
        Expect(PlynlingCardUi.MascotCareLine(p) is null, "nothing yet");

        p.LastTendMealAt = meal;
        p.DiedAt = Now;
        Expect(PlynlingCardUi.MascotCareLine(p) is null, "a dead one has no care line");
        var member = PlynlingLife.Create(G, Owner, "Alpha", PlynlingSpecies.Cepe, PlynlingGender.Female, Now.AddDays(-3));
        member.LastTendMealAt = meal;
        Expect(PlynlingCardUi.MascotCareLine(member) is null, "a member's Plynling has no care line");

        // On the card, inside the status text: no extra component.
        var alive = Mascot();
        var bare = PlynlingCards.BuildCard(alive, Now, null).Components.Sum(StatsChecks.Count);
        alive.LastTendMealAt = meal;
        var card = PlynlingCards.BuildCard(alive, Now, null);
        Expect(card.Components.Sum(StatsChecks.Count) == bare, "the care line costs no component");
        Expect(StatsChecks.Texts(card.Components).Any(t => t.Contains("Repas de SYNCS")), "the care line is on her card");
    }

    // ---- Task 3: unseen badges, one line in the bots channel -------------------------------------------------------

    private static int AddMascot(Db db, Action<Plynling>? set = null) => db.Add(Bot, PlynlingMascot.Name, Now.AddDays(-30), r =>
    {
        r.Species = PlynlingMascot.Species;
        r.Gender = PlynlingMascot.Gender;
        r.Hunger = r.Happiness = r.Hygiene = 0.9;
        set?.Invoke(r);
    });

    private static Plynling Reload(Db db, int id)
    {
        using var c = db.New();
        return c.Plynlings.AsNoTracking().Single(x => x.Id == id);
    }

    private static async Task<SweepItem?> SweepAsync(Db db, int id, DateTimeOffset at)
    {
        using var c = db.New();
        return await db.Plynlings(c).SweepOneAsync(id, at);
    }

    private static async Task BadgeNoticeAsync()
    {
        using var db = new Db();
        // Her own care crosses a palier in the sweep: announced once.
        var id = AddMascot(db, r => { r.Meals = 9; r.Hunger = 0.4; });
        var item = await SweepAsync(db, id, Now);
        Expect(item?.MascotBadges.Contains("meals_10") == true, "her own care's badge announced: " + string.Join(",", item?.MascotBadges ?? Array.Empty<string>()));
        Expect(!Badge(db, id, "meals_10")!.Unseen, "cleared in the unit, before any post");
        Expect((await SweepAsync(db, id, Now.AddHours(1)))?.MascotBadges.Count == 0, "announced once");

        // Badges from before the update (the column's default) are never announced.
        var old = AddMascotIn(db, guild: 2, r => { r.Meals = 10; });
        using (var c = db.New())
        {
            c.PlynlingBadges.Add(new PlynlingBadge { PlynlingId = old, Key = "meals_10", EarnedAt = Now.AddDays(-3) });
            await c.SaveChangesAsync();
        }
        Expect((await SweepAsync(db, old, Now))?.MascotBadges.Contains("meals_10") == false, "an old badge is not announced");

        // A member's own Plynling crossing a palier in the sweep: never on her list.
        var member = db.Add(Owner, "Alpha", Now.AddDays(-30), r => { r.Meals = 9; r.Hunger = 0.9; r.Happiness = r.Hygiene = 1; r.Plays = 0; });
        using (var c = db.New())
        {
            var row = c.Plynlings.Single(x => x.Id == member);
            row.Meals = 10;
            c.SaveChanges();
        }
        Expect((await SweepAsync(db, member, Now))?.MascotBadges.Count == 0, "a member's badges are not hers");
    }

    // A second mascot row needs its own guild (one living Plynling per owner and guild).
    private static int AddMascotIn(Db db, ulong guild, Action<Plynling>? set = null) => AddMascot(db, r =>
    {
        r.GuildId = guild;
        set?.Invoke(r);
    });

    private static async Task NoticeSkipsShownAsync()
    {
        using var db = new Db();
        using (var c = db.New())
        {
            (await PebbleService.GetOrCreateWalletAsync(c, G, Other)).Balance = 10_000;
            await c.SaveChangesAsync();
        }
        var id = AddMascot(db, r => r.Meals = 49);
        FeedResult fed;
        using (var c = db.New())
            fed = await db.Plynlings(c).FeedAsync(id, Other, PlynlingFood.Mushroom, Now);
        Expect(fed.Outcome == CareOutcome.Done && fed.Badges?.Any(b => b.Key == "meals_50") == true, "the member's reply shows the badge");
        Expect(Badge(db, id, "meals_50") is { Unseen: false }, "a shown badge is not unseen");
        Expect((await SweepAsync(db, id, Now.AddMinutes(30)))?.MascotBadges.Count == 0, "the sweep does not post it again");
    }

    private static void BadgeLines()
    {
        var lines = (string[])Check.Field("MascotBadgeLines");   // BotResponses is internal
        Expect(lines.Length >= 8, "at least 8 badge lines");
        var list = PlynlingAnnouncer.MascotBadgeList(new[] { "meals_10", "pets_10" });
        Expect(list.Contains("Gourmande") && list.Contains("Pot de colle") && list.Contains(" et "), "badge list: " + list);
        Expect(PlynlingAnnouncer.MascotBadgeList(new[] { "meals_10" }) is var one && !one.Contains(" et "), "one badge, no « et »");
        foreach (var line in lines)
        {
            string? text = null;
            try { text = string.Format(line, list); } catch (FormatException) { }
            Expect(text?.Contains(list) == true, "badge line does not format: " + line);
        }
    }

    // ---- Task 4: the one-time rebuild ---------------------------------------------------------------------------

    private static void History()
    {
        var e = MascotCareHistory.Estimate(TimeSpan.FromDays(60), memberMeals: 0, memberPets: 0);
        Expect(e == new MascotCareEstimate(50, 133, 40), $"60 days alone: {e}");
        Expect(MascotCareHistory.Estimate(TimeSpan.FromDays(60), 80, 200) == new MascotCareEstimate(0, 0, 40), "members fed more: never negative");
        Expect(MascotCareHistory.Estimate(TimeSpan.FromDays(60), 20, 33) == new MascotCareEstimate(30, 100, 40), "members' care subtracted");
        Expect(MascotCareHistory.Estimate(TimeSpan.Zero, 0, 0) == new MascotCareEstimate(0, 0, 0), "a newborn: nothing");
        var from = Now.AddDays(-60);
        Expect(MascotCareHistory.NthAt(10, 50, from, Now) == from + (Now - from) * 0.2, "spread evenly");
        Expect(MascotCareHistory.NthAt(50, 50, from, Now) == Now && MascotCareHistory.NthAt(80, 50, from, Now) == Now, "the last at the end, clamped");
        Expect(MascotCareHistory.NthAt(0, 50, from, Now) == from && MascotCareHistory.NthAt(5, 0, from, Now) == Now, "the edges");
    }

    private static async Task RebuildOnceAsync()
    {
        using var db = new Db();
        var adopted = Now.AddDays(-60);
        var id = db.Add(Bot, PlynlingMascot.Name, adopted, r =>
        {
            r.Species = PlynlingMascot.Species;
            r.Gender = PlynlingMascot.Gender;
            r.Hunger = r.Happiness = r.Hygiene = 0.9;
            r.CareRebuilt = false;
        });
        var member = db.Add(Owner, "Alpha", adopted, r => { r.CareRebuilt = false; r.Hunger = r.Happiness = r.Hygiene = 0.9; });

        // Unbound (before Ready): nothing.
        PlynlingMascot.Bind(0);
        using (var c = db.New()) await db.Plynlings(c).RebuildMascotCareAsync(G, Now);
        PlynlingMascot.Bind(Bot);
        Expect(!Reload(db, id).CareRebuilt && Reload(db, id).Meals == 0, "unbound: untouched");

        using (var c = db.New()) await db.Plynlings(c).RebuildMascotCareAsync(G, Now);
        var p = Reload(db, id);
        Expect(p.CareRebuilt && p.Meals == 50 && p.Pets == 133, $"counts rebuilt: {p.Meals} meals, {p.Pets} pets");
        Expect(db.Count(id, PlynlingCounters.Food(PlynlingLife.TendFood)) == 50, "meal.food.mushroom rebuilt");
        Expect(db.Count(id, PlynlingCounters.PetOwner) == 133 && db.Count(id, PlynlingCounters.BathFree) == 40, "pet.owner and bath.free rebuilt");
        Expect(db.Carer(id, Bot) is { Meals: 50, Pets: 133 }, "SYNCS's carer row rebuilt");
        Expect(p.LastTendMealAt == Now && p.LastTendPetAt == Now && p.LastTendBathAt == Now, "the last top-ups dated");
        using (var c = db.New())
            Expect(!c.PlynlingBadges.Any(b => b.PlynlingId == id && b.Unseen), "rebuilt badges are never announced");
        using (var c = db.New())
        {
            var badges = c.PlynlingBadges.AsNoTracking().Where(b => b.PlynlingId == id).ToList().ToDictionary(b => b.Key, b => b.EarnedAt);
            Expect(badges.GetValueOrDefault("meals_10") == MascotCareHistory.NthAt(10, 50, adopted, Now), "meals_10 dated when crossed: " + badges.GetValueOrDefault("meals_10"));
            Expect(badges.GetValueOrDefault("meals_50") == MascotCareHistory.NthAt(50, 50, adopted, Now), "meals_50 dated");
            Expect(badges.GetValueOrDefault("pets_100") == MascotCareHistory.NthAt(100, 133, adopted, Now), "pets_100 dated");
            var moment = c.PlynlingJournalEntries.AsNoTracking().Where(e => e.PlynlingId == id && e.Kind == JournalKind.Badge && e.Detail == "meals_10").ToList();
            Expect(moment.Count == 1 && moment[0].At == badges.GetValueOrDefault("meals_10"), "its journal moment dated the same");
        }

        // Once only.
        using (var c = db.New()) await db.Plynlings(c).RebuildMascotCareAsync(G, Now.AddHours(1));
        Expect(Reload(db, id).Meals == 50, "a second rebuild changes nothing");
        Expect((await SweepAsync(db, id, Now.AddHours(1)))?.MascotBadges.Count == 0, "the next sweep announces none of them");
        Expect(Reload(db, member).Meals == 0 && !Reload(db, member).CareRebuilt, "a member's row is untouched");
    }

    // ---- Task 5: her outings — the schedule, her option, the candidates --------------------------------------------

    private static VisitChoice Choice(string key, AiAxis axis, int weight) =>
        new(key, key, new Dictionary<AiAxis, int> { [axis] = weight }, null!, null!);

    private static void Outing()
    {
        // Ten years of days, DST changes included: 0–2 moments, 10:00–20:00 Paris, an hour apart, stable.
        var day = new DateTime(2026, 1, 1);
        long total = 0, days = 0;
        var counts = new int[3];
        for (; day < new DateTime(2036, 1, 1); day = day.AddDays(1))
        {
            var key = AppTime.DayKey(day);
            var moments = MascotOuting.MomentsFor(key);
            days++;
            total += moments.Count;
            if (moments.Count is < 0 or > MascotOuting.MaxPerDay) { Expect(false, $"{key}: {moments.Count} outings"); continue; }
            counts[moments.Count]++;
            Expect(moments.SequenceEqual(MascotOuting.MomentsFor(key)), $"{key}: not stable");
            foreach (var m in moments)
            {
                var wall = AppTime.ToZoned(m);
                Expect(AppTime.DayKey(m) == key && wall.Hour >= 10 && wall.Hour < 20, $"{key}: an outing at {wall:HH':'mm} Paris");
            }
            for (var i = 1; i < moments.Count; i++)
                Expect(moments[i] - moments[i - 1] >= TimeSpan.FromHours(1), $"{key}: two outings under an hour apart");
        }
        var mean = (double)total / days;
        Expect(mean is >= 0.9 and <= 1.1, $"about one outing a day: {mean:0.00}");
        Expect(counts.All(c => c > days / 5), $"0, 1 and 2 all happen: {string.Join("/", counts)}");

        // Her option: the one whose lean best matches her, ties in file order.
        var herAxes = new Dictionary<AiAxis, int> { [AiAxis.Sociability] = 30, [AiAxis.Boldness] = -10 };
        var options = new[] { Choice("bold", AiAxis.Boldness, 2), Choice("social", AiAxis.Sociability, 2), Choice("greed", AiAxis.Greed, 2) };
        var scene = new VisitScene("test", false, "Test", "Ici", new HashSet<PlynlingBond>(), 0, 24, new HashSet<PlynlingStage>(),
            "Intro", options, options, null!);
        Expect(VisitOdds.MascotOption(scene, herAxes).Key == "social", "her option: the best match");
        Expect(VisitOdds.MascotOption(scene, new Dictionary<AiAxis, int>()).Key == "bold", "a tie: file order");

        // CandidateFilter: who she may visit.
        var noon = new DateTimeOffset(2026, 11, 27, 13, 0, 0, TimeSpan.Zero);
        Plynling Host(Action<Plynling>? set = null)
        {
            var h = PlynlingLife.Create(G, Owner, "Alpha", PlynlingSpecies.Cepe, PlynlingGender.Female, noon.AddDays(-10));
            h.NeedsAsOf = noon;
            set?.Invoke(h);
            return h;
        }
        Expect(MascotOuting.CanHost(Host(), noon), "a healthy one at 14:00 Paris");
        Expect(!MascotOuting.CanHost(Host(h => h.DiedAt = noon.AddDays(-1)), noon), "not the dead");
        Expect(!MascotOuting.CanHost(Host(h => h.FrozenAt = noon.AddDays(-1)), noon), "not the frozen");
        Expect(!MascotOuting.CanHost(Host(h => h.SickSince = noon.AddDays(-1)), noon), "not the sick");
        Expect(!MascotOuting.CanHost(Host(), new DateTimeOffset(2026, 11, 27, 2, 0, 0, TimeSpan.Zero)), "not asleep (03:00 Paris)");
        Expect(!MascotOuting.CanHost(Mascot(), noon), "not herself");
    }

    // ---- Task 6: the knock she posts --------------------------------------------------------------------------------

    private static async Task MascotKnockAsync()
    {
        using var db = new Db();
        var her = AddMascot(db);
        var host = db.Add(Owner, "Alpha", Now.AddDays(-30), r => { r.Hunger = r.Happiness = r.Hygiene = 0.9; });
        var cooldowns = new PlynlingCooldowns();
        var picker = new ResponsePicker();
        using var c = db.New();
        var plynlings = db.Plynlings(c);
        var visits = new PlynlingVisitRunner(plynlings, cooldowns, picker);
        var (visit, refusal) = await visits.PrepareAsync(G, Bot, Owner, Now);
        Expect(refusal is null && visit?.Visitor.Id == her && visit.Host.Id == host, "she can open a visit: " + refusal);
        if (visit is null) return;

        var option = VisitOdds.MascotOption(visit.Scene, await plynlings.AxesAsync(visit.Visitor));
        Expect(visit.Scene.Options.Contains(option), "her option is one of the scene's");
        var knock = PlynlingVisitCards.BuildKnock(visit.Scene, option, visit.Visitor, visit.Host, Owner, Now + PlynlingLife.VisitInviteLife, Now);
        Expect(knock.Components.Sum(StatsChecks.Count) <= 40, "the knock fits in 40 components");
        Expect(StatsChecks.Texts(knock.Components).Any(t => t.Contains($"<@{Owner}>")), "the knock names the host's owner (the ping)");

        cooldowns.TryClaimVisit(Bot, Owner, AppTime.DayKey(Now));
        Expect((await visits.PrepareAsync(G, Bot, Owner, Now)).Refusal == PlynlingText.VisitedToday(Owner),
            "already visited today: refused");

        // A member's own visit opens on the visitor's options, and pings whoever is invited: nobody at her home.
        db.Add(Other, "Beta", Now.AddDays(-30), r => { r.Hunger = r.Happiness = r.Hygiene = 0.9; });
        var members = new PlynlingVisitRunner(plynlings, new PlynlingCooldowns(), picker);
        Expect(await members.OpenAsync(G, Owner, Bot, Now) is { Card: not null, Refusal: null, Pings: false }, "a member may visit her, nobody pinged");
        Expect(await members.OpenAsync(G, Owner, Other, Now) is { Card: not null, Refusal: null, Pings: true }, "a member may visit a member, who is pinged");
        Expect(await members.OpenAsync(G, Owner, Owner, Now) is { Card: null, Refusal: PlynlingText.VisitSelf }, "nobody visits themselves");
        Expect((await members.OpenAsync(G, Owner, 77, Now)).Refusal == PlynlingText.NoneFor(77), "nobody to visit there");
        Expect((await members.OpenAsync(G, 78, Owner, Now)).Refusal == PlynlingText.NoPlynling, "no visit without a Plynling of one's own");

        // Looking at one: the reader is told about themselves, a grave is still shown.
        var care = new PlynlingCareService(plynlings, new PlynlingCooldowns(), picker);
        Expect((await care.LookAsync(G, 78, 78, Now)).Refusal == PlynlingText.NoPlynling, "looking at one's own, without one");
        Expect((await care.LookAsync(G, 78, Owner, Now)).Refusal == PlynlingText.NoneFor(78), "looking at someone's who has none");
        var look = await care.LookAsync(G, Bot, Owner, Now);
        Expect(look.Refusal is null && StatsChecks.Texts(look.Card!.Components).Any(t => ((string[])Check.Field("MascotViewLines")).Any(l => t.Contains(string.Format(l, PlynlingCardUi.SafeName(visit.Visitor.Name))))),
            "hers opens on a line of hers");
        db.Add(79, "Gamma", Now.AddDays(-30), r => r.DiedAt = Now.AddDays(-1));
        Expect((await care.LookAsync(G, 79, Owner, Now)).Card is not null, "a grave is shown when there is nothing else");
    }

    // ---- Final review: a badge shown after the sweep's pass began is still never posted --------------------------

    private static async Task ShownDuringSweepAsync()
    {
        using var db = new Db();
        using (var c = db.New())
        {
            (await PebbleService.GetOrCreateWalletAsync(c, G, Other)).Balance = 10_000;
            await c.SaveChangesAsync();
        }
        var id = AddMascot(db, r => r.Meals = 49);
        // The pass started at Now; the member's meal lands 10 minutes later, before her row's turn.
        using (var c = db.New())
            await db.Plynlings(c).FeedAsync(id, Other, PlynlingFood.Mushroom, Now.AddMinutes(10));
        Expect((await SweepAsync(db, id, Now))?.MascotBadges.Count == 0, "the pass that began before the meal posts nothing");
        Expect((await SweepAsync(db, id, Now.AddHours(1)))?.MascotBadges.Count == 0, "nor does the next one: the meal's badge was shown");

        // An unseen badge (an event's) earned before a member's shown one is still announced, once.
        using (var c = db.New())
        {
            c.PlynlingBadges.Add(new PlynlingBadge { PlynlingId = id, Key = "first_friend", EarnedAt = Now.AddHours(2), Unseen = true });
            (await c.Plynlings.SingleAsync(x => x.Id == id)).Pets = 9;
            await c.SaveChangesAsync();
        }
        using (var c = db.New())
            await db.Plynlings(c).PetAsync(id, Other, Now.AddHours(2).AddMinutes(5));
        var item = await SweepAsync(db, id, Now.AddHours(3));
        Expect(item?.MascotBadges.SequenceEqual(new[] { "first_friend" }) == true,
            "the event's badge survives a shown one: " + string.Join(",", item?.MascotBadges ?? Array.Empty<string>()));
    }

    private static PlynlingBadge? Badge(Db db, int id, string key)
    {
        using var c = db.New();
        return c.PlynlingBadges.AsNoTracking().SingleOrDefault(b => b.PlynlingId == id && b.Key == key);
    }

    // ---- Final review: one knock per host and day, answered or not ----------------------------------------------

    private static void KnockedToday()
    {
        var cooldowns = new PlynlingCooldowns();
        var day = AppTime.DayKey(Now);
        Expect(cooldowns.TryClaimOuting(G, Owner, day), "the first knock of the day");
        Expect(!cooldowns.TryClaimOuting(G, Owner, day), "no second knock on the same host that day");
        Expect(cooldowns.OutingClaimed(G, Owner, day) && !cooldowns.OutingClaimed(G, Other, day), "OutingClaimed reads the claim");
        Expect(cooldowns.TryClaimOuting(G + 1, Owner, day), "another server is another host");
        Expect(cooldowns.TryClaimOuting(G, Owner, AppTime.NextDay(day)), "the next day, again");
    }

    // Picked on a phone, she becomes « @SYNCS#1234 », which Discord's app then refuses: /pl visit goes to her
    // when nobody is chosen, so the option can never be required.
    private static void NobodyChosen()
    {
        foreach (var group in new[] { typeof(PlynlingLongModule), typeof(PlynlingShortModule) })
        {
            var user = group.GetMethod(nameof(PlynlingModule.VisitAsync))!.GetParameters().Single();
            Expect(user is { HasDefaultValue: true, DefaultValue: null }, $"{group.Name}: a visit without choosing anyone");
        }
    }
}
