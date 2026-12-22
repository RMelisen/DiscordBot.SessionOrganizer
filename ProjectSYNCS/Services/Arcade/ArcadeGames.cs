using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The state of each running /arcade game, held by ArcadeTables. Mutable: touch it only inside ArcadeTables.With
// (one lock for all of them: they are small and change a click at a time). Once a game is off the table nothing
// changes it any more, and whoever ended it reads it freely.

// ---- What they share ------------------------------------------------------------------------------

/// <summary>Any game: where its card is, and what she says on it.</summary>
public abstract class ArcadeGame
{
    public int Id { get; set; }
    public required ulong GuildId { get; init; }
    public required ulong ChannelId { get; init; }
    public ulong MessageId { get; set; }

    // Her line for the current stage, kept so every redraw of the card says the same thing.
    public string Line { get; set; } = string.Empty;

    /// <summary>The last move ended it: whoever made that move takes it off the table, and settles it.</summary>
    public virtual bool Over => false;
}

/// <summary>A game people join until it starts: at <see cref="LobbyEndsAt"/>, or when its organizer says so.</summary>
public abstract class LobbyGame : ArcadeGame
{
    public required ulong OrganizerId { get; init; }
    public required DateTimeOffset LobbyEndsAt { get; init; }
}

/// <summary>A game that waits for somebody to play, and closes when nobody does (<see cref="ArcadeRunner.Watch"/>).</summary>
public abstract class WaitingGame : ArcadeGame
{
    /// <summary>How long a player may think, whatever the game.</summary>
    public static readonly TimeSpan MoveWindow = TimeSpan.FromMinutes(5);

    private DateTimeOffset _since = DateTimeOffset.UtcNow;

    /// <summary>How long it waits at this stage.</summary>
    protected virtual TimeSpan Patience => MoveWindow;

    /// <summary>Somebody played, or is about to (a form just opened): the wait starts over.</summary>
    public void Touch() => _since = DateTimeOffset.UtcNow;

    public bool OverdueAt(DateTimeOffset now) => now - _since > Patience;
}

/// <summary>
/// A game between two people, for a stake each that may be zero: a duel, a board. The opponent can be her: then
/// there's no answer to wait for, and the game starts accepted.
/// </summary>
public abstract class TwoPlayerGame : WaitingGame
{
    /// <summary>How long a challenge waits for its answer.</summary>
    public static readonly TimeSpan AcceptWindow = TimeSpan.FromMinutes(10);

    private bool _accepted;

    public required ulong ChallengerId { get; init; }
    public required ulong OpponentId { get; init; }
    public required bool AgainstHer { get; init; }
    public required long Stake { get; init; }

    public bool Accepted => AgainstHer || _accepted;

    protected override TimeSpan Patience => Accepted ? MoveWindow : AcceptWindow;

    /// <summary>The opponent says yes; false when the game had already begun.</summary>
    public bool Accept()
    {
        if (Accepted) return false;
        _accepted = true;
        Touch();
        return true;
    }

    public bool IsPlayer(ulong userId) => userId == ChallengerId || userId == OpponentId;

    public ulong Other(ulong userId) => userId == ChallengerId ? OpponentId : ChallengerId;

    /// <summary>One at a time per person, her excepted: anyone may play her while others do.</summary>
    public bool SharesAPlayer(TwoPlayerGame running) =>
        running.IsPlayer(ChallengerId) || (!AgainstHer && running.IsPlayer(OpponentId));
}

// ---- Between two ----------------------------------------------------------------------------------

/// <summary>What a move does to a duel (<see cref="DuelGame.Pick"/>).</summary>
public enum DuelStep
{
    NotPlaying,
    StaleRound,
    AlreadyPicked,
    // One has played, the other hasn't yet.
    Waiting,
    // The same move twice: a new round has begun.
    Tie,
    // The same, on the last round: nobody wins.
    Draw,
    Resolved,
}

public sealed class DuelGame : TwoPlayerGame
{
    public int Round { get; private set; } = 1;
    public Dictionary<ulong, DuelMove> Picks { get; } = new();

    // The moves of the last tied round, shown on the card.
    public (DuelMove A, DuelMove B)? LastTie { get; private set; }

