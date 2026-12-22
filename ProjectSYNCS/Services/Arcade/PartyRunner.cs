using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>
/// Runs the other /arcade games past the click that started them: lobbies that close, races and rockets that
/// move, fuses that burn, rounds that time out. Timers, cards and settlements go through <see cref="ArcadeRunner"/>;
/// like it, no state of its own, and every ending claimed first (<see cref="ArcadeTables.End"/>). A « Finish »
/// settles an ended game and gives its last card: its caller has claimed the end.
/// </summary>
public sealed class PartyRunner
{
    private static readonly TimeSpan RaceFrame = TimeSpan.FromSeconds(3);

    private readonly ArcadeTables _tables;
    private readonly ArcadeRunner _arcade;
    private readonly ResponsePicker _picker;
    private readonly BadgeAwarder _badges;

    public PartyRunner(ArcadeTables tables, ArcadeRunner arcade, ResponsePicker picker, BadgeAwarder badges)
    {
        _tables = tables;
        _arcade = arcade;
        _picker = picker;
        _badges = badges;
    }

    // Whoever came out ahead, once the settlement is saved.
    private void CountWins(ArcadeGame game, IEnumerable<ulong> winners)
    {
        foreach (var winner in winners) _badges.Increment(game.GuildId, winner, MemberBadges.Keys.Arcade);
    }

    // ---- Race -------------------------------------------------------------------------------------

    public void ScheduleRace(RaceGame race) => _arcade.Run($"run race {race.Id}", () => RunRaceAsync(race), race.StartsAt);

    private async Task RunRaceAsync(RaceGame race)
    {
        // From here no bet gets in: a late click is told the race has started.
        var starts = _tables.With<RaceGame, bool>(race.Id, r =>
        {
            if (r is null || r.Started) return false;
            r.Started = true;
            return true;
        });
        if (!starts) return;

        try
        {
            var frames = Race.Simulate(race.Runners.Select(x => x.Strength).ToList(), Random.Shared);
            await _arcade.EditAsync(race, PartyCards.RaceFrame(race, new double[race.Runners.Count], _picker.Pick(BotResponses.RaceStartLines)));
            foreach (var frame in frames[..^1])
            {
                await Task.Delay(RaceFrame);
                var leader = Array.IndexOf(frame, frame.Max());
                await _arcade.EditAsync(race, PartyCards.RaceFrame(race, frame, _picker.Format(BotResponses.RaceLeadLines, race.Runners[leader].Name)));
            }
            await Task.Delay(RaceFrame);

            var winner = Race.Winner(frames);
            var champion = race.Runners[winner];
            var bonusTo = champion.OwnerId;
            var paysBonus = bonusTo != 0 && bonusTo != _arcade.BotId;
            var stakes = race.Bets.Select(b => (b.Key, b.Value.Stake)).ToList();
            if (paysBonus && !race.Bets.ContainsKey(bonusTo)) stakes.Add((bonusTo, 0));

            var settled = await _arcade.SettleAsync(race, stakes, payers =>
            {
                var paying = race.Bets.Where(b => payers.Contains(b.Key)).ToDictionary(b => b.Key, b => b.Value);
                var nets = Race.Nets(paying, winner);
                if (paysBonus && payers.Contains(bonusTo)) nets[bonusTo] = nets.GetValueOrDefault(bonusTo) + Race.OwnerBonus;
                return nets;
            });

            // Bettors who came out ahead (not the owner's bonus alone).
            var ahead = settled.Nets.Where(n => race.Bets.ContainsKey(n.Key) && n.Value > 0).ToList();
            CountWins(race, ahead.Select(n => n.Key));
            var result = _picker.Format(BotResponses.RaceWinLines, champion.Name, $"<@{champion.OwnerId}>") + "\n\n" +
                         (ahead.Count > 0
                             ? "**Gagnants** : " + string.Join(" · ", ahead.Select(n => $"<@{n.Key}> +{PebbleEconomy.Cailloux(n.Value)}"))
                             : "-# Personne n'avait parié sur le vainqueur. La cagnotte reste chez moi.") +
                         (paysBonus ? $"\n-# <@{champion.OwnerId}> reçoit {PebbleEconomy.Cailloux(Race.OwnerBonus)} pour son champion." : "");
            await _arcade.EditAsync(race, PartyCards.RaceFrame(race, frames[^1], result, finished: true, winner: winner));

            var ping = race.Bets.Keys.Append(champion.OwnerId).Where(u => u != _arcade.BotId).Distinct().ToList();
            await _arcade.PostAsync(race, $"🏁 {champion.Name} gagne la course ! {FrenchText.Mentions(ping)}", ping);
        }
        finally
        {
            _tables.End(race.Id);
        }
    }

