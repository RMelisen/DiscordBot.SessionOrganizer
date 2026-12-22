using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>
/// The /arcade games running right now — in memory by design: a restart drops them, their buttons then say so,
/// and since settlement only happens at the end, no cailloux moved. Singleton; owns the one lock every game's
/// state is behind. Only state lives here: the modules and the runners run the games and their timers.
/// </summary>
public sealed class ArcadeTables
{
    private readonly object _lock = new();
    private readonly Dictionary<int, ArcadeGame> _games = new();

    // Counts on from the clock: after a restart, a button left from before never reaches a new game.
    private int _lastId = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 1_000_000_000);

    // Quokka is on alert for a while after a heist: no new one in that server until it's over.
    private readonly CooldownGate<ulong> _heistAlert = new(Heist.Cooldown);

    /// <summary>
    /// Puts <paramref name="game"/> on the table, or gives back the running one of its kind that is in its way
    /// (null: it's open). One per server, unless <paramref name="conflict"/> says what stands in its way instead
    /// (a player's other hand…). The look and the add are one step.
    /// </summary>
    public T? Open<T>(T game, Func<T, bool>? conflict = null) where T : ArcadeGame
    {
        conflict ??= running => running.GuildId == game.GuildId;
        lock (_lock)
        {
            if (_games.Values.OfType<T>().FirstOrDefault(conflict) is { } running) return running;
            game.Id = ++_lastId;
            _games[game.Id] = game;
            return null;
        }
    }

    /// <summary>
    /// The same for a heist, refused too while Quokka is on alert after the last one: nothing is opened then, and
    /// <paramref name="alertUntil"/> says until when.
    /// </summary>
    public HeistGame? OpenHeist(HeistGame heist, out DateTimeOffset? alertUntil)
    {
        lock (_lock)
        {
            alertUntil = _heistAlert.ReadyAt(heist.GuildId);
            return alertUntil is null ? Open(heist) : null;
        }
    }

    /// <summary>A heist that went ahead is over, and Quokka goes on alert. One that never did just <see cref="End"/>s.</summary>
    public void EndHeist(HeistGame heist)
    {
        lock (_lock)
            if (End(heist.Id)) _heistAlert.TryClaim(heist.GuildId);
    }

    /// <summary>The running game behind an id; null when it's over or of another kind.</summary>
    public T? Find<T>(int id) where T : ArcadeGame => With<T, T?>(id, game => game);

    /// <summary>
    /// Runs <paramref name="action"/> on the game under the lock (null when it's over or of another kind), so a
    /// check and the change that follows are one step. It may end the game itself.
    /// </summary>
    public TR With<T, TR>(int id, Func<T?, TR> action) where T : ArcadeGame
    {
        lock (_lock) return action(_games.GetValueOrDefault(id) as T);
    }

    /// <summary>Takes the game off the table; true for the one caller who did (a click and a timer may race to it).</summary>
    public bool End(int id)
    {
        lock (_lock) return _games.Remove(id);
    }

    /// <summary>
    /// Ends the game if it has waited too long for somebody, the look and the end in one step: a move made at the
    /// last second either counts or finds the game over. <c>Running</c> says whether it's still on the table.
    /// </summary>
    public (bool Running, T? Ended) EndIfOverdue<T>(int id, DateTimeOffset now) where T : WaitingGame => With<T, (bool, T?)>(id, game =>
        game is null ? (false, null)
        : game.OverdueAt(now) && End(id) ? (false, game)
        : (true, null));

    public IReadOnlyList<T> All<T>() where T : ArcadeGame
    {
        lock (_lock) return _games.Values.OfType<T>().ToList();
    }
}
