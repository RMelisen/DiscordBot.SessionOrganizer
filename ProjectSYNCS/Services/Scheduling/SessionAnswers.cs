using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>What became of a session answer (<see cref="SessionAnswers.AnswerAsync"/>).</summary>
/// <param name="Refusal">Why nothing changed, to show the person; null when it was written.</param>
/// <param name="Session">The session as it is now, read again after the write.</param>
public sealed record SessionAnswerResult(string? Refusal, SessionEvent? Session, int JoinedBefore);

/// <summary>
/// Rejoindre / Peut-être / Refuser, wherever it is asked: the card's buttons (EventComponentHandler)
/// and chat (« inscris-moi samedi », ChatterService). One rule set: under the session's lock, closed
/// once started or cancelled, « déjà noté » for the same answer, the cap for a join, the unique index
/// for a race. The card is redrawn under the lock (the caller says how: in place for a button,
/// CardUpdater for chat); <see cref="AfterAsync"/> then syncs the native event and tells the waiting
/// list. A move from chat (<see cref="MoveAsync"/>) lives here too. Transient (it wraps EventService).
/// </summary>
public sealed class SessionAnswers
{
    private readonly EventService _events;
    private readonly SchedulingLocks _locks;
    private readonly SessionWaitlist _waitlist;
    private readonly ManageSnapshots _snapshots;
    private readonly CardUpdater _cards;
    private readonly ILogger<SessionAnswers> _logger;

    public SessionAnswers(EventService events, SchedulingLocks locks, SessionWaitlist waitlist, ManageSnapshots snapshots,
        CardUpdater cards, ILogger<SessionAnswers> logger)
    {
        _events = events;
        _locks = locks;
        _waitlist = waitlist;
        _snapshots = snapshots;
        _cards = cards;
        _logger = logger;
    }

    public async Task<SessionAnswerResult> AnswerAsync(ulong guildId, int eventId, IUser user, ParticipantStatus status,
        Func<SessionEvent, Task> redraw)
    {
        // Check capacity → write → reload → redraw, one answer at a time per session: two people on
        // the last place can't both get it, and the card can't be redrawn out of order.
        using (await _locks.Sessions.AcquireAsync(eventId))
        {
            var session = await _events.GetEventWithParticipantsAsync(eventId);
            if (session is null || session.GuildId != guildId) return new("Session introuvable.", null, 0);

            // Cancelled, or started: the lifecycle pass takes the buttons off up to five minutes later.
            if (!SessionSeats.CanRespond(session, DateTimeOffset.UtcNow, out var refusal))
                return new(refusal, session, 0);

            var joinedBefore = session.Participants.Count(p => p.Status == ParticipantStatus.Joined);
            var mine = session.Participants.FirstOrDefault(p => p.UserId == user.Id);
            if (mine?.Status == status)
                return new(status switch
                {
                    ParticipantStatus.Joined => "Ton inscription est déjà notée ✅",
                    ParticipantStatus.Maybe => "Tu es déjà en « peut-être ».",
                    _ => "C'est déjà noté : tu ne viens pas.",
                }, session, joinedBefore);

            if (status == ParticipantStatus.Joined && session.MaxPlayers != 0 && joinedBefore >= session.MaxPlayers)
                return new($"Cette session est complète ({session.MaxPlayers}/{session.MaxPlayers}). " +
                           "Clique **Peut-être** : je préviens les « peut-être » par DM dès qu'une place se libère.",
                    session, joinedBefore);

            try
            {
                await _events.UpsertParticipantAsync(session, userId: user.Id, username: user.Username, status: status);
            }
            catch (DbUpdateException ex)
            {
                // The unique index on (session, person): an answer that raced another. Already done.
                _logger.LogInformation(ex, "Duplicate answer on session {EventId} by {UserId}.", eventId, user.Id);
                return new("C'est déjà noté.", session, joinedBefore);
            }

            var updated = (await _events.GetEventWithParticipantsAsync(eventId))!;
            await redraw(updated);
            return new(null, updated, joinedBefore);
        }
    }

