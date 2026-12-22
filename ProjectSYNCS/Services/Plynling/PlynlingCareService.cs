using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

// Either the card to show (the action happened), or a refusal to send privately.
public sealed record CareReply(MessageComponent? Card, string? Refusal);

// What people do with a Plynling's card: look at it, pet, wash, heal and feed. Shared by the commands, the
// typed shortcuts and the card's buttons, so none can behave differently. Transient: it wraps PlynlingService.
public class PlynlingCareService
{
    private readonly PlynlingService _plynlings;
    private readonly PlynlingCooldowns _cooldowns;
    private readonly ResponsePicker _picker;

    public PlynlingCareService(PlynlingService plynlings, PlynlingCooldowns cooldowns, ResponsePicker picker)
    {
        _plynlings = plynlings;
        _cooldowns = cooldowns;
        _picker = picker;
    }

    /// <summary>
    /// Someone's Plynling — the living one, else its latest grave — with the line a look opens on, for
    /// /plynling view and <c>;pl</c>. Its owner's first look of the day at a happy one may turn up a gift.
    /// </summary>
    public async Task<CareReply> LookAsync(ulong guildId, ulong ownerId, ulong viewerId, DateTimeOffset now)
    {
        if (await _plynlings.GetShownAsync(guildId, ownerId, now) is not { } plynling)
            return new CareReply(null, PlynlingText.NoneFor(ownerId, viewerId));

        var gift = await _plynlings.TryGiftAsync(plynling, viewerId, now, Random.Shared);
        // Otherwise, now and then, what its typed passion has it thinking about (a gift says enough).
        // Her own is introduced by her, every time — nobody else's card speaks for its owner.
        var line = gift.Any ? GiftLine(plynling, gift)
            : PlynlingMascot.Is(plynling) && plynling.DiedAt is null
                ? _picker.Format(BotResponses.MascotViewLines, PlynlingCardUi.SafeName(plynling.Name))
            : PlynlingPassions.Thought(plynling, now, Random.Shared) is (var pool, var typed)
                ? _picker.Format(pool, PlynlingCardUi.SafeName(plynling.Name), typed)
                : null;
        return new CareReply(await PlynlingCards.BuildCardAsync(_plynlings, plynling, now, line), null);
    }

    // Anyone may pet anyone's Plynling; the 4 h cooldown is per petter per Plynling. The
    // claim is released if the pet does not happen, so a refusal never costs a cooldown.
    public async Task<CareReply> PetAsync(int plynlingId, ulong actorId, DateTimeOffset now)
    {
        var key = (actorId, plynlingId);
        if (!_cooldowns.Pet.TryClaim(key, out var readyAt)) return new CareReply(null, PlynlingText.PetCooldown(readyAt));

        var (outcome, plynling, badges) = await _plynlings.PetAsync(plynlingId, actorId, now);
        if (outcome != CareOutcome.Done || plynling is null)
        {
            _cooldowns.Pet.Release(key);
            return new CareReply(null, Refusal(outcome, plynling?.Gender ?? PlynlingGender.Male));
        }

        var (petPool, typed) = PlynlingMascot.Is(plynling)
            ? (BotResponses.MascotPetLines, "")                   // her own: she has something to say about it
            : PlynlingPassions.PickLines(BotResponses.PlynlingPetLines, BotResponses.PlynlingPetTypedLines, plynling, Random.Shared);
        var line = _picker.Format(petPool, PlynlingCardUi.SafeName(plynling.Name), typed);
        var text = $"{line} — {PlynlingText.PettedBy(plynling.Gender, actorId)}";
        if (badges.Count > 0) text += "\n" + PlynlingBadges.NewBadgeLines(badges, plynling.Gender);
        text += await GiftLineAsync(plynling, actorId, now);
        return new CareReply(await PlynlingCards.BuildCardAsync(_plynlings, plynling, now, text), null);
    }