    // Every step reposts the card at the bottom of the channel (ArcadeRunner.ShowDuelAsync): one repost at a
    // time, or two quick clicks could delete the newer card and keep the older.
    public SemaphoreSlim CardGate { get; } = new(1, 1);

    // A tie clears the picks, unless it was the last round's.
    public override bool Over => Picks.Count == 2;

    /// <summary>
    /// A player's move for <paramref name="round"/>. The move and « have both played? » are one step, so exactly
    /// one click resolves a round.
    /// </summary>
    public DuelStep Pick(ulong player, int round, DuelMove move)
    {
        if (!Accepted || !IsPlayer(player)) return DuelStep.NotPlaying;
        if (round != Round) return DuelStep.StaleRound;
        if (!Picks.TryAdd(player, move)) return DuelStep.AlreadyPicked;
        // She « picks » now. Having seen yours. She won't say so.
        if (AgainstHer) Picks[OpponentId] = Duel.CounterTo(move);
        if (Picks.Count < 2) return DuelStep.Waiting;

        var (a, b) = (Picks[ChallengerId], Picks[OpponentId]);
        if (Duel.Compare(a, b) != 0) return DuelStep.Resolved;
        LastTie = (a, b);
        if (Round >= Duel.MaxRounds) return DuelStep.Draw;
        Round++;
        Picks.Clear();
        Touch();
        return DuelStep.Tie;
    }
}

/// <summary>Puissance 4 or morpion. The challenger is turn 1, the opponent turn 2.</summary>
public sealed class BoardGame : TwoPlayerGame
{
    public required BoardKind Kind { get; init; }
    public required int[] Board { get; init; }
    public int Turn { get; private set; } = 1;
    public int Moves { get; private set; }

    // Puissance 4 against her: one game in five, she drops two pieces once. She won't mention it.
    public bool CheatPending { get; set; }

    // 0, or the turn of whoever wins because the other left.
    private int _leftTo;

    public override bool Over => Result() >= 0;

    public ulong PlayerFor(int turn) => turn == 1 ? ChallengerId : OpponentId;

    /// <summary>Whose turn it is plays there, and the turn passes; false when that move isn't possible.</summary>
    public bool Play(int move)
    {
        if (Kind == BoardKind.Connect4)
        {
            if (Connect4.Drop(Board, move, Turn) < 0) return false;
        }
        else
        {
            if (move is < 0 or > 8 || Board[move] != 0) return false;
            Board[move] = Turn;
        }
        Moves++;
        Turn = 3 - Turn;
        Touch();
        return true;
    }

    /// <summary>This player gives up, or ran out of time: the other wins.</summary>
    public void Leave(ulong player) => _leftTo = player == ChallengerId ? 2 : 1;

    /// <summary>−1 while it goes on, 0 for a draw, else the winner's turn.</summary>
    public int Result()
    {
        if (_leftTo != 0) return _leftTo;
        var (winner, full) = Kind == BoardKind.Connect4
            ? (Connect4.Winner(Board), Connect4.Full(Board))
            : (TicTacToe.Winner(Board), TicTacToe.Full(Board));
        return winner != 0 ? winner : full ? 0 : -1;
    }

    /// <summary>Her move; true when she slipped a second piece in. Nobody saw anything.</summary>
    public bool AnswerAsHer(Random rng)
    {
        PlayBest(rng);
        if (!CheatPending || Moves < 6 || Over) return false;
        CheatPending = false;
        Turn = 2;
        PlayBest(rng);
        return true;
    }

    private void PlayBest(Random rng) =>
        Play(Kind == BoardKind.Connect4 ? Connect4.BestMove(Board, 2, rng) : TicTacToe.BestMove(Board, 2, rng));
}

// ---- Alone against her ----------------------------------------------------------------------------

public sealed class BlackjackGame : WaitingGame
{
    public required ulong PlayerId { get; init; }
    public long Stake { get; set; }
    public List<Card> Player { get; } = new();
    public List<Card> Dealer { get; } = new();
    public bool Doubled { get; private set; }

    private bool _stands;
    public override bool Over => _stands || Doubled || Blackjack.Total(Player) >= 21;

