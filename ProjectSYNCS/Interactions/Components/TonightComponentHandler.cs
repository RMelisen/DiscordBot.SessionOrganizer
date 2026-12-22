using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /tonight's buttons. Every one touches the database before it can redraw, so each defers first.
public class TonightComponentHandler : SyncsModuleBase
{
    private readonly TonightService _tonight;
    private readonly EventService _events;
    private readonly PostedCards _cards;
    private readonly BadgeAwarder _badges;
    private readonly ResponsePicker _picker;
    private readonly ILogger<TonightComponentHandler> _logger;

    public TonightComponentHandler(TonightService tonight, EventService events, PostedCards cards, BadgeAwarder badges,
        ResponsePicker picker, ILogger<TonightComponentHandler> logger)
    {
        _tonight = tonight;
        _events = events;
        _cards = cards;
        _badges = badges;
        _picker = picker;
        _logger = logger;
    }

    [ComponentInteraction("tonight:in:*")]
    public Task OnInAsync(string id) => AnswerAsync(id, TonightStatus.In);

    [ComponentInteraction("tonight:maybe:*")]
    public Task OnMaybeAsync(string id) => AnswerAsync(id, TonightStatus.Maybe);

    [ComponentInteraction("tonight:out:*")]
    public Task OnOutAsync(string id) => AnswerAsync(id, TonightStatus.Out);

    private async Task AnswerAsync(string idStr, TonightStatus status)
    {
        if (await IdsOrRefuseAsync("Cet appel n'existe plus.", idStr) is not [var id]) return;
        await DeferAsync();
        if (await _tonight.GetAsync(id) is not { } call || call.GuildId != Context.Guild.Id)
        {
            await FollowupAsync("Cet appel n'existe plus.", ephemeral: true);
            return;
        }
        if (call.Closed)
        {
            await FollowupAsync("Cet appel est terminé.", ephemeral: true);
            return;
        }

        var changed = await _tonight.AnswerAsync(id, Context.User.Id, status);
        var updated = (await _tonight.GetAsync(id))!;
        await RedrawHereAsync(updated);

        if (!changed)
        {
            await FollowupAsync("C'est déjà ce que tu avais répondu.", ephemeral: true);
            return;
        }

        // The minimum just got reached: one ping to the « chauds », once ever (the flag is written
        // before the message, so a crash costs the line, never a second ping).
        if (TonightRules.CountIn(updated) >= updated.Minimum && await _tonight.ClaimThresholdAsync(id))
        {
            _badges.Award(Context.Guild.Id, updated.OrganizerId, MemberBadges.Keys.Rallier);   // the claim is saved
            await AnnounceAsync(updated);
        }
    }

    private async Task AnnounceAsync(TonightCall call)
    {
        try
        {
            var ids = call.Responses.Where(r => r.Status == TonightStatus.In).Select(r => r.UserId).ToList();
            var line = _picker.Format(BotResponses.TonightThresholdLines, ids.Count);
            await Context.Channel.SendMessageAsync(
                $"{line}\n{FrenchText.Mentions(ids)}\n" +
                $"-# <@{call.OrganizerId}> peut maintenant cliquer sur « Créer la session ».",
                allowedMentions: new AllowedMentions { UserIds = ids },
                messageReference: new MessageReference(call.MessageId));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to announce tonight call {CallId}.", call.Id);
        }
    }

    [ComponentInteraction("tonight:session:*")]
    public async Task OnSessionAsync(string idStr)
    {
        if (await IdsOrRefuseAsync("Cet appel n'existe plus.", idStr) is not [var id]) return;
        await DeferAsync();

        var call = await _tonight.GetAsync(id);
        if (call is null || call.GuildId != Context.Guild.Id || call.Closed)
        {
            await FollowupAsync("Cet appel est terminé.", ephemeral: true);
            return;
        }
        if (!SessionPermissions.CanManage(Context.User, call))
        {
            await FollowupAsync($"C'est <@{call.OrganizerId}> (ou le staff) qui lance la session.", ephemeral: true,
                allowedMentions: AllowedMentions.None);
            return;
        }
        if (call.StartsAt <= DateTimeOffset.UtcNow)
        {
            await FollowupAsync("L'heure est passée : plus besoin de session, jouez !", ephemeral: true);
            return;
        }
        // One session, whoever clicks first (and never after the midnight sweep).
        if (!await _tonight.ClaimCloseAsync(id))
        {
            await FollowupAsync("La session a déjà été créée.", ephemeral: true);
            return;
        }

        SessionEvent session;
        string? refusal;
        try
        {
            session = await _events.CreateEventAsync(call.GuildId, call.ChannelId, call.OrganizerId,
                string.IsNullOrEmpty(call.Game) ? $"Soirée du {AppTime.ToZoned(call.StartsAt):dd'/'MM}" : call.Game,
                SessionCategory.Game, call.StartsAt, maxPlayers: 0, participants: Participants(call));
            refusal = await _cards.PublishAsync(Context.Guild, Context.Channel, session);
        }
        catch
        {
            // The close was taken for a session that isn't there: the call opens again.
            await _tonight.ReopenAsync(id);
            throw;
        }
        if (refusal is not null)
        {
            await _tonight.ReopenAsync(id);
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }

        await _tonight.SetSessionAsync(id, session.Id);
        call.Closed = true;
        call.SessionEventId = session.Id;
        await RedrawHereAsync(call);
    }

    // Whoever said they were in, or maybe, is on the session from the start.
    private IEnumerable<Participant> Participants(TonightCall call) =>
        call.Responses.Where(r => r.Status != TonightStatus.Out).Select(r => new Participant
        {
            UserId = r.UserId,
            Username = Context.Guild.GetUser(r.UserId)?.Username ?? string.Empty,
            Status = r.Status == TonightStatus.In ? ParticipantStatus.Joined : ParticipantStatus.Maybe,
        });

    private Task RedrawHereAsync(TonightCall call) => _cards.RedrawClickedAsync(Context.Guild, call, Context.Interaction);
}