    // ---- Crash ------------------------------------------------------------------------------------

    public void ScheduleCrash(CrashGame crash) => _arcade.Run($"fly rocket {crash.Id}", () => FlyAsync(crash), crash.LobbyEndsAt);

    public void LaunchCrashNow(CrashGame crash) => _arcade.Run($"fly rocket {crash.Id}", () => FlyAsync(crash));

    private async Task FlyAsync(CrashGame crash)
    {
        // The timer and the button race: one of them launches it. From here no bet gets in.
        var launched = _tables.With<CrashGame, bool>(crash.Id, c =>
        {
            if (c is null || c.Phase != CrashPhase.Lobby) return false;
            c.Phase = CrashPhase.Flying;
            c.LaunchedAt = DateTimeOffset.UtcNow;
            return true;
        });
        if (!launched) return;
        if (crash.Bets.Count == 0)
        {
            if (_tables.End(crash.Id)) await _arcade.EditAsync(crash, PartyCards.CrashBoom(crash, _picker.Pick(BotResponses.CrashEmptyLines)));
            return;
        }

        while (true)
        {
            var m = Crash.MultiplierAt(DateTimeOffset.UtcNow - crash.LaunchedAt);
            var everyoneOut = _tables.With<CrashGame, bool>(crash.Id, c => c is not null && c.Bets.Keys.All(c.CashedOut.ContainsKey));
            if (m >= crash.CrashPoint || everyoneOut) break;
            await _arcade.RedrawAsync(crash, c => PartyCards.CrashFlight(c, m));
            await Task.Delay(Crash.Frame);
        }

        if (!_tables.End(crash.Id)) return;
        var settled = await _arcade.SettleAsync(crash, crash.Bets.Select(b => (b.Key, b.Value)).ToList(), payers => payers.ToDictionary(p => p, p =>
            crash.CashedOut.TryGetValue(p, out var mult) ? Crash.Payout(crash.Bets[p], mult) - crash.Bets[p] : -crash.Bets[p]));
        CountWins(crash, settled.Nets.Where(n => n.Value > 0).Select(n => n.Key));   // cashed out ahead of the crash

        await _arcade.EditAsync(crash, PartyCards.CrashBoom(crash, crash.CrashPoint <= 1
            ? _picker.Pick(BotResponses.CrashGroundedLines)
            : _picker.Format(BotResponses.CrashBoomLines, $"×{crash.CrashPoint:0.00}")));
    }

    // ---- Blackjack --------------------------------------------------------------------------------

    /// <summary>A hand left idle is played as it stands.</summary>
    public void WatchBlackjack(BlackjackGame game) => _arcade.Watch(game, async g => await _arcade.EditAsync(g, await FinishBlackjackAsync(g)));

    /// <summary>She plays her hand (unless the player bust), and the stake follows.</summary>
    public async Task<(Embed Embed, MessageComponent Buttons)> FinishBlackjackAsync(BlackjackGame g)
    {
        var bust = Blackjack.Total(g.Player) > 21;
        if (!bust) Blackjack.PlayDealer(g.Dealer, Random.Shared);
        var outcome = Blackjack.Judge(g.Player, g.Dealer);
        var net = Blackjack.Net(outcome, g.Stake);
        var settled = await _arcade.SettleAsync(g, new[] { g.PlayerId }, g.Stake, p => p.ToDictionary(x => x, _ => net));
        // A natural or a win, settled (a torn-up hand settles nothing and counts for nothing).
        if (settled.Payers.Count > 0 && outcome is Blackjack.Outcome.Natural or Blackjack.Outcome.Win) CountWins(g, settled.Payers);

        var pool = outcome switch
        {
            Blackjack.Outcome.Natural => BotResponses.BlackjackNaturalLines,
            Blackjack.Outcome.Win => BotResponses.BlackjackWinLines,
            Blackjack.Outcome.Push => BotResponses.BlackjackPushLines,
            _ => bust ? BotResponses.BlackjackBustLines : BotResponses.BlackjackLoseLines,
        };
        return PartyCards.BlackjackCard(g, $"{_picker.Format(pool, $"<@{g.PlayerId}>")}\n{SoloStakesLine(g.PlayerId, net, settled)}");
    }

    // What a game alone against her moved.
    private static string SoloStakesLine(ulong player, long net, ArcadeSettlement settled) =>
        settled.Payers.Count == 0 ? "-# Plus de quoi payer la mise : rien ne bouge."
        : net > 0 ? $"-# <@{player}> gagne **{PebbleEconomy.Cailloux(net)}**."
        : net < 0 ? $"-# <@{player}> perd **{PebbleEconomy.Cailloux(-net)}**."
        : "-# La mise est rendue.";

    // ---- Guess (plus ou moins) --------------------------------------------------------------------

