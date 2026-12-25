namespace ProjectSYNCS.Helpers;

/// <summary>
/// Who she is still listening to, per (channel, person), for messages that neither tag her, reply to
/// her nor say her name: the Discord twin of her Minecraft body's call and answered windows
/// (docs/agents/minecraft-orders.md, *An order can come in two steps*).
/// <list type="bullet">
/// <item><b>Called</b>: they only called her (« syncs ? », a bare tag). Their next message within
/// <see cref="Window"/> is read as said to her, whatever it is. One message only.</item>
/// <item><b>Answered</b>: she just answered them. Within <see cref="Window"/> of her last answer, what
/// they say is heard only when it plainly asks her something (a specific intent), since they may be
/// talking to someone else.</item>
/// </list>
/// </summary>
/// <remarks>
/// In memory only, reset on restart by design. Self-locking like <see cref="ConversationStreak"/>: the
/// clock is passed in so the rules can be checked without waiting. The streak still counts every turn,
/// so a follow-up conversation ends on its fifth message like any other.
/// </remarks>
public sealed class ChatListening
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(60);

    // Only swept once the map is big enough to be worth walking, as ConversationStreak does.
    private const int SweepThreshold = 128;

    private readonly object _lock = new();
    private readonly Dictionary<(ulong Channel, ulong User), Entry> _entries = new();

    private sealed class Entry
    {
        public DateTimeOffset? CalledAt;
        public DateTimeOffset? AnsweredAt;
        public AnswerTopic? Topic;
        public bool Interrupted;
    }

    /// <summary>They called her and nothing else: their next message is for her.</summary>
    public void Called(ulong channelId, ulong userId, DateTimeOffset now) => Update(channelId, userId, now, e => e.CalledAt = now);

    /// <summary>She answered them: what they ask her next is heard without her name.</summary>
    /// <param name="topic">What the answer was about, for « et Luca ? » and « pourquoi ? » (<see cref="FollowOn"/>);
    /// null forgets the last one.</param>
    public void Answered(ulong channelId, ulong userId, DateTimeOffset now, AnswerTopic? topic = null) =>
        Update(channelId, userId, now, e => (e.AnsweredAt, e.Topic, e.Interrupted) = (now, topic, false));

    /// <summary>Someone spoke there: what anyone else asks next may be for them, not for her (<see cref="About"/>).</summary>
    public void Heard(ulong channelId, ulong speakerId)
    {
        lock (_lock)
            foreach (var ((channel, user), entry) in _entries)
                if (channel == channelId && user != speakerId) entry.Interrupted = true;
    }

    /// <summary>
    /// What her last answer to them was about, within <see cref="Window"/>, and whether nobody else has spoken since:
    /// only then is « pourquoi ? » without her name surely for her.
    /// </summary>
    public (AnswerTopic? Topic, bool Alone) About(ulong channelId, ulong userId, DateTimeOffset now)
    {
        lock (_lock)
            return _entries.TryGetValue((channelId, userId), out var entry) && entry.AnsweredAt is { } at && now - at <= Window
                ? (entry.Topic, !entry.Interrupted)
                : (null, false);
    }

    /// <summary>
    /// The same for a message that does name her (« @SYNCS et moi ? »): her last answer to them, else her last one to
    /// anyone there.
    /// </summary>
    public AnswerTopic? Nearest(ulong channelId, ulong userId, DateTimeOffset now)
    {
        lock (_lock)
        {
            bool Fresh(Entry e) => e.AnsweredAt is { } at && now - at <= Window;
            if (_entries.TryGetValue((channelId, userId), out var own) && Fresh(own)) return own.Topic;
            return _entries.Where(e => e.Key.Channel == channelId && Fresh(e.Value)).Select(e => e.Value).MaxBy(e => e.AnsweredAt)?.Topic;
        }
    }

    /// <summary>
    /// Whether this message from them follows a call or an answer of hers, within <see cref="Window"/>.
    /// Takes the call: it covers one message, whatever that message turns out to be.
    /// </summary>
    public (bool Called, bool Answered) Take(ulong channelId, ulong userId, DateTimeOffset now)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue((channelId, userId), out var entry)) return (false, false);
            var called = entry.CalledAt is { } c && now - c <= Window;
            var answered = entry.AnsweredAt is { } a && now - a <= Window;
            entry.CalledAt = null;
            if (!answered) _entries.Remove((channelId, userId));
            return (called, answered);
        }
    }

    private void Update(ulong channelId, ulong userId, DateTimeOffset now, Action<Entry> set)
    {
        lock (_lock)
        {
            Sweep(now);
            if (!_entries.TryGetValue((channelId, userId), out var entry))
            {
                entry = new Entry();
                _entries[(channelId, userId)] = entry;
            }
            set(entry);
        }
    }

    private void Sweep(DateTimeOffset now)
    {
        if (_entries.Count < SweepThreshold) return;
        static DateTimeOffset Latest(Entry e) =>
            (e.CalledAt ?? DateTimeOffset.MinValue) > (e.AnsweredAt ?? DateTimeOffset.MinValue)
                ? e.CalledAt!.Value
                : e.AnsweredAt ?? DateTimeOffset.MinValue;
        _entries.RemoveWhere((_, e) => now - Latest(e) > Window);
    }
}
