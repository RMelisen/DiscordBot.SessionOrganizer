using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using static Check;

// 88. What a member earns on their own (EarningService): a shift, the day's reward, a forage. The commands, the
// typed shortcuts, the reminder DMs and chat all go through it.
public static class EarningChecks
{
    private const ulong Here = 1000, Me = 42;

    public static async Task Run()
    {
        await ShiftAsync();
        await RewardAsync();
        await ForageAsync();
    }

    private static async Task<(string Text, bool Refused)> EarnAsync(TestDb db, Func<EarningService, Task<(string Text, bool Refused)>> earn)
    {
        await using var c = db.New();
        return await earn(new EarningService(new PebbleService(c), db.Plynlings(c), new ChouchouBook(db.Services), new ResponsePicker()));
    }

    private static async Task ShiftAsync()
    {
        using var db = new TestDb();
        var paid = await EarnAsync(db, e => e.WorkAsync(Here, Me));
        var balance = db.Balance(Here, Me);
        if (paid.Refused || balance <= 0 || !paid.Text.Contains($"+{PebbleEconomy.Cailloux(balance)}") || !paid.Text.Contains($"Solde : {PebbleEconomy.Cailloux(balance)}"))
            Fail($"earnings: a first shift, {balance} in the wallet: {paid}");
        var again = await EarnAsync(db, e => e.WorkAsync(Here, Me));
        if (!again.Refused || db.Balance(Here, Me) != balance) Fail($"earnings: a second shift right away: {again}");
    }

    private static async Task RewardAsync()
    {
        using var db = new TestDb();
        var claimed = await EarnAsync(db, e => e.DailyAsync(Here, Me));
        if (claimed.Refused || !claimed.Text.Contains("\nSérie : 1 jour\n") || db.Balance(Here, Me) <= 0) Fail($"earnings: a first reward: {claimed}");
        var again = await EarnAsync(db, e => e.DailyAsync(Here, Me));
        if (!again.Refused || !again.Text.StartsWith("Déjà réclamé aujourd'hui")) Fail($"earnings: a second reward the same day: {again}");

        // Whoever bribed her is greeted as her chouchou, wherever they claim from.
        const ulong rich = 43;
        db.Wallet(Here, rich, 1_000_000);
        await using (var c = db.New()) await new BribeService(c, new ChouchouBook(db.Services)).BuyFavouriteAsync(Here, rich, DateTimeOffset.UtcNow);
        var greeted = await EarnAsync(db, e => e.DailyAsync(Here, rich));
        if (!((string[])Field("ChouchouDailyLines")).Contains(greeted.Text.Split('\n')[0])) Fail($"earnings: a chouchou's reward opens on « {greeted.Text.Split('\n')[0]} »");
    }

    // Found or not depends on the hour (a Plynling sleeps at night): what never does is a member without one.
    private static async Task ForageAsync()
    {
        using var db = new TestDb();
        var none = await EarnAsync(db, e => e.ForageAsync(Here, Me));
        if (!none.Refused || none.Text.Length == 0) Fail($"earnings: a forage without a Plynling: {none}");
    }
}
