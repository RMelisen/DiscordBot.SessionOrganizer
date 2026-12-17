using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// The buttons under her answers to chat requests (ChatterService.Requests, .Actions) that aren't a
// wizard's: « Lancer l'appel » posts the /tonight card, « Annuler » takes back a reminder she saved,
// « Décaler » / « Annuler la session » change a session (its rights checked again here),
// « Lancer le giveaway » (staff, again) and « Poser une question » (QuizMasterService's own limits),
// « Donner » (/pay's rules, at the click) and « Lancer le sondage » (a /when, published here).
// Only the asker may press them. The /arcade games' « Lancer la partie » lives in ArcadeModule. The session and vote buttons live in ScheduleModule and VoteModule, whose
// drafts are theirs.
[CommandContextType(InteractionContextType.Guild)]
public class ChatRequestComponentHandler : SyncsModuleBase
{
    private readonly ChatOffers _offers;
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

    public ChatRequestComponentHandler(ChatOffers offers, TonightService tonight, PersonalReminderStore reminders,
        EventService events, SessionAnswers answers, GiveawayService giveaways, QuizMasterService quiz,
        PebbleService pebbles, PollService polls, ResponsePicker picker, ILogger<ChatRequestComponentHandler> logger)
    {
        _offers = offers;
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

    [ComponentInteraction("chatreq:tonight:*")]
    public async Task OnTonightAsync(string idText)
    {
        if (!int.TryParse(idText, out var id) || !_offers.TryGet(id, out var offer))
        {
            await RespondAsync(ChatOfferText.Expired("`/tonight`"), ephemeral: true);
            return;
        }
        if (offer.AskerId != Context.User.Id)
        {
            await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
            return;
        }
        // One call per offer: of two clicks, one takes it.
        if (!_offers.TryTake(id, out offer))
        {
            await RespondAsync("C'est déjà lancé.", ephemeral: true);
            return;
        }

        await DeferAsync();
        var startsAt = offer.At!.Value;
        if (startsAt <= DateTimeOffset.UtcNow)
        {
            await FollowupAsync("Cette heure-là est déjà passée. Lance `/tonight` avec une autre heure.", ephemeral: true);
            return;
        }
        if (await _tonight.GetOpenAsync(Context.Guild.Id) is { } open)
        {
            await FollowupAsync($"Quelqu'un a déjà demandé qui était chaud ce soir : {TonightModule.Link(open)}", ephemeral: true);
            return;
        }

        var call = await _tonight.CreateAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, offer.Title, startsAt,
            TonightModule.DefaultMinimum, TonightModule.ExpiryFor(startsAt));
        try
        {
            var card = await Context.Channel.SendMessageAsync(embed: TonightModule.BuildEmbed(call),
                components: TonightModule.BuildComponents(call), allowedMentions: AllowedMentions.None);
            await _tonight.SetMessageAsync(call.Id, card.Id);
        }
        catch (Exception ex)
        {
            // A call with no card would block the next /tonight until midnight: close it.
            _logger.LogWarning(ex, "Could not post the /tonight card for call {CallId}; closing it.", call.Id);
            await _tonight.ClaimCloseAsync(call.Id);
            _offers.PutBack(id, offer);
            await FollowupAsync("Je n'ai pas pu poster l'appel ici. Il me manque peut-être une permission dans ce salon.",
                ephemeral: true);
            return;
        }
        await DisableAsync("Appel lancé");
    }

    [ComponentInteraction("chatreq:remundo:*:*")]
    public async Task OnReminderUndoAsync(string idText, string askerText)
    {
        if (!ulong.TryParse(askerText, out var askerId) || askerId != Context.User.Id)
        {
            await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
            return;
        }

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
        await DisableAsync("Rappel annulé");
    }

    // Takes the offer behind a button for its asker, or answers why not (null).
    private async Task<ChatOffer?> TakeOfferAsync(string idText, string command, string taken)
    {
        if (!int.TryParse(idText, out var id) || !_offers.TryGet(id, out var offer))
        {
            await RespondAsync(ChatOfferText.Expired(command), ephemeral: true);
            return null;
        }
        if (offer.AskerId != Context.User.Id)
        {
            await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
            return null;
        }
        if (!_offers.TryTake(id, out offer))
        {
            await RespondAsync(taken, ephemeral: true);
            return null;
        }
        return offer;
    }

    [ComponentInteraction("chatreq:smove:*")]
    public async Task OnSessionMoveAsync(string idText)
    {
        if (await TakeOfferAsync(idText, "**⚙️ Gérer** sur la carte de la session", "C'est déjà fait.") is not { } offer) return;
        await DeferAsync();
        // The rights, the state and the time are checked again: an hour may have passed.
        if (await _answers.MoveAsync(Context.Guild, offer.SessionId, Context.User, offer.At!.Value) is { } refusal)
        {
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }
        await DisableAsync("Session décalée");
    }

