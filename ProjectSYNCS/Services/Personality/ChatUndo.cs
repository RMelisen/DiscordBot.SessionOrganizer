using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>What one of her chat actions changed, enough to take it back (« annule ça »).</summary>
/// <param name="At">When she did it: past <see cref="ChatUndo.Window"/>, it can't be undone from chat.</param>
/// <param name="AnswerId">Her answer's message, when it went out: « annule » replied under another of her
/// messages is about that one, not this.</param>
public abstract record UndoEntry(DateTimeOffset At, ulong AnswerId);

/// <summary>A session answer from chat, and the one it replaced (null: none, the person is taken off).</summary>
public sealed record UndoSessionAnswer(DateTimeOffset At, ulong AnswerId, ulong GuildId, int EventId,
    ParticipantStatus? Previous, string Title) : UndoEntry(At, AnswerId);

/// <summary>Reminders she saved (for them, for others, a snooze): cancelled.</summary>
public sealed record UndoRemindersSet(DateTimeOffset At, ulong AnswerId, IReadOnlyList<int> Ids) : UndoEntry(At, AnswerId);

/// <summary>Reminders she cancelled: saved again, as they were, if still ahead.</summary>
public sealed record UndoRemindersCancelled(DateTimeOffset At, ulong AnswerId, IReadOnlyList<PersonalReminder> Copies)
    : UndoEntry(At, AnswerId);

/// <summary>A reminder she moved: back to its time.</summary>
public sealed record UndoReminderMoved(DateTimeOffset At, ulong AnswerId, int Id, DateTimeOffset OldDue) : UndoEntry(At, AnswerId);

/// <summary>A vote from chat: the person's votes on that poll set back to what they were.</summary>
public sealed record UndoVote(DateTimeOffset At, ulong AnswerId, ulong GuildId, int PollId, IReadOnlyList<int> Previous,
    string Title) : UndoEntry(At, AnswerId);

/// <summary>
/// Each person's last chat action she can take back (ChatterService.Undo), for <see cref="Window"/>.
/// One per person: a new action replaces the last, and an undo takes it (no undo of an undo). Daily,
/// a payment, a game and anything behind a button are not here: they have their own buttons, or
/// can't be taken back. In memory, owned by ChatterService (a singleton); a restart forgets.
/// </summary>
public sealed class ChatUndo
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private readonly Dictionary<ulong, UndoEntry> _last = new();
    private readonly object _gate = new();

    public void Record(ulong userId, UndoEntry entry)
    {
        lock (_gate)
        {
            _last[userId] = entry;
            // Bounded: old entries go when anyone records.
            if (_last.Count > 500) _last.RemoveWhere((_, old) => old.At < entry.At - Window);
        }
    }

    /// <summary>
    /// Takes their last action back, with what <paramref name="undo"/> answers; null when there is
    /// nothing to take back. The action leaves the list before <paramref name="undo"/> runs, so two
    /// « annule » can't undo it twice, and comes back if <paramref name="undo"/> throws, so they can
    /// ask again.
    /// </summary>
    /// <param name="repliedTo">The message of hers the undo replies under: it must be that action's
    /// answer, or nothing is taken.</param>
    public async Task<T?> TakeBackAsync<T>(ulong userId, ulong? repliedTo, DateTimeOffset now, Func<UndoEntry, Task<T>> undo)
        where T : struct
    {
        if (Take(userId, repliedTo, now) is not { } entry) return null;
        try
        {
            return await undo(entry);
        }
        catch
        {
            // Never over a newer action of theirs, done meanwhile.
            lock (_gate) _last.TryAdd(userId, entry);
            throw;
        }
    }

    private UndoEntry? Take(ulong userId, ulong? repliedTo, DateTimeOffset now)
    {
        lock (_gate)
        {
            if (!_last.TryGetValue(userId, out var entry)) return null;
            if (now - entry.At > Window)
            {
                _last.Remove(userId);
                return null;
            }
            if (repliedTo is { } id && id != entry.AnswerId) return null;
            _last.Remove(userId);
            return entry;
        }
    }
}
