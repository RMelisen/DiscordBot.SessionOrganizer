using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>
/// What a member earns on their own: a shift (/work), the day's reward (/daily), a forage (/plynling forage).
/// Done and put into words here, so a slash command, a typed shortcut, a reminder DM's button and an ask in chat
/// run the same thing and say the same. A refusal is for them alone. Transient, like the services it drives.
/// </summary>
public class EarningService
{
    private readonly PebbleService _pebbles;
    private readonly PlynlingService _plynlings;
    private readonly ChouchouBook _chouchous;
    private readonly ResponsePicker _picker;

    public EarningService(PebbleService pebbles, PlynlingService plynlings, ChouchouBook chouchous, ResponsePicker picker)
    {
        _pebbles = pebbles;
        _plynlings = plynlings;
        _chouchous = chouchous;
        _picker = picker;
    }

    public async Task<(string Text, bool Refused)> WorkAsync(ulong guildId, ulong userId) =>
        WorkReply(await _pebbles.WorkAsync(guildId, userId, PebbleEconomy.RollWorkPay(), DateTimeOffset.UtcNow), _picker);

    public async Task<(string Text, bool Refused)> DailyAsync(ulong guildId, ulong userId)
    {
        var now = DateTimeOffset.UtcNow;
        var result = await _pebbles.ClaimDailyAsync(guildId, userId, now, Random.Shared);
        return DailyReply(result, userId, await _chouchous.IsFavouriteAsync(guildId, userId, now), _picker);
    }

    /// <param name="place">Where to look (null: at random).</param>
    public async Task<(string Text, bool Refused)> ForageAsync(ulong guildId, ulong userId, ForagePlace? place = null) =>
        ForageReply(await _plynlings.ForageAsync(guildId, userId, DateTimeOffset.UtcNow, Random.Shared, place), userId, _picker);

    // A graced shift opens on her pout.
    public static (string Text, bool Refused) WorkReply(WorkResult result, ResponsePicker picker)
    {
        if (!result.Paid) return (PlynlingText.WorkCooldown(result.NextWorkAt), true);

        var line = picker.Format(BotResponses.WorkLines, $"+{PebbleEconomy.Cailloux(result.Amount)}");
        if (result.Graced) line = $"{picker.Pick(BotResponses.WorkGraceLines)}\n{line}";
        var hint = result.WorkReminder ? "" : " · 🔔 rappel en MP : `/balance`";
        return ($"{line}\n-# Solde : {PebbleEconomy.Cailloux(result.Balance)} · prochain service <t:{result.NextWorkAt.ToUnixTimeSeconds()}:R>{hint}",
            false);
    }

    // « trouvé : » rather than an agreed participle, because items carry no grammatical gender. A claim
    // opens on one of her lines (Papa, Tata and a /bribe chouchou have their own, BotResponses.DailyPool);
    // a refusal stays bare.
    public static (string Text, bool Refused) DailyReply(DailyResult result, ulong userId, bool chouchou, ResponsePicker picker)
    {
        if (!result.Claimed)
            return ($"Déjà réclamé aujourd'hui. Prochain `/daily` <t:{result.NextClaimAt.ToUnixTimeSeconds()}:R> · série : {FrenchText.Days(result.Streak)}", true);

        var text = $"{picker.Pick(BotResponses.DailyPool(userId, chouchou))}\nSérie : {FrenchText.Days(result.Streak)}\n+{PebbleEconomy.Cailloux(result.Amount)}";
        if (result.Doubled) text += "\n🫙 Journée double, grâce au bocal !";
        if (result.Find is { } find)
            text = PlynlingText.FindLines($"{text}  ·  trouvé : {PlynlingText.ItemLabel(find.Item)}", find, userId);
        // Like /work's footer: the hint goes once the morning DM is on.
        if (!result.DailyReminder) text += "\n-# 🔔 rappel en MP chaque matin : `/balance`";
        return (text, false);
    }

    public static (string Text, bool Refused) ForageReply(ForageResult result, ulong userId, ResponsePicker picker)
    {
        var gender = result.Plynling?.Gender ?? PlynlingGender.Male;
        if (result.Outcome == CareOutcome.TooSoon)
            return (PlynlingText.ForageTooSoon(gender, result.ReadyAt!.Value), true);
        if (result.Outcome != CareOutcome.Done || result.Find is null || result.Plynling is null || result.Place is null)
            return (PlynlingCareService.Refusal(result.Outcome, gender), true);
        // A plain message, not a card: the find is the news, and the Plynling's state has not changed.
        var item = result.Find.Item;
        var line = picker.Format(BotResponses.PlynlingForaged[result.Place.Key].For(gender),
            PlynlingCardUi.SafeName(result.Plynling.Name), PlynlingText.ItemLabel(item));
        if (item.Kind == ItemKind.Food) line += "\n-# Rangé dans ton garde-manger.";
        return (PlynlingText.FindLines(line, result.Find, userId) + PlynlingText.NowReady(gender, result.NowReady), false);
    }
}
