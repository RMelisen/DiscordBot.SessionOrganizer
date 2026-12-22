using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// The buttons under her answers to chat requests (ChatterService.Requests, .Actions) that aren't a
// wizard's. Two sorts: the ones that carry out an offer (ChatOffers, RunAsync below), and the ones that
// carry their asker's id. Only the asker may press either, and every right and limit is checked again at the
// click, since an hour may have passed. « Lancer la partie » lives in ArcadeModule; « Préparer la session »
// and « Préparer le vote » in ScheduleModule and VoteModule, whose drafts are theirs.
[CommandContextType(InteractionContextType.Guild)]
public class ChatRequestComponentHandler : SyncsModuleBase
{
    private readonly ChatOffers _offers;
    private readonly PostedCards _cards;
    private readonly TonightService _tonight;
    private readonly PersonalReminderStore _reminders;
    private readonly EventService _events;
    private readonly SessionAnswers _answers;
    private readonly GiveawayService _giveaways;
    private readonly QuizMasterService _quiz;
    private readonly PebbleService _pebbles;
    private readonly PollService _polls;
    private readonly ResponsePicker _picker;
    private readonly ILogger<ChatRequestComponentHandler> _logger;

    public ChatRequestComponentHandler(ChatOffers offers, PostedCards cards, TonightService tonight, PersonalReminderStore reminders,
        EventService events, SessionAnswers answers, GiveawayService giveaways, QuizMasterService quiz,
        PebbleService pebbles, PollService polls, ResponsePicker picker, ILogger<ChatRequestComponentHandler> logger)
    {
        _offers = offers;
        _cards = cards;
        _tonight = tonight;
        _reminders = reminders;
        _events = events;
        _answers = answers;
        _giveaways = giveaways;
        _quiz = quiz;
        _pebbles = pebbles;
        _polls = polls;
        _picker = picker;
        _logger = logger;
    }

    // ---- Offers ----------------------------------------------------------

    // What a click did: why it couldn't (null when it could), and what to say in the channel, if anything.
    private readonly record struct Outcome(string? Refusal, string? Said = null);

    // Takes the offer behind a button and carries it out; her button then greys out with what happened.
    // When it can't be done, the reason goes to the one who clicked and the offer stays for another click.
    private async Task RunAsync(string idText, string command, string done, Func<ChatOffer, Task<Outcome>> act)
    {
        if (_offers.Take(idText, Context.User.Id, command, out var offer) is { } notTheirs)
        {
            await RespondAsync(notTheirs, ephemeral: true);
            return;
        }

        Outcome outcome;
        try
        {
            await DeferAsync();
            outcome = await act(offer);
        }
        catch
        {
            _offers.PutBack(offer);
            throw;
        }
        if (outcome.Refusal is { } refusal)
        {
            _offers.PutBack(offer);
            await FollowupAsync(refusal, ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        if (outcome.Said is { } said) await FollowupAsync(said, allowedMentions: AllowedMentions.None);
        await GreyOutAsync(done);
    }

    [ComponentInteraction("chatreq:tonight:*")]
    public Task OnTonightAsync(string idText) => RunAsync(idText, "`/tonight`", "Appel lancé", async offer =>
    {
        var now = DateTimeOffset.UtcNow;
        var startsAt = offer.At!.Value;
        if (startsAt <= now) return new("Cette heure-là est déjà passée. Lance `/tonight` avec une autre heure.");
        if (await _tonight.GetOpenAsync(Context.Guild.Id) is { } open)
            return new($"Quelqu'un a déjà demandé qui était chaud ce soir : {MessageFormat.Link(open)}");

        var call = await _tonight.CreateAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, offer.Title, startsAt,
            TonightRules.DefaultMinimum, TonightRules.ExpiryFor(startsAt, now));
        return new(await _cards.PublishAsync(Context.Guild, Context.Channel, call));
    });

    [ComponentInteraction("chatreq:smove:*")]
    public Task OnSessionMoveAsync(string idText) =>
        RunAsync(idText, "**⚙️ Gérer** sur la carte de la session", "Session décalée", async offer =>
            new(await _answers.MoveAsync(Context.Guild, offer.SessionId, Context.User, offer.At!.Value)));

    [ComponentInteraction("chatreq:giveaway:*")]
    public Task OnGiveawayAsync(string idText) => RunAsync(idText, "`/giveaway create`", "Giveaway lancé", async offer =>
    {
        if (!SessionPermissions.IsStaff(Context.User)) return new(SessionPermissions.StaffOnlyText);
        var giveaway = await _giveaways.CreateAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, offer.Title.Trim(),
            string.Empty, offer.Winners, DateTimeOffset.UtcNow.AddMinutes(offer.Minutes));
        return new(await _cards.PublishAsync(Context.Guild, Context.Channel, giveaway));
    });