    /// <summary>Left idle, the game is lost: the stake is gone, the number shown.</summary>
    public void WatchGuess(GuessGame game) => _arcade.Watch(game, async g => await _arcade.EditAsync(g, await FinishGuessAsync(g)));

    /// <summary>Only a win that gains cailloux feeds the arcade badge (NumberGuess.CountsForBadge).</summary>
    public async Task<(Embed Embed, MessageComponent Buttons)> FinishGuessAsync(GuessGame g)
    {
        var net = NumberGuess.Net(g.Won, g.Stake);
        var settled = await _arcade.SettleAsync(g, new[] { g.PlayerId }, g.Stake, p => p.ToDictionary(x => x, _ => net));
        if (NumberGuess.CountsForBadge(g.Won, g.Stake)) CountWins(g, settled.Payers);

        var line = _picker.Format(g.Won ? BotResponses.GuessWinLines : BotResponses.GuessLoseLines, $"<@{g.PlayerId}>");
        return PartyCards.GuessCard(g, g.Stake == 0 ? line : $"{line}\n{SoloStakesLine(g.PlayerId, net, settled)}");
    }

    // ---- Bomb -------------------------------------------------------------------------------------

    public void ScheduleBomb(BombGame bomb) => _arcade.Run($"light bomb {bomb.Id}", () => LightAsync(bomb), bomb.LobbyEndsAt);

    public void LightNow(BombGame bomb) => _arcade.Run($"light bomb {bomb.Id}", () => LightAsync(bomb));

    private async Task LightAsync(BombGame bomb)
    {
        // The timer and the button race: one of them lights it. From here nobody joins or leaves.
        var (lit, alone) = _tables.With<BombGame, (bool, bool)>(bomb.Id, b =>
        {
            if (b is null || b.Lit) return (false, false);
            if (b.Players.Count < Bomb.MinPlayers) return (false, _tables.End(b.Id));
            b.Lit = true;
            b.Holder = b.Players[Random.Shared.Next(b.Players.Count)];
            b.Line = _picker.Pick(BotResponses.BombLitLines);
            return (true, false);
        });
        if (alone) await _arcade.EditAsync(bomb, PartyCards.BombOver(_picker.Pick(BotResponses.BombCancelLines), "-# Personne ne paie.", exploded: false));
        if (!lit) return;

        await _arcade.RedrawAsync(bomb, PartyCards.BombLive);
        await _arcade.PostAsync(bomb, $"💣 La mèche est allumée ! {FrenchText.Mentions(bomb.Players)}", bomb.Players);

        await Task.Delay(Bomb.Fuse(Random.Shared));
        if (!_tables.End(bomb.Id)) return;

        var loser = bomb.Holder;
        var settled = await _arcade.SettleAsync(bomb, bomb.Players, Bomb.Stake, payers =>
            payers.Contains(loser) ? Bomb.Nets(payers, loser) : new Dictionary<ulong, long>());
        var paid = settled.Payers.Contains(loser);
        if (paid) CountWins(bomb, settled.Payers.Where(p => p != loser));   // everyone who paid in and did not hold the bomb
        var details = paid
            ? $"-# <@{loser}> perd **{PebbleEconomy.Cailloux(Bomb.Stake)}** · les autres gagnent " +
              $"**{PebbleEconomy.Cailloux(Bomb.Nets(settled.Payers, loser).Values.Max())}** chacun."
            : "-# Celui ou celle qui tenait la bombe n'avait plus de quoi payer. Personne ne paie.";
        await _arcade.EditAsync(bomb, PartyCards.BombOver(_picker.Format(BotResponses.BombBoomLines, $"<@{loser}>"), details, exploded: true));
    }

    // ---- Quote ------------------------------------------------------------------------------------

    public void ScheduleQuote(QuoteRound quote) => _arcade.Run($"close quote {quote.Id}", async () =>
    {
        if (_tables.End(quote.Id))
            await _arcade.EditAsync(quote, PartyCards.QuoteCard(quote, _picker.Format(BotResponses.QuoteTimeoutLines, $"<@{quote.AuthorId}>")));
    }, DateTimeOffset.UtcNow + QuoteRules.Window);

    public async Task<(Embed Embed, MessageComponent Buttons)> FinishQuoteAsync(QuoteRound q)
    {
        await _arcade.RewardAsync(q, q.FoundBy, QuoteRules.Reward);
        CountWins(q, [q.FoundBy]);
        return PartyCards.QuoteCard(q, _picker.Format(BotResponses.QuoteWinLines, $"<@{q.FoundBy}>", $"<@{q.AuthorId}>") +
                                       $"\n-# +{PebbleEconomy.Cailloux(QuoteRules.Reward)} pour <@{q.FoundBy}>.");
    }