    /// <summary>
    /// An answer from chat taken back (« annule ça »): the person's answer set back to
    /// <paramref name="previous"/>, or taken off when they had none. Same lock and state rules as an
    /// answer; <see cref="AfterAsync"/> follows the same way.
    /// </summary>
    public async Task<SessionAnswerResult> RestoreAsync(ulong guildId, int eventId, IUser user, ParticipantStatus? previous,
        Func<SessionEvent, Task> redraw)
    {
        using (await _locks.Sessions.AcquireAsync(eventId))
        {
            var session = await _events.GetEventWithParticipantsAsync(eventId);
            if (session is null || session.GuildId != guildId) return new("Session introuvable.", null, 0);
            if (!SessionSeats.CanRespond(session, DateTimeOffset.UtcNow, out var refusal))
                return new(refusal, session, 0);

            var joinedBefore = session.Participants.Count(p => p.Status == ParticipantStatus.Joined);
            if (previous is { } status)
            {
                // Back to « Rejoindre » on a session filled since: the place is gone.
                if (status == ParticipantStatus.Joined && session.MaxPlayers != 0 && joinedBefore >= session.MaxPlayers
                    && session.Participants.FirstOrDefault(p => p.UserId == user.Id)?.Status != ParticipantStatus.Joined)
                    return new($"La session s'est remplie entre-temps ({session.MaxPlayers}/{session.MaxPlayers}).", session, joinedBefore);
                await _events.UpsertParticipantAsync(session, userId: user.Id, username: user.Username, status: status);
            }
            else await _events.RemoveParticipantAsync(session, user.Id);

            var updated = (await _events.GetEventWithParticipantsAsync(eventId))!;
            await redraw(updated);
            return new(null, updated, joinedBefore);
        }
    }

    /// <summary>
    /// After a written answer, off the lock: the linked native event's list, and the waiting list
    /// when someone left a full session. Never before the card, so the answer is never kept waiting.
    /// </summary>
    public async Task AfterAsync(SocketGuild guild, SessionAnswerResult result)
    {
        if (result.Refusal is not null || result.Session is not { } session) return;
        await SessionEventSync.UpdateAsync(guild, session, _logger);
        var joinedAfter = session.Participants.Count(p => p.Status == ParticipantStatus.Joined);
        if (SessionSeats.PlaceOpened(session.MaxPlayers, result.JoinedBefore, joinedAfter))
            await _waitlist.NotifyPlaceOpenedAsync(session);
    }

    /// <summary>
    /// A session moved from chat (« décale la session de samedi à 22h », offered behind a button):
    /// the edit form's rules with only the time changed (organiser or staff, not cancelled, the
    /// reminders re-armed by UpdateEventAsync), its card redrawn and its native event synced.
    /// Null when moved, else why not.
    /// </summary>
    public async Task<string?> MoveAsync(SocketGuild guild, int eventId, IUser user, DateTimeOffset newAt)
    {
        SessionEvent updated;
        using (await _locks.Sessions.AcquireAsync(eventId))
        {
            var session = await _events.GetEventWithParticipantsAsync(eventId);
            if (session is null || session.GuildId != guild.Id) return "Session introuvable.";
            if (!SessionPermissions.CanManage(user, session))
                return "Seul l'organisateur ou un administrateur peut modifier cette session.";
            if (session.IsCancelled) return "Cette session a été annulée entre-temps : rien n'a été modifié.";
            if (newAt <= DateTimeOffset.UtcNow) return "Cette heure-là est déjà passée.";

            await _events.UpdateEventAsync(eventId, session.Title, newAt, session.MaxPlayers, session.DurationMinutes,
                session.Description ?? string.Empty);
            updated = (await _events.GetEventWithParticipantsAsync(eventId))!;
            _snapshots.Forget(eventId);
            await _cards.RedrawSessionAsync(guild, updated);
        }
        await SessionEventSync.UpdateAsync(guild, updated, _logger);
        return null;
    }
}