    // Owner only, free every PlynlingLife.BathCooldown; the claim is released on a refusal, like
    // petting. While the free bath waits, a soap from the pantry pays for one — but only through
    // the card's soap button (`soapOffered`, `plyn:soap`), which says it will use one.
    public async Task<CareReply> BathAsync(int plynlingId, ulong actorId, DateTimeOffset now, bool soapOffered)
    {
        var free = _cooldowns.Bath.TryClaim(plynlingId, out var readyAt);

        var (outcome, plynling, soap, usedSoap) = await _plynlings.BathAsync(plynlingId, actorId, now, free, soapOffered);
        if (outcome != CareOutcome.Done || plynling is null)
        {
            if (free) _cooldowns.Bath.Release(plynlingId);
            var g = plynling?.Gender ?? PlynlingGender.Male;
            // A plain « Laver » drawn before the cooldown, by someone holding soap: redraw the card,
            // whose button now offers the soap, and say so on it.
            if (outcome == CareOutcome.TooSoon && soap > 0 && plynling is not null)
                return new CareReply(await PlynlingCards.BuildCardAsync(_plynlings, plynling, now, PlynlingText.SoapOffer(readyAt, soap)), null);
            return new CareReply(null,
                outcome == CareOutcome.TooSoon ? PlynlingText.BathCooldown(readyAt) + "\n" + PlynlingText.SoapHint
                : outcome == CareOutcome.Wasted ? PlynlingText.AlreadyClean(g)
                : outcome == CareOutcome.NotOwner && plynling is not null && PlynlingMascot.Is(plynling) ? PlynlingText.MascotBath
                : Refusal(outcome, g));
        }

        var line = _picker.Format(BotResponses.PlynlingBathLines.For(plynling.Gender),
            PlynlingCardUi.SafeName(plynling.Name));
        if (usedSoap) line += "\n" + PlynlingText.SoapUsed(soap, readyAt);
        else if (soapOffered) line += "\n" + PlynlingText.SoapKept;
        return new CareReply(await PlynlingCards.BuildCardAsync(_plynlings, plynling, now, line), null);
    }

    // « Soigner »: owner only, once between two mornings, from the pantry or at MedicinePrice.
    public async Task<CareReply> MedicateAsync(int plynlingId, ulong actorId, DateTimeOffset now)
    {
        var (outcome, plynling, fromPantry, price, balance) = await _plynlings.MedicateAsync(plynlingId, actorId, now);
        if (outcome != CareOutcome.Done || plynling is null)
        {
            var g = plynling?.Gender ?? PlynlingGender.Male;
            return new CareReply(null, outcome switch
            {
                CareOutcome.TooPoor => PlynlingText.TooPoor(price, balance),
                CareOutcome.NotSick => PlynlingText.NotSick(g),
                CareOutcome.AlreadyTreated => PlynlingText.AlreadyTreated(g),
                _ => Refusal(outcome, g),
            });
        }

        var line = _picker.Format(BotResponses.PlynlingMedicineLines.For(plynling.Gender),
            PlynlingCardUi.SafeName(plynling.Name));
        line += fromPantry
            ? "\n-# 💊 un médicament de ton garde-manger"
            : $"\n-# −{PebbleEconomy.Cailloux(price)} · il te reste {PebbleEconomy.Cailloux(balance)}";
        return new CareReply(await PlynlingCards.BuildCardAsync(_plynlings, plynling, now, line), null);
    }

