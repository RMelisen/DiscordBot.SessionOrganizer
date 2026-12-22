using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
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
/// for a race. The card is redrawn under the lock (where it lives, or as the caller says: in place for a
/// button); <see cref="AfterAsync"/> then syncs the native event and tells the waiting list. A move from
/// chat (<see cref="MoveAsync"/>) lives here too. Transient (it wraps EventService).
/// </summary>
public sealed class SessionAnswers
{
    private readonly EventService _events;
    private readonly SchedulingLocks _locks;
    private readonly SessionWaitlist _waitlist;
    private readonly ManageSnapshots _snapshots;
    private readonly PostedCards _cards;
    private readonly ILogger<SessionAnswers> _logger;

    public SessionAnswers(EventService events, SchedulingLocks locks, SessionWaitlist waitlist, ManageSnapshots snapshots,
        PostedCards cards, ILogger<SessionAnswers> logger)
    {
        _events = events;
        _locks = locks;
        _waitlist = waitlist;
        _snapshots = snapshots;
        _cards = cards;
        _logger = logger;
    }

    public Task<SessionAnswerResult> AnswerAsync(SocketGuild guild, int eventId, IUser user, ParticipantStatus status,
        Func<SessionEvent, Task>? redraw = null) =>
        ChangeAsync(guild, eventId, redraw, async (session, joined) =>
        {
            if (session.Participants.FirstOrDefault(p => p.UserId == user.Id)?.Status == status)
                return status switch
                {
                    ParticipantStatus.Joined => "Ton inscription est déjà notée ✅",
                    ParticipantStatus.Maybe => "Tu es déjà en « peut-être ».",
                    _ => "C'est déjà noté : tu ne viens pas.",
                };
            if (status == ParticipantStatus.Joined && session.MaxPlayers != 0 && joined >= session.MaxPlayers)
                return $"Cette session est complète ({session.MaxPlayers}/{session.MaxPlayers}). " +
                       "Clique **Peut-être** : je préviens les « peut-être » par DM dès qu'une place se libère.";
            try
            {
                await _events.UpsertParticipantAsync(session, user.Id, user.Username, status);
                return null;
            }
            catch (DbUpdateException ex)
            {
                // The unique index on (session, person): an answer that raced another. Already done.
                _logger.LogInformation(ex, "Duplicate answer on session {EventId} by {UserId}.", eventId, user.Id);
                return "C'est déjà noté.";
            }
        });

    /// <summary>
    /// An answer from chat taken back (« annule ça »): the person's answer set back to
    /// <paramref name="previous"/>, or taken off when they had none. Same lock and state rules as an
    /// answer; <see cref="AfterAsync"/> follows the same way.
    /// </summary>
    public Task<SessionAnswerResult> RestoreAsync(SocketGuild guild, int eventId, IUser user, ParticipantStatus? previous) =>
        ChangeAsync(guild, eventId, null, async (session, joined) =>
        {
            if (previous is not { } status)
            {
                await _events.RemoveParticipantAsync(session, user.Id);
                return null;
            }
            // Back to « Rejoindre » on a session filled since: the place is gone.
            if (status == ParticipantStatus.Joined && session.MaxPlayers != 0 && joined >= session.MaxPlayers
                && session.Participants.FirstOrDefault(p => p.UserId == user.Id)?.Status != ParticipantStatus.Joined)
                return $"La session s'est remplie entre-temps ({session.MaxPlayers}/{session.MaxPlayers}).";
            await _events.UpsertParticipantAsync(session, user.Id, user.Username, status);
            return null;
        });

    // Check → write → reload → redraw, one answer at a time per session: two people on the last place can't
    // both get it, and the card can't be redrawn out of order. `write` gets the session and how many have
    // joined, and gives back why nothing changed (null when it was written).
    private async Task<SessionAnswerResult> ChangeAsync(SocketGuild guild, int eventId, Func<SessionEvent, Task>? redraw,
        Func<SessionEvent, int, Task<string?>> write)
    {
        using (await _locks.Sessions.AcquireAsync(eventId))
        {
            var session = await _events.GetEventWithParticipantsAsync(eventId);
            if (session is null || session.GuildId != guild.Id) return new("Session introuvable.", null, 0);

            // Cancelled, or started: the lifecycle pass takes the buttons off up to five minutes later.
            if (!SessionSeats.CanRespond(session, DateTimeOffset.UtcNow, out var refusal))
                return new(refusal, session, 0);

            var joinedBefore = session.Participants.Count(p => p.Status == ParticipantStatus.Joined);
            if (await write(session, joinedBefore) is { } unchanged) return new(unchanged, session, joinedBefore);

            var updated = (await _events.GetEventWithParticipantsAsync(eventId))!;
            if (redraw is not null) await redraw(updated);
            else await _cards.RedrawAsync(guild, updated);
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
            if (!SessionManage.CanEdit(session, guild.Id, user, out var refusal)) return refusal;
            if (newAt <= DateTimeOffset.UtcNow) return "Cette heure-là est déjà passée.";

            await _events.UpdateEventAsync(eventId, session.Title, newAt, session.MaxPlayers, session.DurationMinutes,
                session.Description ?? string.Empty);
            updated = (await _events.GetEventWithParticipantsAsync(eventId))!;
            _snapshots.Forget(eventId);
            await _cards.RedrawAsync(guild, updated);
        }
        await SessionEventSync.UpdateAsync(guild, updated, _logger);
        return null;
    }
}