    /// <summary>Two cards each. A natural ends the hand there.</summary>
    public void Deal(Random rng)
    {
        Player.AddRange([Blackjack.Draw(rng), Blackjack.Draw(rng)]);
        Dealer.AddRange([Blackjack.Draw(rng), Blackjack.Draw(rng)]);
    }

    /// <summary>One more card.</summary>
    public void Hit(Random rng)
    {
        Player.Add(Blackjack.Draw(rng));
        Touch();
    }

    public void Stand() => _stands = true;

    /// <summary>Only on the two cards dealt.</summary>
    public bool CanDouble => Player.Count == 2 && !Doubled;

    /// <summary>The stake doubled, for one last card.</summary>
    public void Double(Random rng)
    {
        Doubled = true;
        Stake *= 2;
        Hit(rng);
    }
}

// /arcade guess. The number stays here, never in a custom-id.
public sealed class GuessGame : WaitingGame
{
    public required ulong PlayerId { get; init; }
    public long Stake { get; init; }
    public int Secret { get; init; }
    public List<(int Guess, NumberGuess.Hint Hint)> Guesses { get; } = new();

    public int TriesLeft => NumberGuess.Tries - Guesses.Count;
    public bool Won => Guesses.Count > 0 && Guesses[^1].Hint == NumberGuess.Hint.Correct;
    public override bool Over => Won || TriesLeft <= 0;

    public NumberGuess.Hint Guess(int n)
    {
        if (Over) throw new InvalidOperationException("This game is over.");
        var hint = NumberGuess.Judge(n, Secret);
        Guesses.Add((n, hint));
        Touch();
        return hint;
    }
}

// ---- Together -------------------------------------------------------------------------------------

public sealed class HeistGame : LobbyGame
{
    public List<ulong> Crew { get; } = new();

    // Set once, by whoever launches it: the timer or the organizer's button.
    public bool Launched { get; set; }
}

public sealed class BombGame : LobbyGame
{
    // Nobody joins or leaves once it's lit.
    public List<ulong> Players { get; } = new();
    public bool Lit { get; set; }
    public ulong Holder { get; set; }
    public int Passes { get; set; }
}

public enum CrashPhase { Lobby, Flying }

public sealed class CrashGame : LobbyGame
{
    public required double CrashPoint { get; init; }
    public Dictionary<ulong, long> Bets { get; } = new();
    public Dictionary<ulong, double> CashedOut { get; } = new();
    public CrashPhase Phase { get; set; }
    public DateTimeOffset LaunchedAt { get; set; }

    /// <summary>Out, at the multiplier of this very instant. Null when it's too late, or not theirs to cash.</summary>
    public (double Multiplier, long Payout)? CashOut(ulong user)
    {
        if (Phase != CrashPhase.Flying || !Bets.TryGetValue(user, out var stake) || CashedOut.ContainsKey(user)) return null;
        var now = Crash.MultiplierAt(DateTimeOffset.UtcNow - LaunchedAt);
        if (now >= CrashPoint) return null;
        CashedOut[user] = now;
        return (now, Crash.Payout(stake, now));
    }
}

public sealed record RaceRunner(string Name, ulong OwnerId, int Strength);

public sealed class RaceGame : ArcadeGame
{
    public required DateTimeOffset StartsAt { get; init; }
    public required IReadOnlyList<RaceRunner> Runners { get; init; }

    // No bet gets in once it has started.
    public Dictionary<ulong, (int Runner, long Stake)> Bets { get; } = new();
    public bool Started { get; set; }
}

public sealed class QuoteRound : ArcadeGame
{
    public required ulong AuthorId { get; init; }
    public required string Content { get; init; }
    public required DateTimeOffset WrittenAt { get; init; }
    public required string SourceLink { get; init; }
    public required IReadOnlyList<(ulong Id, string Name)> Choices { get; init; }

    // Who has had their one guess, and who found it (0: nobody yet).
    public HashSet<ulong> Guessed { get; } = new();
    public ulong FoundBy { get; set; }

    public override bool Over => FoundBy != 0;
}

public sealed class TemperatureRound : ArcadeGame
{
    public required DateTimeOffset EndsAt { get; init; }
    public Dictionary<ulong, double> Guesses { get; } = new();
}

public sealed class QuokkaVisit : ArcadeGame
{
    public required long Reward { get; init; }
}