    public async Task<CareReply> FeedAsync(int plynlingId, ulong actorId, PlynlingFood food, DateTimeOffset now)
    {
        var result = await _plynlings.FeedAsync(plynlingId, actorId, food, now);
        if (result.Outcome != CareOutcome.Done || result.Plynling is null)
        {
            return new CareReply(null, result.Outcome == CareOutcome.TooPoor
                ? PlynlingText.TooPoor(result.Price, result.Balance)
                : result.Outcome == CareOutcome.OffMenu ? PlynlingText.OffMenu
                : result.Outcome == CareOutcome.NoStock
                    ? PlynlingText.NoStock(PlynlingCatalog.Info(food).Name, result.Plynling?.OwnerId == actorId ? 1 : 2)
                : Refusal(result.Outcome, result.Plynling?.Gender ?? PlynlingGender.Male));
        }

        var info = PlynlingCatalog.Info(food);
        var g = result.Plynling.Gender;
        var (feedPool, typed) = PlynlingMascot.Is(result.Plynling)
            ? (BotResponses.MascotFeedLines, "")
            : PlynlingPassions.PickLines(BotResponses.PlynlingFeedLines, BotResponses.PlynlingFeedTypedLines, result.Plynling, Random.Shared);
        var line = _picker.Format(feedPool,
            PlynlingCardUi.SafeName(result.Plynling.Name), info.WithArticle, typed);
        // Someone else's: say who paid, and that it cost them double.
        var paid = result.Plynling.OwnerId == actorId
            ? $"−{PebbleEconomy.Cailloux(result.Price)}"
            : $"offert par <@{actorId}> · −{PebbleEconomy.Cailloux(result.Price)} (le double : ce n'est pas {g.Agree("le sien", "la sienne")})";
        var text = line;
        if (PlynlingText.MealMood(g, result.MealFactor) is { } mood) text += $"\n*{mood}*";
        if (PlynlingLife.IsSick(result.Plynling)) text += $"\n*{PlynlingText.SickMeal(g)}*";
        text += result.PantryUsed > 0
            ? $"\n-# {PlynlingText.FromPantry(info.Name, result.PantryUsed, result.PantryLeft, result.Plynling.OwnerId != actorId ? actorId : null)}"
            : $"\n-# {paid} · il te reste {PebbleEconomy.Cailloux(result.Balance)}";
        if (result.Badges is { Count: > 0 } badges) text += "\n" + PlynlingBadges.NewBadgeLines(badges, g);
        text += await GiftLineAsync(result.Plynling, actorId, now);
        return new CareReply(await PlynlingCards.BuildCardAsync(_plynlings, result.Plynling, now, text, PlynlingArt.Food(food)), null);
    }

    // The owner caring for their own may find today's happy gift, as one more line under hers.
    private async Task<string> GiftLineAsync(Plynling plynling, ulong actorId, DateTimeOffset now)
    {
        var gift = await _plynlings.TryGiftAsync(plynling, actorId, now, Random.Shared);
        return gift.Any ? "\n" + GiftLine(plynling, gift) : "";
    }

    // The gift's line: cailloux, or the item and any collection it completed.
    private static string GiftLine(Plynling plynling, GiftResult gift)
    {
        var name = PlynlingCardUi.SafeName(plynling.Name);
        return gift.Find is { } find
            ? PlynlingText.FindLines(PlynlingText.GiftItem(name, find.Item), find, plynling.OwnerId)
            : PlynlingText.GiftFound(name, gift.Cailloux);
    }

    // Every refusal but NoPlynling comes back with the Plynling loaded; NoPlynling's line
    // names no Plynling, so the fallback gender never shows.
    public static string Refusal(CareOutcome outcome, PlynlingGender gender) => outcome switch
    {
        CareOutcome.NoPlynling => PlynlingText.NoPlynling,
        CareOutcome.Dead => PlynlingText.Dead(gender),
        CareOutcome.Frozen => PlynlingText.Frozen(gender),
        CareOutcome.Wasted => PlynlingText.Wasted(gender),
        CareOutcome.Asleep => PlynlingText.Asleep(gender),
        CareOutcome.Sulking => PlynlingText.Sulking(gender),
        CareOutcome.NotOwner => PlynlingText.NotYourPlynling(gender),
        _ => PlynlingText.Unknown,
    };
}
