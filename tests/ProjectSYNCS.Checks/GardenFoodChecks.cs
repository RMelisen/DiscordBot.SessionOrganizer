using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

// 77 (cont.). The garden's produce as Plynling food: catalogue shape (no food.* twin, not sold, stored names
// and old keys unchanged), the « Nourrir » labels, and feeding against an in-memory SQLite — served from the
// pantry only, never paid for, two units for someone else's, NoStock (never TooPoor) when short.
public static class GardenFoodChecks
{
    private static Action<string> _fail = _ => { };
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
    private const ulong G = 1, Owner = 2, Other = 3;

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("garden food: " + what);
    }

    public static void Run(Action<string> fail)
    {
        _fail = fail;
        try { Catalog(); }
        catch (Exception ex) { Expect(false, "catalog threw: " + ex); }
        try { FeedAsync().GetAwaiter().GetResult(); }
        catch (Exception ex) { Expect(false, "feeding threw: " + ex); }
    }

    private static void Catalog()
    {
        var pantryOnly = PlynlingCatalog.Foods.Where(f => f.PantryOnly).ToList();
        Expect(pantryOnly.Count == 4, "four garden foods");
        foreach (var f in pantryOnly)
        {
            Expect(ItemCatalog.ByKey(ItemCatalog.FoodKey(f.Food)) is { Kind: ItemKind.Produce }, $"{f.Food} is a produce item");
            Expect(ItemCatalog.ByKey($"food.{f.Food.ToString().ToLowerInvariant()}") is null, $"{f.Food} has no food.* twin");
            Expect(ItemCatalog.Shop.All(s => s.Item.Key != ItemCatalog.FoodKey(f.Food)), $"{f.Food} is not sold");
            Expect(f.Price == 0 && PlynlingLife.FeedPrice(f, isOwner: false) == 0, $"{f.Food} costs nothing in cailloux");
            Expect(f.Hunger > 0 || f.Happiness > 0, $"{f.Food} does something");
            Expect(PlynlingScore.Meal(f.Food) is >= 1 and <= 2, $"{f.Food} scores 1 or 2");
        }
        Expect(PlynlingCatalog.Foods.Count <= 25, "« Nourrir » fits one select");
        Expect(PlynlingCatalog.Foods.Take(4).Select(f => ItemCatalog.FoodKey(f.Food)).SequenceEqual(
                   new[] { "food.mushroom", "food.shiitake", "food.morel", "food.truffle" }), "the four keys unchanged");
        Expect(PlynlingCatalog.Foods.Take(4).All(f => !f.PantryOnly), "the mushrooms stay bought");
        Expect(PlynlingScore.Meal(PlynlingFood.Truffle) == 5 && PlynlingScore.Meal(PlynlingFood.Mushroom) == 1
               && PlynlingScore.Meal(PlynlingFood.Shiitake) == 2 && PlynlingScore.Meal(PlynlingFood.Morel) == 3, "old scores unchanged");
        // Stored names: appended after Truffle, never renamed.
        Expect(Enum.GetNames<PlynlingFood>().SequenceEqual(
                   new[] { "Mushroom", "Shiitake", "Morel", "Truffle", "Carrot", "Apple", "Honey", "Eggs" }), "PlynlingFood is append-only");
        Expect(pantryOnly.Select(f => f.ItemKey).SequenceEqual(new[] { "prod.carotte", "prod.pomme", "prod.miel", "prod.oeufs" }), "the four produce keys");
        Expect(PlynlingCounters.Food(PlynlingFood.Honey) == "meal.food.honey", "its counter key");
        Expect(PlynlingCounters.All.Contains("meal.food.eggs"), "its counter is registered");

        var honey = PlynlingCatalog.Info(PlynlingFood.Honey);
        Expect(PlynlingCardUi.FoodOptionLabel(honey, 3) == "Miel — 3 en stock", "the label shows the stock");
        Expect(PlynlingCardUi.FoodOptionLabel(honey, 0) == "Miel — garde-manger seulement", "no stock: pantry only");
        Expect(PlynlingCardUi.FoodOptionLabel(PlynlingCatalog.Info(PlynlingFood.Mushroom), 0).Contains("15"), "a mushroom still shows its price");
        foreach (var f in PlynlingCatalog.Foods)
            Expect(PlynlingCardUi.FoodOptionLabel(f, 0).Length <= 100 && PlynlingCardUi.FoodOptionDescription(f).Length <= 100, $"{f.Food}: option within Discord's caps");
        Expect(PlynlingText.NoStock("Œufs", 2).Length < 2000, "the refusal is short");
    }

    private static async Task FeedAsync()
    {
        using var conn = new Microsoft.Data.Sqlite.SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        using (var c = new AppDbContext(opts)) c.Database.EnsureCreated();
        var services = new ServiceCollection().AddDbContext<AppDbContext>(o => o.UseSqlite(conn)).BuildServiceProvider();
        PlynlingService Service(AppDbContext c) => new(c, NullLogger<PlynlingService>.Instance, new PlynlingCooldowns(),
            new BadgeAwarder(services, new Discord.WebSocket.DiscordSocketClient(), NullLogger<BadgeAwarder>.Instance));

        int Add()
        {
            using var c = new AppDbContext(opts);
            var row = PlynlingLife.Create(G, Owner, "Alpha", PlynlingSpecies.Cepe, PlynlingGender.Female, Now.AddDays(-1));
            row.Hunger = 0.3;
            row.Happiness = 0.3;
            row.Hygiene = 1;
            row.NeedsAsOf = Now;
            row.LastMorningDay = AppTime.DayKey(Now);
            c.Plynlings.Add(row);
            c.SaveChanges();
            return row.Id;
        }
        void Hungry(int id) { using var c = new AppDbContext(opts); var p = c.Plynlings.Single(x => x.Id == id); p.Hunger = 0.3; p.Happiness = 0.3; p.NeedsAsOf = Now; c.SaveChanges(); }
        Plynling Read(int id) { using var c = new AppDbContext(opts); return c.Plynlings.AsNoTracking().Single(x => x.Id == id); }
        long Balance(ulong user) { using var c = new AppDbContext(opts); return c.PebbleWallets.Where(w => w.UserId == user).Select(w => w.Balance).Single(); }
        int Held(ulong user, string key) { using var c = new AppDbContext(opts); return InventoryService.CountAsync(c, G, user, key).GetAwaiter().GetResult(); }
        async Task Give(ulong user, string key, int n) { using var c = new AppDbContext(opts); await InventoryService.AddAsync(c, G, user, key, n, Now); await c.SaveChangesAsync(); }

        using (var c = new AppDbContext(opts))
        {
            (await PebbleService.GetOrCreateWalletAsync(c, G, Owner)).Balance = 1000;
            (await PebbleService.GetOrCreateWalletAsync(c, G, Other)).Balance = 1000;
            await c.SaveChangesAsync();
        }
        var a = Add();

        // No honey: NoStock, never TooPoor, and the wallet is untouched.
        FeedResult r;
        using (var c = new AppDbContext(opts)) r = await Service(c).FeedAsync(a, Owner, PlynlingFood.Honey, Now);
        Expect(r.Outcome == CareOutcome.NoStock, $"no honey: NoStock, got {r.Outcome}");
        Expect(Balance(Owner) == 1000 && Read(a).Meals == 0, "a refused meal charges and feeds nothing");

        // One honey: the owner's meal, from the pantry, nothing charged.
        await Give(Owner, "prod.miel", 1);
        using (var c = new AppDbContext(opts)) r = await Service(c).FeedAsync(a, Owner, PlynlingFood.Honey, Now);
        Expect(r.Outcome == CareOutcome.Done && r.PantryUsed == 1 && r.PantryLeft == 0 && r.Price == 0, $"honey served: {r.Outcome}, used {r.PantryUsed}");
        Expect(Balance(Owner) == 1000 && Held(Owner, "prod.miel") == 0, $"the honey is taken, the cailloux are not ({Balance(Owner)}, held {Held(Owner, "prod.miel")})");
        Expect(Read(a).Meals == 1 && Read(a).Happiness > 0.3, "it ate");
        Expect(Read(a).Score >= PlynlingScore.Meal(PlynlingFood.Honey), "the meal scored");

        // Someone else's: needs 2 of their own; one is NoStock, two is Done.
        Hungry(a);
        await Give(Other, "prod.oeufs", 1);
        using (var c = new AppDbContext(opts)) r = await Service(c).FeedAsync(a, Other, PlynlingFood.Eggs, Now);
        Expect(r.Outcome == CareOutcome.NoStock && Balance(Other) == 1000 && Held(Other, "prod.oeufs") == 1, "a friend with 1 egg: NoStock, nothing taken");
        await Give(Other, "prod.oeufs", 1);
        using (var c = new AppDbContext(opts)) r = await Service(c).FeedAsync(a, Other, PlynlingFood.Eggs, Now);
        Expect(r.Outcome == CareOutcome.Done && r.PantryUsed == 2 && Held(Other, "prod.oeufs") == 0 && Balance(Other) == 1000, "a friend with 2 eggs: done, 2 taken, no cailloux");

        // A mushroom is still paid for when the pantry is empty.
        Hungry(a);
        using (var c = new AppDbContext(opts)) r = await Service(c).FeedAsync(a, Owner, PlynlingFood.Mushroom, Now);
        Expect(r.Outcome == CareOutcome.Done && r.PantryUsed == 0 && r.Price == 15 && Balance(Owner) < 1000, $"a mushroom is still bought with cailloux ({r.Outcome}, {Balance(Owner)})");

        // The counter names the food.
        using (var c = new AppDbContext(opts))
            Expect(await c.PlynlingCounters.AnyAsync(x => x.PlynlingId == a && x.Key == "meal.food.honey" && x.Value == 1), "meal.food.honey counted");
    }
}
