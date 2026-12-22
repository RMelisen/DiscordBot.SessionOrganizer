using Discord;
using Discord.WebSocket;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using static Check;

// 86. The /arcade table: who may open a game while another runs, a challenge and its answer, a wait that runs
// out, Quokka's alert after a heist, her moves on a board; what a duel's card shows at each stage; and the stakes
// of a game between two, on a real SQLite.
public static class ArcadeChecks
{
    private const ulong Here = 1, Elsewhere = 2, Room = 5, Her = 99, Luca = 10, Nora = 11, Sam = 12, Zoe = 13;

    private static void Expect(bool ok, string what)
    {
        if (!ok) Fail("arcade: " + what);
    }

    public static async Task Run()
    {
        OnTheTable();
        BetweenTwo();
        Waiting();
        HeistAlert();
        OnTheBoard();
        DuelCards();
        BoardCards();
        await StakesAsync();
    }

    // One of a kind per server unless the game says otherwise, and gone is gone, whoever asks.
    private static void OnTheTable()
    {
        var tables = new ArcadeTables();
        var bomb = Bomb(Here);
        Expect(tables.Open(bomb) is null && bomb.Id != 0, "a first bomb didn't open");
        Expect(tables.Open(Bomb(Here)) == bomb, "a second bomb isn't sent to the first");
        Expect(tables.Open(Bomb(Elsewhere)) is null, "another server's bomb is refused");
        Expect(tables.Open(Hand(Luca)) is null && tables.Open(Hand(Nora), g => g.PlayerId == Nora) is null, "Nora can't play because Luca does");
        Expect(tables.Open(Hand(Luca), g => g.PlayerId == Luca) is { PlayerId: Luca }, "Luca plays two hands");

        Expect(tables.Find<BombGame>(bomb.Id) == bomb && tables.Find<BlackjackGame>(bomb.Id) is null && tables.Find<BombGame>(999) is null,
            "Find gives the wrong game");
        Expect(tables.End(bomb.Id) && !tables.End(bomb.Id), "a game ends more or less than once");
        Expect(tables.Find<BombGame>(bomb.Id) is null && tables.Open(Bomb(Here)) is null, "an ended game is still in the way");
    }

    // A duel or a board: one at a time per person, her excepted, and a challenge is answered once.
    private static void BetweenTwo()
    {
        foreach (var (a, b, free) in new[] { (Luca, Sam, false), (Sam, Luca, false), (Sam, Nora, false), (Nora, Her, false), (Sam, Zoe, true), (Sam, Her, true) })
        {
            var tables = new ArcadeTables();
            tables.Open(Duel(Luca, Nora));
            var next = Duel(a, b);
            Expect(tables.Open(next, next.SharesAPlayer) is null == free, $"{a} against {b} while {Luca} plays {Nora}: {(free ? "refused" : "opened")}");
        }
        var hers = new ArcadeTables();
        hers.Open(Duel(Luca, Her));
        var second = Duel(Nora, Her);
        Expect(hers.Open(second, second.SharesAPlayer) is null, "she plays one person at a time");
        var board = Board(BoardKind.TicTacToe, Luca, Nora);
        Expect(hers.Open(board, board.SharesAPlayer) is null, "a duel stands in a board's way");

        var duel = Duel(Luca, Nora);
        Expect(!duel.Accepted && duel.Accept() && duel.Accepted && !duel.Accept(), "a challenge isn't accepted exactly once");
        Expect(Duel(Luca, Her).Accepted, "against her there is an answer to wait for");
        Expect(duel.IsPlayer(Luca) && duel.IsPlayer(Nora) && !duel.IsPlayer(Sam) && duel.Other(Luca) == Nora && duel.Other(Nora) == Luca, "who plays whom");
    }