    // ---- Temperature ------------------------------------------------------------------------------

    public void ScheduleTemperature(TemperatureRound round) => _arcade.Run($"read temperature {round.Id}", () => ReadTemperatureAsync(round), round.EndsAt);

    private async Task ReadTemperatureAsync(TemperatureRound round)
    {
        if (!_tables.End(round.Id)) return;

        var guesses = round.Guesses;
        if (PiHardware.TryReadCpuMilliCelsius() is not { } milli || guesses.Count < TemperatureRules.MinPlayers)
        {
            await _arcade.EditAsync(round, PartyCards.TemperatureResult(round, _picker.Pick(BotResponses.TempCancelLines) + "\n-# Personne ne paie.", null, []));
            return;
        }

        var actual = Math.Round(milli / 1000.0, 1);
        List<ulong> winners = new();
        var settled = await _arcade.SettleAsync(round, guesses.Keys, TemperatureRules.Stake, payers =>
        {
            var paying = guesses.Where(g => payers.Contains(g.Key)).ToDictionary(g => g.Key, g => g.Value);
            return paying.Count == 0 ? new Dictionary<ulong, long>() : TemperatureRules.Nets(paying, actual, out winners);
        });
        CountWins(round, winners.Where(settled.Payers.Contains));
        var line = _picker.Format(BotResponses.TempWinLines, $"{actual:0.#} °C", FrenchText.Mentions(winners));
        await _arcade.EditAsync(round, PartyCards.TemperatureResult(round, line, actual, winners));
        await _arcade.PostAsync(round, $"🌡️ {actual:0.#} °C. {FrenchText.Mentions(guesses.Keys)}", guesses.Keys);
    }

    // ---- Boards -----------------------------------------------------------------------------------

    /// <summary>A challenge nobody answers expires; once accepted, whoever leaves the other waiting loses.</summary>
    public void WatchBoard(BoardGame game) => _arcade.Watch(game, async g =>
    {
        if (!g.Accepted)
        {
            await _arcade.EditAsync(g, PartyCards.BoardCard(g, _picker.Pick(BotResponses.BoardExpiredLines)));
            return;
        }
        var late = g.PlayerFor(g.Turn);
        g.Leave(late);
        await _arcade.EditAsync(g, await FinishBoardAsync(g, _picker.Format(BotResponses.BoardTimeoutLines, $"<@{late}>")));
    });

    /// <summary><paramref name="reason"/> opens her line, when the board alone doesn't say why it's over.</summary>
    public async Task<(Embed Embed, MessageComponent Buttons)> FinishBoardAsync(BoardGame g, string? reason = null)
    {
        var winnerTurn = g.Result();
        var line = (winnerTurn, g.AgainstHer) switch
        {
            (0, true) => _picker.Format(BotResponses.BoardHerDrawLines, $"<@{g.ChallengerId}>"),
            (0, _) => _picker.Pick(BotResponses.BoardDrawLines),
            (2, true) => _picker.Format(BotResponses.BoardHerWinLines, $"<@{g.ChallengerId}>"),
            (_, true) => _picker.Format(BotResponses.BoardBeatHerLines, $"<@{g.ChallengerId}>"),
            _ => _picker.Format(BotResponses.BoardWinLines, $"<@{g.PlayerFor(winnerTurn)}>", $"<@{g.PlayerFor(3 - winnerTurn)}>"),
        };
        var stakes = "";
        if (winnerTurn != 0)
        {
            var winner = g.PlayerFor(winnerTurn);
            stakes = ArcadeCards.StakesLine(g, winner, await _arcade.SettleBetweenAsync(g, winner));
        }
        return PartyCards.BoardCard(g, string.Join('\n', new[] { reason, line, stakes }.Where(part => !string.IsNullOrEmpty(part))));
    }

    // ---- Quokka -----------------------------------------------------------------------------------

    public void ScheduleQuokka(QuokkaVisit visit) => _arcade.Run($"send Quokka {visit.Id} home", async () =>
    {
        if (_tables.End(visit.Id)) await _arcade.EditAsync(visit, PartyCards.QuokkaCard(visit, _picker.Pick(BotResponses.QuokkaFledLines)));
    }, DateTimeOffset.UtcNow + QuokkaRaid.Stay);

    public async Task<(Embed Embed, MessageComponent Buttons)> FinishQuokkaAsync(QuokkaVisit visit, ulong hitBy)
    {
        await _arcade.RewardAsync(visit, hitBy, visit.Reward);
        _badges.Award(visit.GuildId, hitBy, MemberBadges.Keys.Quokka);
        return PartyCards.QuokkaCard(visit, _picker.Format(BotResponses.QuokkaHitLines, $"<@{hitBy}>", PebbleEconomy.Cailloux(visit.Reward)));
    }
}