    [ComponentInteraction("chatreq:scancel:*:*")]
    public async Task OnSessionCancelAsync(string idText, string askerText)
    {
        if (!ulong.TryParse(askerText, out var askerId) || askerId != Context.User.Id)
        {
            await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
            return;
        }
        if (await IdsOrRefuseAsync("Session invalide.", idText) is not [var eventId]) return;
        await DeferAsync(ephemeral: true);
        var session = await _events.GetEventWithParticipantsAsync(eventId);
        if (session is null || session.GuildId != Context.Guild.Id || session.IsCancelled)
        {
            await FollowupAsync("Cette session n'existe plus, ou elle est déjà annulée.", ephemeral: true);
            return;
        }
        if (!SessionPermissions.CanManage(Context.User, session))
        {
            await FollowupAsync("Seul l'organisateur ou un administrateur peut annuler cette session.", ephemeral: true);
            return;
        }
        // The card's own confirmation (event:cancelyes), so a cancel is said and undone one way only.
        await FollowupAsync(SessionManage.CancelPrompt(session), components: SessionManage.CancelConfirm(eventId),
            ephemeral: true);
    }

    [ComponentInteraction("chatreq:giveaway:*")]
    public async Task OnGiveawayAsync(string idText)
    {
        if (await TakeOfferAsync(idText, "`/giveaway create`", "C'est déjà lancé.") is not { } offer) return;
        if (!SessionPermissions.IsStaff(Context.User))
        {
            await RespondAsync(SessionPermissions.StaffOnlyText, ephemeral: true);
            return;
        }
        await DeferAsync();
        var giveaway = await _giveaways.CreateAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, offer.Title.Trim(),
            string.Empty, offer.Winners, DateTimeOffset.UtcNow.AddMinutes(offer.Minutes));
        try
        {
            var card = await Context.Channel.SendMessageAsync(embed: GiveawayModule.BuildEmbed(giveaway),
                components: GiveawayModule.BuildComponents(giveaway), allowedMentions: AllowedMentions.None);
            await _giveaways.SetMessageLocationAsync(giveaway.Id, Context.Channel.Id, card.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not post giveaway {GiveawayId} from chat.", giveaway.Id);
            await FollowupAsync("Je n'ai pas pu poster le tirage ici. Passe par `/giveaway create`.", ephemeral: true);
            return;
        }
        await DisableAsync("Giveaway lancé");
    }

    [ComponentInteraction("chatreq:quiz:*")]
    public async Task OnQuizAsync(string askerText)
    {
        if (!ulong.TryParse(askerText, out var askerId) || askerId != Context.User.Id)
        {
            await RespondAsync(_picker.Pick(BotResponses.RequestNotYoursLines), ephemeral: true);
            return;
        }
        await DeferAsync();
        if (await _quiz.PostOnRequestAsync(Context.Guild.Id) is { } refusal)
        {
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }
        await DisableAsync("Question posée");
    }

    // « Donner »: /pay's own rules now (balance, tax, today's cap). Done, the gift is public like
    // /pay's; refused, it stays private and the offer stays, so they can click again once they can.
    [ComponentInteraction("chatreq:pay:*")]
    public async Task OnPayAsync(string idText)
    {
        if (await TakeOfferAsync(idText, "`/pay`", "C'est déjà donné.") is not { } offer) return;
        await DeferAsync();
        if (Context.Guild.GetUser(offer.TargetId) is not { IsBot: false })
        {
            await FollowupAsync("Je ne trouve plus cette personne sur le serveur.", ephemeral: true);
            return;
        }
        var result = await _pebbles.PayAsync(Context.Guild.Id, Context.User.Id, offer.TargetId, offer.Amount, DateTimeOffset.UtcNow);
        var (text, refused) = EconomyModule.PayReply(result, Context.User.Id, offer.TargetId);
        if (refused)
        {
            _offers.PutBack(int.Parse(idText), offer);
            await FollowupAsync(text, ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        await FollowupAsync(text, allowedMentions: AllowedMentions.None);
        await DisableAsync("Cailloux donnés");
    }

    // « Lancer le sondage »: the /when she read, published here with /when's defaults (two days,
    // several choices). Slots gone past since are dropped; fewer than two left, nothing is posted.
    [ComponentInteraction("chatreq:when:*")]
    public async Task OnWhenAsync(string idText)
    {
        if (await TakeOfferAsync(idText, "`/when create`", "C'est déjà lancé.") is not { } offer) return;
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var slots = (offer.Slots ?? Array.Empty<DateTimeOffset>()).Where(s => s > now).ToList();
        if (slots.Count < 2)
        {
            await FollowupAsync("Ces créneaux sont presque tous passés. Redemande-moi, ou passe par `/when create`.", ephemeral: true);
            return;
        }
        var poll = await _polls.CreatePollAsync(Context.Guild.Id, Context.Channel.Id, Context.User.Id, offer.Title, slots,
            PollSettings.Default);
        var full = (await _polls.GetPollWithVotesAsync(poll.Id))!;
        try
        {
            var card = await PollCards.SendAsync(Context.Channel, full);
            await _polls.SetMessageIdAsync(poll.Id, card.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not post the card of poll {PollId} from chat; removing it.", poll.Id);
            await _polls.DeletePollAsync(poll.Id);
            await FollowupAsync(CardPostFailure.Explain(Context.Guild, Context.Channel, "le sondage"), ephemeral: true);
            return;
        }
        await DisableAsync("Sondage lancé");
    }

    // Her answer keeps its line; its one button turns grey with what happened.
    private async Task DisableAsync(string label)
    {
        try
        {
            var done = new ComponentBuilder()
                .WithButton(label, $"chatreq:done:{Context.Interaction.Id}", ButtonStyle.Secondary, disabled: true)
                .Build();
            await ((SocketMessageComponent)Context.Interaction).ModifyOriginalResponseAsync(p => p.Components = done);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not grey out a chat request's button.");
        }
    }
}