    // Ten minutes to answer, five to play; the look and the end are one step.
    private static void Waiting()
    {
        var tables = new ArcadeTables();
        var duel = Duel(Luca, Nora);
        tables.Open(duel);
        var start = DateTimeOffset.UtcNow;
        Expect(tables.EndIfOverdue<DuelGame>(duel.Id, start.AddMinutes(9)) is (true, null), "a challenge waits less than ten minutes");
        duel.Accept();
        Expect(tables.EndIfOverdue<DuelGame>(duel.Id, start.AddMinutes(4)) is (true, null), "an accepted duel waits less than five minutes");
        var (running, ended) = tables.EndIfOverdue<DuelGame>(duel.Id, start.AddMinutes(6));
        Expect(!running && ended == duel && tables.Find<DuelGame>(duel.Id) is null, "an overdue duel isn't closed");
        Expect(tables.EndIfOverdue<DuelGame>(duel.Id, start.AddMinutes(6)) is (false, null), "a duel is closed twice");

        Expect(!Hand(Luca).OverdueAt(start.AddMinutes(4)) && Hand(Luca).OverdueAt(start.AddMinutes(6)), "a blackjack hand doesn't wait five minutes");
        var board = Board(BoardKind.Connect4, Luca, Nora);
        Expect(!board.OverdueAt(start.AddMinutes(9)) && board.Accept() && board.OverdueAt(start.AddMinutes(6)), "a board waits as long once it started");
    }

    // One heist per server, then six hours of alert; none after one whose card couldn't be posted.
    private static void HeistAlert()
    {
        var tables = new ArcadeTables();
        var heist = Heist(Here);
        Expect(tables.OpenHeist(heist, out var until) is null && until is null && tables.Find<HeistGame>(heist.Id) == heist, "a first heist didn't open");
        Expect(tables.OpenHeist(Heist(Here), out until) == heist && until is null, "a second heist isn't sent to the first");
        tables.EndHeist(heist);
        Expect(tables.OpenHeist(Heist(Here), out until) is null && until is { } at && (at - DateTimeOffset.UtcNow - ProjectSYNCS.Helpers.Heist.Cooldown).Duration() < TimeSpan.FromMinutes(1),
            $"after a heist, the next one is at {until}");
        Expect(tables.All<HeistGame>().Count == 0, "a heist refused by the alert is on the table");
        Expect(tables.OpenHeist(Heist(Elsewhere), out until) is null && until is null, "the alert crosses servers");

        var unposted = new ArcadeTables();
        var lost = Heist(Here);
        unposted.OpenHeist(lost, out _);
        unposted.End(lost.Id);
        Expect(unposted.OpenHeist(Heist(Here), out until) is null && until is null, "a heist nobody saw puts Quokka on alert");
    }

    // The turn passes with each move, a full or won board is over, and she may slip a second piece in once.
    private static void OnTheBoard()
    {
        var game = Board(BoardKind.TicTacToe, Luca, Nora);
        Expect(game.Play(0) && game.Turn == 2 && !game.Play(0) && !game.Play(9) && game.Turn == 2 && game.Moves == 1, "a move that can't be played changes something");
        foreach (var cell in new[] { 3, 1, 4, 2 }) game.Play(cell);
        Expect(game.Result() == 1, $"three in a row gives {game.Result()}");
        var draw = Board(BoardKind.TicTacToe, Luca, Nora);
        foreach (var cell in new[] { 0, 1, 2, 4, 3, 5, 7, 6, 8 }) draw.Play(cell);
        Expect(draw.Result() == 0, $"a full board with no line gives {draw.Result()}");

        foreach (var pending in new[] { true, false })
        {
            var against = Board(BoardKind.Connect4, Luca, Her);
            against.CheatPending = pending;
            var slipped = 0;
            for (var col = 0; against.Result() < 0 && col < 40; col++)
            {
                if (!against.Play(col % Connect4.Cols)) continue;
                if (against.Result() >= 0) break;
                var before = against.Moves;
                var cheated = against.AnswerAsHer(new Random(3));
                Expect(against.Moves - before == (cheated ? 2 : 1) && against.Turn == 1, $"she played {against.Moves - before} pieces, cheating: {cheated}");
                if (cheated) slipped++;
            }
            Expect(pending ? slipped <= 1 : slipped == 0, $"she cheated {slipped} time(s)");
            if (pending && against.Moves >= 8) Expect(slipped == 1, "she forgot to cheat");
        }
    }

