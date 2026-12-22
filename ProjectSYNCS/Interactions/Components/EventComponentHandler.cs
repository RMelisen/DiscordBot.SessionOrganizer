using Discord;
using Discord.Interactions;
using Discord.Net;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// Every handler that reads the database before it can show anything defers first (root CLAUDE.md,
// reliability): the card is then redrawn with ModifyOriginalResponseAsync, and refusals go out as
// ephemeral follow-ups. « Modifier » is the exception: a modal must be the first response, so it
// opens from the « Gérer » panel's snapshot when it can (ManageSnapshots).
//
// The card carries the answers and « ⚙️ Gérer »; Gérer opens an ephemeral panel (organiser and
// staff only) with Modifier, Annuler, Republier and the rest. Cards posted before the panel still
// carry event:edit / event:cancel / event:removenative: the same handlers serve both.
public class EventComponentHandler : SyncsModuleBase
{
    private readonly EventService _eventService;
    private readonly SessionAnswers _answers;
    private readonly SchedulingLocks _locks;
    private readonly ManageSnapshots _snapshots;
    private readonly PostedCards _cards;
    private readonly ILogger<EventComponentHandler> _logger;

    public EventComponentHandler(EventService eventService, SessionAnswers answers,
        SchedulingLocks locks, ManageSnapshots snapshots, PostedCards cards, ILogger<EventComponentHandler> logger)
    {
        _eventService = eventService;
        _answers = answers;
        _locks = locks;
        _snapshots = snapshots;
        _cards = cards;
        _logger = logger;
    }

    [ComponentInteraction("event:join:*")]
    public Task OnJoinAsync(string eventIdStr) =>
        HandleButtonAsync(eventIdStr, ParticipantStatus.Joined);

    [ComponentInteraction("event:sub:*")]
    public Task OnSubAsync(string eventIdStr) =>
        HandleButtonAsync(eventIdStr, ParticipantStatus.Maybe);

    [ComponentInteraction("event:decline:*")]
    public Task OnDeclineAsync(string eventIdStr) =>
        HandleButtonAsync(eventIdStr, ParticipantStatus.Declined);

    // ---- « ⚙️ Gérer » ----------------------------------------------------

    [ComponentInteraction("event:manage:*")]
    public async Task OnManageAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        await DeferAsync(ephemeral: true);
        if (await LoadHereAsync(eventId) is not { } session) return;
        if (!SessionPermissions.CanManage(Context.User, session))
        {
            await FollowupAsync($"Cette session est à <@{session.OrganizerId}> : seul l'organisateur ou un administrateur peut la gérer.",
                ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        if (session.IsCancelled)
        {
            await FollowupAsync("Cette session est annulée.", ephemeral: true);
            return;
        }

        _snapshots.Remember(Context.User.Id, session);
        await FollowupAsync(SessionManage.Panel(session), components: SessionManage.PanelComponents(session), ephemeral: true);
    }

    [ComponentInteraction("event:edit:*")]
    public async Task OnEditAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        // From the panel, the snapshot it took: no read on the Pi before the modal. The submit
        // reads the row again and checks everything there.
        if (_snapshots.Session(Context.User.Id, eventId) is { } snapshot)
        {
            await RespondWithModalAsync(ScheduleModule.BuildEditModal(snapshot));
            return;
        }

        var session = await _eventService.GetEventWithParticipantsAsync(eventId);
        if (!SessionManage.CanEdit(session, Context.Guild.Id, Context.User, out var refusal))
        {
            await RespondAsync(refusal, ephemeral: true);
            return;
        }
        await RespondWithModalAsync(ScheduleModule.BuildEditModal(session));
    }

    // ---- Cancel: asks first ----------------------------------------------

    [ComponentInteraction("event:cancel:*")]
    public async Task OnCancelAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        bool panel = OnEphemeral;
        await DeferAsync(ephemeral: true);
        var session = _snapshots.Session(Context.User.Id, eventId) ?? await _eventService.GetEventWithParticipantsAsync(eventId);
        if (!SessionManage.CanCancel(session, Context.Guild.Id, Context.User, out var refusal))
        {
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }

        // From the panel the prompt replaces it; from an old card's button it comes as its own message.
        if (panel)
            await RewriteAsync(SessionManage.CancelPrompt(session), buttons: SessionManage.CancelConfirm(eventId));
        else
            await FollowupAsync(SessionManage.CancelPrompt(session), components: SessionManage.CancelConfirm(eventId),
                ephemeral: true);
    }

    [ComponentInteraction("event:cancelno:*")]
    public Task OnCancelNoAsync(string eventIdStr) => RewriteAsync("D'accord, la session est maintenue.");

    [ComponentInteraction("event:cancelyes:*")]
    public async Task OnCancelYesAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        await DeferAsync();
        SessionEvent session;
        using (await _locks.Sessions.AcquireAsync(eventId))
        {
            var found = await _eventService.GetEventWithParticipantsAsync(eventId);
            if (!SessionManage.CanCancel(found, Context.Guild.Id, Context.User, out var refusal))
            {
                await RewriteAsync(refusal);
                return;
            }

            session = found;
            await _eventService.CancelEventAsync(eventId);
            session.IsCancelled = true;
            _snapshots.Forget(eventId);
        }

        // Each step on its own: a card that can't be edited never costs the DMs or the native
        // event's removal (PostedCards swallows its failures).
        await _cards.RedrawAsync(Context.Guild, session);
        await SessionEventSync.DeleteAsync(Context.Guild, session.NativeEventId, _logger);
        await SessionNotifier.NotifyCancelledAsync(Context.Client, session, _logger);

        await RewriteAsync("La session a été annulée. Les participants ont été prévenus.");
    }

    // ---- The rest of the panel -------------------------------------------

    [ComponentInteraction("event:repost:*")]
    public async Task OnRepostAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        await DeferAsync();
        var session = await _eventService.GetEventWithParticipantsAsync(eventId);
        if (session is null || session.GuildId != Context.Guild.Id || !SessionPermissions.CanManage(Context.User, session))
        {
            await RewriteAsync("Session introuvable.");
            return;
        }
        var result = await _cards.RepostAsync(Context.Guild, Context.Channel, new CardRef(CardKind.Session, eventId));
        await RewriteAsync(result == RepostResult.Reposted ? "Carte republiée ici 📌" : "Cette session est annulée.");
    }

    [ComponentInteraction("event:stopseries:*")]
    public async Task OnStopSeriesAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        await DeferAsync();
        var session = await _eventService.GetEventWithParticipantsAsync(eventId);
        if (session is null || session.GuildId != Context.Guild.Id || session.RecurringSessionId is not { } seriesId)
        {
            await RewriteAsync("Cette session ne fait pas partie d'une série.");
            return;
        }
        if (!SessionPermissions.CanManage(Context.User, session))
        {
            await RewriteAsync("Seul l'organisateur ou un administrateur peut arrêter cette série.");
            return;
        }
        await _eventService.StopSeriesAsync(seriesId);
        await RewriteAsync("Série arrêtée : plus aucune session ne sera postée. Celles déjà sur le salon restent, annule-les une par une si besoin.");
    }

    [ComponentInteraction("event:createnative:*")]
    public async Task OnCreateNativeAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        await DeferAsync();
        if (await LoadHereAsync(eventId) is not { } session) return;

        if (session.IsCancelled)
        {
            await FollowupAsync("Cette session est annulée.", ephemeral: true);
            return;
        }

        if (!SessionPermissions.CanManage(Context.User, session))
        {
            await FollowupAsync("Seul l'organisateur ou un administrateur peut créer l'événement Discord.", ephemeral: true);
            return;
        }

        if (session.NativeEventId != 0)
        {
            await FollowupAsync("Un événement Discord est déjà lié à cette session.", ephemeral: true);
            return;
        }

        // Precise feedback: most failures here are the bot missing this permission.
        if (!Context.Guild.CurrentUser.GuildPermissions.ManageEvents)
        {
            await FollowupAsync(
                "Je n'ai pas la permission « Gérer les événements » sur ce serveur. " +
                "Demande à un admin de me l'accorder, puis réessaie.",
                ephemeral: true);
            return;
        }

        var nativeId = await SessionEventSync.CreateAsync(Context.Guild, session, _logger);
        if (nativeId is not ulong id)
        {
            await FollowupAsync(
                "Impossible de créer l'événement Discord. Réessaie plus tard — le détail de l'erreur est dans mes logs.",
                ephemeral: true);
            return;
        }

        await _eventService.SetNativeEventIdAsync(eventId, id);
        session.NativeEventId = id;
        await RedrawHereAsync(session);
    }

    [ComponentInteraction("event:removenative:*")]
    public async Task OnRemoveNativeAsync(string eventIdStr)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        bool panel = OnEphemeral;
        await DeferAsync();
        if (await LoadHereAsync(eventId) is not { } session) return;

        if (!SessionPermissions.CanManage(Context.User, session))
        {
            await FollowupAsync("Seul l'organisateur ou un administrateur peut gérer l'événement Discord.", ephemeral: true);
            return;
        }

        if (session.NativeEventId == 0)
        {
            await FollowupAsync("Aucun événement Discord n'est lié à cette session.", ephemeral: true);
            return;
        }

        await SessionEventSync.DeleteAsync(Context.Guild, session.NativeEventId, _logger);
        await _eventService.SetNativeEventIdAsync(eventId, 0);
        session.NativeEventId = 0;

        if (panel)
        {
            await _cards.RedrawAsync(Context.Guild, session);
            await RewriteAsync("Événement Discord retiré.");
        }
        else
            await RedrawHereAsync(session);
    }

    // ---- Rejoindre / Peut-être / Refuser ---------------------------------

    private async Task HandleButtonAsync(string eventIdStr, ParticipantStatus newStatus)
    {
        if (await IdsOrRefuseAsync("ID de session invalide.", eventIdStr) is not [var eventId]) return;

        // The most-clicked buttons of the bot: two reads and a write before the card can change.
        await DeferAsync();

        // The rules are SessionAnswers', shared with chat (« inscris-moi samedi »). The button lives
        // on the session message, so the card is redrawn in place: no confirmation message.
        var result = await _answers.AnswerAsync(Context.Guild, eventId, Context.User, newStatus, RedrawHereAsync);
        if (result.Refusal is { } refusal)
        {
            await FollowupAsync(refusal, ephemeral: true);
            return;
        }

        // The native event's list and the waiting list, after the card so neither delays the click.
        await _answers.AfterAsync(Context.Guild, result);
    }

    // The session, when it exists on this server; refuses (a follow-up, after the defer) otherwise.
    private async Task<SessionEvent?> LoadHereAsync(int eventId)
    {
        var session = await _eventService.GetEventWithParticipantsAsync(eventId);
        if (session is not null && session.GuildId == Context.Guild.Id) return session;
        await FollowupAsync("Session introuvable.", ephemeral: true);
        return null;
    }

    private Task RedrawHereAsync(SessionEvent session) => _cards.RedrawClickedAsync(Context.Guild, session, Context.Interaction);
}