    // « Donner »: /pay's own rules (balance, tax, today's cap). Done, the gift is public like /pay's.
    [ComponentInteraction("chatreq:pay:*")]
    public Task OnPayAsync(string idText) => RunAsync(idText, "`/pay`", "Cailloux donnés", async offer =>
    {
        if (Context.Guild.GetUser(offer.TargetId) is not { IsBot: false }) return new("Je ne trouve plus cette personne sur le serveur.");
        var result = await _pebbles.PayAsync(Context.Guild.Id, Context.User.Id, offer.TargetId, offer.Amount, DateTimeOffset.UtcNow);
        var (text, refused) = EconomyCards.PayReply(result, Context.User.Id, offer.TargetId);
        return refused ? new(text) : new(null, Said: text);
    });

    // « Lancer le sondage »: the /when she read, with /when's defaults (two days, several choices). Slots
    // gone past since are dropped; fewer than two left, nothing is posted.
    [ComponentInteraction("chatreq:when:*")]
    public Task OnWhenAsync(string idText) => RunAsync(idText, "`/when create`", "Sondage lancé", async offer =>
    {
        var now = DateTimeOffset.UtcNow;
        var slots = (offer.Slots ?? Array.Empty<DateTimeOffset>()).Where(s => s > now).ToList();
        if (slots.Count < 2) return new("Ces créneaux sont presque tous passés. Redemande-moi, ou passe par `/when create`.");
        var poll = await _polls.CreatePollAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, offer.Title, slots);
        return new(await _cards.PublishAsync(Context.Guild, Context.Channel, poll));
    });

    // ---- Buttons that carry their asker ----------------------------------

    private async Task<bool> RefuseUnlessAskerAsync(string askerText)
    {
        if (ulong.TryParse(askerText, out var askerId) && askerId == Context.User.Id) return false;
        await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
        return true;
    }

    // « Annuler », under a reminder she saved.
    [ComponentInteraction("chatreq:remundo:*:*")]
    public async Task OnReminderUndoAsync(string idText, string askerText)
    {
        if (await RefuseUnlessAskerAsync(askerText)) return;

        await DeferAsync();
        // One id per person reminded (« rappelle à @Luca et @Léa »), joined by dots.
        var cancelled = false;
        foreach (var part in idText.Split('.'))
            if (int.TryParse(part, out var id) && await _reminders.CancelAsync(id, Context.User.Id))
                cancelled = true;
        if (!cancelled)
        {
            await FollowupAsync("Ce rappel n'est plus en attente : déjà envoyé, ou déjà annulé.", ephemeral: true);
            return;
        }
        await GreyOutAsync("Rappel annulé");
    }

    [ComponentInteraction("chatreq:scancel:*:*")]
    public async Task OnSessionCancelAsync(string idText, string askerText)
    {
        if (await RefuseUnlessAskerAsync(askerText)) return;
        if (await IdsOrRefuseAsync("Session invalide.", idText) is not [var eventId]) return;

        await DeferAsync(ephemeral: true);
        var session = await _events.GetEventWithParticipantsAsync(eventId);
        if (!SessionManage.CanCancel(session, Context.Guild.Id, Context.User, out var refusal))
        {
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }
        // The card's own confirmation (event:cancelyes), so a cancel is said and undone one way only.
        await FollowupAsync(SessionManage.CancelPrompt(session), components: SessionManage.CancelConfirm(eventId),
            ephemeral: true);
    }

    // « Poser une question »: QuizMasterService's own limits.
    [ComponentInteraction("chatreq:quiz:*")]
    public async Task OnQuizAsync(string askerText)
    {
        if (await RefuseUnlessAskerAsync(askerText)) return;

        await DeferAsync();
        if (await _quiz.PostOnRequestAsync(Context.Guild.Id) is { } refusal)
        {
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }
        await GreyOutAsync("Question posée");
    }

    // Her answer keeps its line. A side effect: the thing is done, whatever the edit says.
    private async Task GreyOutAsync(string label)
    {
        try
        {
            await RewriteAsync(buttons: ChatOffers.Done(label));
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not grey out a chat request's button.");
        }
    }
}