    // What the card says at each stage comes from the duel alone; what was played stays secret.
    private static void DuelCards()
    {
        var duel = Duel(Luca, Nora);
        duel.Line = "En garde.";
        duel.Id = 7;
        var (embed, buttons) = ArcadeCards.DuelCard(duel);
        Expect(embed.Description.Contains("En garde.") && embed.Footer?.Text.Contains("10 minutes") == true && !embed.Description.Contains("réfléchit"), "a challenge reads " + embed.Description);
        Expect(Ids(buttons) == "duel:accept:7 duel:decline:7", "a challenge's buttons: " + Ids(buttons));

        duel.Accept();
        duel.Picks[Luca] = DuelMove.Rock;
        (embed, buttons) = ArcadeCards.DuelCard(duel);
        Expect(embed.Description.Contains($"✅ <@{Luca}> a joué") && embed.Description.Contains($"⏳ <@{Nora}> réfléchit") && embed.Footer?.Text.Contains("5 minutes") == true,
            "an accepted duel reads " + embed.Description);
        Expect(!embed.Description.Contains("Pierre") && !embed.Description.Contains("🗿"), "the card tells what was played");
        Expect(Ids(buttons) == "duel:pick:7", "an accepted duel's buttons: " + Ids(buttons));

        (embed, _) = ArcadeCards.DuelCard(Duel(Luca, Her));
        Expect(embed.Footer is null && !embed.Description.Contains("réfléchit"), "against her the card waits for somebody");

        Expect(ArcadeCards.StakesLine(duel, Luca, []) == $"-# <@{Luca}> gagne **36 cailloux** · <@{Nora}> perd **40 cailloux** · l'arbitre garde 4 cailloux.",
            "settled: " + ArcadeCards.StakesLine(duel, Luca, []));
        Expect(ArcadeCards.StakesLine(duel, Luca, [Nora]).Contains($"<@{Nora}> n'a plus la mise") && ArcadeCards.StakesLine(duel, Luca, [Luca, Nora]).Contains($"<@{Luca}> et <@{Nora}> n'ont plus la mise"),
            "nobody could pay: " + ArcadeCards.StakesLine(duel, Luca, [Luca, Nora]));
        var hers = Board(BoardKind.TicTacToe, Luca, Her);
        Expect(ArcadeCards.StakesLine(hers, Luca, []) == $"-# <@{Luca}> gagne **36 cailloux**." && ArcadeCards.StakesLine(hers, Her, []) == $"-# <@{Luca}> perd **40 cailloux**.",
            "against her: " + ArcadeCards.StakesLine(hers, Her, []));
        Expect(ArcadeCards.StakesLine(Board(BoardKind.TicTacToe, Luca, Nora, stake: 0), Luca, []) == "", "a free game talks of money");
    }

    // The buttons follow the stage: an answer, then the moves, then nothing left to press.
    private static void BoardCards()
    {
        var game = Board(BoardKind.TicTacToe, Luca, Nora);
        game.Id = 8;
        Expect(Ids(PartyCards.BoardCard(game).Buttons) == "board:accept:8 board:decline:8", "a board to accept: " + Ids(PartyCards.BoardCard(game).Buttons));
        Expect(Ids(PartyCards.BoardCard(game, "Refusé.").Buttons) == "", "a refused board can be played");
        game.Accept();
        Expect(Ids(PartyCards.BoardCard(game).Buttons).Split(' ').Length == 10, "a board has nine cells and « Abandonner »: " + Ids(PartyCards.BoardCard(game).Buttons));
        var over = PartyCards.BoardCard(game, "Gagné.");
        Expect(over.Embed.Description.Contains("Gagné.") && Buttons(over.Buttons).Count == 9 && Buttons(over.Buttons).All(b => b.IsDisabled), "an ended board can still be played");
    }

    // The loser's stake goes to the winner, less the referee's share; nobody pays when somebody can't.
    private static async Task StakesAsync()
    {
        await using var bank = new Bank();
        await bank.GiveAsync((Luca, 100), (Nora, 100), (Sam, 5));

        var broke = await bank.Arcade.SettleBetweenAsync(Duel(Luca, Nora), Luca);
        Expect(broke.Count == 0 && await bank.HasAsync((Luca, 136), (Nora, 60)), "a won duel moves the wrong stakes");
        broke = await bank.Arcade.SettleBetweenAsync(Duel(Luca, Sam), Luca);
        Expect(broke.SequenceEqual(new[] { Sam }) && await bank.HasAsync((Luca, 136), (Sam, 5)), "somebody can't pay, and somebody pays");
        await bank.Arcade.SettleBetweenAsync(Duel(Luca, Her), Her);
        Expect(await bank.HasAsync((Luca, 96), (Her, 0)), "losing against her");
        await bank.Arcade.SettleBetweenAsync(Board(BoardKind.Connect4, Luca, Her), Luca);
        Expect(await bank.HasAsync((Luca, 132), (Her, 0)), "winning against her");
        await bank.Arcade.SettleBetweenAsync(Board(BoardKind.TicTacToe, Nora, Luca, stake: 0), Nora);
        Expect(await bank.HasAsync((Luca, 132), (Nora, 60)), "a free game moves cailloux");
        await bank.Arcade.RewardAsync(Bomb(Here), Sam, 15);
        Expect(await bank.HasAsync((Sam, 20)), "a prize isn't paid");

        // Each settled win counts for the badge, for a person: not a cancelled one, not hers.
        var wins = await bank.WinsAsync(expected: 3);
        Expect(wins.GetValueOrDefault(Luca) == 2 && wins.GetValueOrDefault(Nora) == 1 && !wins.ContainsKey(Her) && !wins.ContainsKey(Sam),
            "wins counted: " + string.Join(", ", wins.Select(w => $"{w.Key} ×{w.Value}")));
    }

    // Wallets in a shared in-memory database: the badges are counted in the background, on their own connection.
    private sealed class Bank : IAsyncDisposable
    {
        private const string Source = "DataSource=arcade-checks;Mode=Memory;Cache=Shared";
        private readonly SqliteConnection _open = new(Source);
        private readonly DiscordSocketClient _client = new();

        public Bank()
        {
            _open.Open();
            using (var db = New()) db.Database.EnsureCreated();
            var services = new ServiceCollection().AddTransient(_ => New()).AddTransient<ArcadeService>().AddTransient<MemberBadgeService>().BuildServiceProvider();
            Arcade = new ArcadeRunner(new ArcadeTables(), services, _client, new ResponsePicker(), NullLogger<ArcadeRunner>.Instance,
                new BadgeAwarder(services, _client, NullLogger<BadgeAwarder>.Instance));
        }

        public ArcadeRunner Arcade { get; }

        private static AppDbContext New() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(Source).Options);

        public async Task GiveAsync(params (ulong User, long Balance)[] wallets)
        {
            await using var db = New();
            db.PebbleWallets.AddRange(wallets.Select(w => new PebbleWallet { GuildId = Here, UserId = w.User, Balance = w.Balance }));
            await db.SaveChangesAsync();
        }

        public async Task<bool> HasAsync(params (ulong User, long Balance)[] wallets)
        {
            await using var db = New();
            var now = await db.PebbleWallets.AsNoTracking().Where(w => w.GuildId == Here).ToDictionaryAsync(w => w.UserId, w => w.Balance);
            return wallets.All(w => now.GetValueOrDefault(w.User) == w.Balance);
        }

        public async Task<Dictionary<ulong, long>> WinsAsync(int expected)
        {
            for (var tries = 0; ; tries++)
            {
                await using var db = New();
                var wins = await db.MemberBadges.AsNoTracking().Where(b => b.Key == MemberBadges.Keys.Arcade).ToDictionaryAsync(b => b.UserId, b => b.Count);
                if (wins.Values.Sum() >= expected || tries == 100) return wins;
                await Task.Delay(30);
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _client.DisposeAsync();
            await _open.DisposeAsync();
        }
    }

    // ---- The games ------------------------------------------------------------

    private static BombGame Bomb(ulong guild) => new() { GuildId = guild, ChannelId = Room, OrganizerId = Luca, LobbyEndsAt = DateTimeOffset.UtcNow };

    private static HeistGame Heist(ulong guild) => new() { GuildId = guild, ChannelId = Room, OrganizerId = Luca, LobbyEndsAt = DateTimeOffset.UtcNow };

    private static BlackjackGame Hand(ulong player) => new() { GuildId = Here, ChannelId = Room, PlayerId = player, Stake = 10 };

    private static DuelGame Duel(ulong challenger, ulong opponent) => new()
    {
        GuildId = Here, ChannelId = Room, ChallengerId = challenger, OpponentId = opponent, AgainstHer = opponent == Her, Stake = 40,
    };

    private static BoardGame Board(BoardKind kind, ulong challenger, ulong opponent, long stake = 40) => new()
    {
        GuildId = Here, ChannelId = Room, Kind = kind, ChallengerId = challenger, OpponentId = opponent, AgainstHer = opponent == Her, Stake = stake,
        Board = kind == BoardKind.Connect4 ? Connect4.NewBoard() : TicTacToe.NewBoard(),
    };

    private static List<ButtonComponent> Buttons(MessageComponent components) =>
        components.Components.OfType<ActionRowComponent>().SelectMany(r => r.Components).OfType<ButtonComponent>().ToList();

    private static string Ids(MessageComponent components) => string.Join(" ", Buttons(components).Where(b => !b.IsDisabled).Select(b => b.CustomId));
}
