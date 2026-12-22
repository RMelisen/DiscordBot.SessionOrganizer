using Discord;
using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Interactions.Modals;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// The buttons and forms of every /arcade card, Quokka's included. The games are in memory (ArcadeTables): a
// button whose game is gone (over, or a restart) says so. A click that reads a wallet does it before answering:
// one small read, like /work. Not a [Group] module, so no ignoreGroupNames.
public class ArcadeComponentHandler : ArcadeModuleBase
{
    private const string Gone = "Cette partie n'existe plus (terminée, ou j'ai redémarré entre-temps).";

    public ArcadeComponentHandler(ArcadeTables tables, ArcadeRunner arcade, PartyRunner party, ArcadeService wallets, ResponsePicker picker)
        : base(tables, arcade, party, wallets, picker)
    {
    }

    private ulong Me => Context.User.Id;

    // ---- Every game -------------------------------------------------------------------------------

    /// <summary>The running game a button is about. Null: there is none, and they've been told.</summary>
    private async Task<T?> GameOrRefuseAsync<T>(string idText, string gone = Gone) where T : ArcadeGame
    {
        if (int.TryParse(idText, out var id) && Tables.Find<T>(id) is { } game) return game;
        await RespondAsync(gone, ephemeral: true);
        return null;
    }

    /// <summary>The same for a lobby's « go », its organizer's alone: the others hear who it is that « <paramref name="does"/> ».</summary>
    private async Task<T?> OrganizerOnlyAsync<T>(string idText, string does) where T : LobbyGame
    {
        if (await GameOrRefuseAsync<T>(idText) is not { } game) return null;
        if (game.OrganizerId == Me) return game;
        await RespondAsync($"C'est <@{game.OrganizerId}> qui {does}.", ephemeral: true, allowedMentions: AllowedMentions.None);
        return null;
    }

    /// <summary>
    /// A move made on a game's card. <paramref name="play"/> changes the game, or gives why it can't be; what it
    /// changed, the card redrawn and the end of a game that is <see cref="ArcadeGame.Over"/> are one step, so of two
    /// clicks each sees what the other did. An ended game's last card comes from <paramref name="finish"/>, which settles it.
    /// </summary>
    private async Task PlayAsync<T>(string idText, Func<T, string?> play, Func<T, (Embed, MessageComponent)> draw,
        Func<T, Task<(Embed, MessageComponent)>>? finish = null, string gone = Gone) where T : ArcadeGame
    {
        _ = int.TryParse(idText, out var id);
        var (refusal, card, ended) = Tables.With<T, (string?, (Embed, MessageComponent), T?)>(id, game =>
        {
            if (game is null) return (gone, default, null);
            if (play(game) is { } why) return (why, default, null);
            return game.Over && Tables.End(id) ? (null, default, game) : (null, draw(game), null);
        });

        if (refusal is not null)
        {
            await RespondAsync(refusal, ephemeral: true);
            return;
        }
        if (ended is not null)
        {
            // Settling writes the database: answered first.
            await DeferAsync();
            card = await finish!(ended);
        }
        await ShowCardAsync(card);
    }

    // ---- A challenge's answer (duel, boards) --------------------------------------------------------

    /// <summary>« Accepter »: the game begins, <paramref name="begin"/> being part of it. Null: it can't, and they've been told.</summary>
    private async Task<T?> AcceptAsync<T>(string idText, Action<T>? begin = null) where T : TwoPlayerGame
    {
        if (await GameOrRefuseAsync<T>(idText) is not { } game) return null;
        if (Me != game.OpponentId)
        {
            await RespondAsync("Ce défi ne t'est pas adressé. Lance le tien avec `/arcade`.", ephemeral: true);
            return null;
        }
        if (!await CanPayAsync(game.Stake)) return null;

        var began = Tables.With<T, bool>(game.Id, g =>
        {
            if (g is null || !g.Accept()) return false;
            begin?.Invoke(g);
            return true;
        });
        if (began) return game;
        await RespondAsync("Cette partie a déjà commencé.", ephemeral: true);
        return null;
    }

    /// <summary>« Refuser »: the opponent says no, or the challenger takes it back, as long as nothing has begun. Null: too late, and they've been told.</summary>
    private async Task<T?> DeclineAsync<T>(string idText) where T : TwoPlayerGame
    {
        if (await GameOrRefuseAsync<T>(idText) is not { } game) return null;
        var mine = game.IsPlayer(Me);
        if (mine && Tables.With<T, bool>(game.Id, g => g is { Accepted: false } && Tables.End(g.Id))) return game;
        await RespondAsync(mine ? "Trop tard, la partie a commencé." : "Ce défi ne te concerne pas.", ephemeral: true);
        return null;
    }

    // ---- Duel -------------------------------------------------------------------------------------

    [ComponentInteraction("duel:accept:*")]
    public async Task OnDuelAcceptAsync(string idText)
    {
        var duel = await AcceptAsync<DuelGame>(idText, d =>
            d.Line = Picker.Format(BotResponses.DuelAcceptedLines, $"<@{d.ChallengerId}>", $"<@{d.OpponentId}>"));
        if (duel is null) return;
        await DeferAsync();
        // The challenger may have wandered off in ten minutes: the new card pings them.
        await Arcade.ShowDuelAsync(duel, $"<@{duel.ChallengerId}>, <@{duel.OpponentId}> a accepté ton défi ! À toi de choisir ton coup.", duel.ChallengerId);
    }

    [ComponentInteraction("duel:decline:*")]
    public async Task OnDuelDeclineAsync(string idText)
    {
        if (await DeclineAsync<DuelGame>(idText) is not { } duel) return;
        await DeferAsync();
        await Arcade.CloseDuelAsync(duel, Picker.Format(Me == duel.OpponentId ? BotResponses.DuelDeclinedLines : BotResponses.DuelWithdrawnLines, $"<@{Me}>"));
    }

    // Opens the private row of moves.
    [ComponentInteraction("duel:pick:*")]
    public async Task OnDuelPickAsync(string idText)
    {
        if (await GameOrRefuseAsync<DuelGame>(idText) is not { } duel) return;
        var (text, moves) = Tables.With<DuelGame, (string, MessageComponent?)>(duel.Id, d =>
            d is null ? (Gone, null)
            : !d.IsPlayer(Me) ? ("Ce duel ne te concerne pas.", null)
            : d.Picks.ContainsKey(Me) ? ("Ton coup est déjà enregistré. On attend l'autre.", null)
            : ($"Manche {d.Round} — ton coup, en secret :", ArcadeCards.DuelMoves(d)));
        await RespondAsync(text, components: moves, ephemeral: true);
    }

    [ComponentInteraction("duel:rps:*:*:*")]
    public async Task OnDuelMoveAsync(string idText, string roundText, string moveText)
    {
        if (await IdsOrRefuseAsync(Gone, idText, roundText, moveText) is not [var id, var round, var moveIndex]) return;
        var move = (DuelMove)moveIndex;
        var (duel, step) = Tables.With<DuelGame, (DuelGame?, DuelStep)>(id, d =>
        {
            if (d is null) return (null, DuelStep.NotPlaying);
            var step = d.Pick(Me, round, move);
            if (step == DuelStep.Tie) d.Line = Picker.Pick(BotResponses.DuelTieLines);
            if (d.Over) Tables.End(id);
            return (d, step);
        });

        var refusal = step switch
        {
            DuelStep.NotPlaying => Gone,
            DuelStep.StaleRound => "Cette manche est finie. Reclique sur « Choisir mon coup ».",
            DuelStep.AlreadyPicked => "Ton coup est déjà enregistré.",
            _ => null,
        };
        if (duel is null || refusal is not null)
        {
            await RespondAsync(refusal ?? Gone, ephemeral: true);
            return;
        }

        // The private row becomes a receipt, then the card comes down to the bottom to show where the duel stands.
        await RewriteAsync($"Coup enregistré : {Duel.Emoji(move)} **{Duel.Name(move)}**");
        await (step switch
        {
            DuelStep.Resolved => Arcade.FinishDuelAsync(duel),
            DuelStep.Draw => Arcade.CloseDuelAsync(duel, Picker.Pick(BotResponses.DuelDrawLines)),
            _ => Arcade.ShowDuelAsync(duel),
        });
    }

    // ---- Heist ------------------------------------------------------------------------------------

    private const string CrewGone = "Trop tard, l'équipe est déjà partie.";

    [ComponentInteraction("heist:join:*")]
    public async Task OnHeistJoinAsync(string idText)
    {
        if (await GameOrRefuseAsync<HeistGame>(idText) is null || !await CanPayAsync(Heist.Stake, "pour la cagoule")) return;
        await PlayAsync<HeistGame>(idText, h =>
        {
            if (h.Launched) return CrewGone;
            if (h.Crew.Contains(Me)) return "Tu fais déjà partie de l'équipe.";
            if (h.Crew.Count >= Heist.MaxCrew) return "L'équipe est complète. Huit cagoules, pas une de plus.";
            h.Crew.Add(Me);
            return null;
        }, ArcadeCards.HeistLobby);
    }

    [ComponentInteraction("heist:leave:*")]
    public Task OnHeistLeaveAsync(string idText) => PlayAsync<HeistGame>(idText, h =>
        h.Launched ? CrewGone
        : h.OrganizerId == Me ? "C'est ton plan. Le cerveau ne se retire pas."
        : h.Crew.Remove(Me) ? null
        : "Tu ne faisais pas partie de l'équipe.", ArcadeCards.HeistLobby);

    [ComponentInteraction("heist:go:*")]
    public async Task OnHeistGoAsync(string idText)
    {
        if (await OrganizerOnlyAsync<HeistGame>(idText, "donne le signal") is not { } heist) return;
        await DeferAsync();
        Arcade.LaunchHeistNow(heist);
    }

    // ---- Race -------------------------------------------------------------------------------------

    private const string BetsClosed = "Les paris sont fermés.";

    [ComponentInteraction("race:pick:*")]
    public async Task OnRacePickAsync(string idText, string[] values)
    {
        if (await IdsOrRefuseAsync(BetsClosed, values) is not [var runner] || await GameOrRefuseAsync<RaceGame>(idText, BetsClosed) is not { } race) return;
        if (race.Started)
        {
            await RespondAsync(BetsClosed, ephemeral: true);
            return;
        }
        await RespondAsync($"Combien sur **{race.Runners[runner].Name}** ?", components: PartyCards.RaceStakeButtons(race, runner),
            ephemeral: true, allowedMentions: AllowedMentions.None);
    }

    // On the private row of stakes: the answer goes there, and the card behind it is redrawn.
    [ComponentInteraction("race:bet:*:*:*")]
    public async Task OnRaceBetAsync(string idText, string runnerText, string stakeText)
    {
        if (await IdsOrRefuseAsync(BetsClosed, runnerText, stakeText) is not [var runner, var stake]
            || await GameOrRefuseAsync<RaceGame>(idText, BetsClosed) is not { } race || !await CanPayAsync(stake)) return;

        var placed = Tables.With<RaceGame, bool>(race.Id, r =>
        {
            if (r is null || r.Started) return false;
            r.Bets[Me] = (runner, stake);
            return true;
        });
        if (!placed)
        {
            await RespondAsync("Trop tard, ils sont partis !", ephemeral: true);
            return;
        }
        await RewriteAsync($"Pari enregistré : **{PebbleEconomy.Cailloux(stake)}** sur **{race.Runners[runner].Name}**. " +
                           "Tu peux changer d'avis jusqu'au départ (un seul pari par personne).");
        await Arcade.RedrawAsync(race, PartyCards.RaceLobby);
    }

    // ---- Crash ------------------------------------------------------------------------------------

    [ComponentInteraction("crash:bet:*:*")]
    public async Task OnCrashBetAsync(string idText, string stakeText)
    {
        if (await IdsOrRefuseAsync(Gone, stakeText) is not [var stake] || await GameOrRefuseAsync<CrashGame>(idText) is null || !await CanPayAsync(stake)) return;
        await PlayAsync<CrashGame>(idText, c =>
        {
            if (c.Phase != CrashPhase.Lobby) return "Trop tard, la fusée a décollé.";
            c.Bets[Me] = stake;
            return null;
        }, PartyCards.CrashLobby);
    }

    [ComponentInteraction("crash:go:*")]
    public async Task OnCrashGoAsync(string idText)
    {
        if (await OrganizerOnlyAsync<CrashGame>(idText, "a les commandes") is not { } crash) return;
        await DeferAsync();
        Party.LaunchCrashNow(crash);
    }

    // The next frame shows it: the answer is private.
    [ComponentInteraction("crash:cash:*")]
    public async Task OnCrashCashAsync(string idText)
    {
        _ = int.TryParse(idText, out var id);
        var cashed = Tables.With<CrashGame, (double Multiplier, long Payout)?>(id, c => c?.CashOut(Me));
        await RespondAsync(cashed is var (multiplier, payout)
            ? $"Encaissé à **×{multiplier:0.00}** : tu récupères **{PebbleEconomy.Cailloux(payout)}** à l'atterrissage."
            : "Trop tard, ou tu n'étais pas à bord.", ephemeral: true);
    }

    // ---- Blackjack --------------------------------------------------------------------------------

    [ComponentInteraction("bj:hit:*")]
    public Task OnHitAsync(string idText) => BlackjackAsync(idText, g => g.Hit(Random.Shared));

    [ComponentInteraction("bj:stand:*")]
    public Task OnStandAsync(string idText) => BlackjackAsync(idText, g => g.Stand());

    [ComponentInteraction("bj:double:*")]
    public async Task OnDoubleAsync(string idText)
    {
        if (await GameOrRefuseAsync<BlackjackGame>(idText) is not { } game) return;
        if (game.PlayerId == Me && !await CanPayAsync(game.Stake * 2)) return;
        await BlackjackAsync(idText, g =>
        {
            if (g.CanDouble) g.Double(Random.Shared);
        });
    }

    private Task BlackjackAsync(string idText, Action<BlackjackGame> move) => PlayAsync<BlackjackGame>(idText, g =>
    {
        if (g.PlayerId != Me) return "Ce n'est pas ta main. Lance la tienne avec `/arcade blackjack`.";
        move(g);
        return null;
    }, g => PartyCards.BlackjackCard(g), Party.FinishBlackjackAsync);

    // ---- Bomb -------------------------------------------------------------------------------------

    private const string FuseLit = "Trop tard, la mèche est allumée.";

    [ComponentInteraction("bomb:join:*")]
    public async Task OnBombJoinAsync(string idText)
    {
        if (await GameOrRefuseAsync<BombGame>(idText) is null || !await CanPayAsync(Bomb.Stake)) return;
        await PlayAsync<BombGame>(idText, b =>
        {
            if (b.Lit) return FuseLit;
            if (b.Players.Contains(Me)) return "Tu joues déjà.";
            if (b.Players.Count >= Bomb.MaxPlayers) return "C'est complet.";
            b.Players.Add(Me);
            return null;
        }, PartyCards.BombLobby);
    }

    [ComponentInteraction("bomb:leave:*")]
    public Task OnBombLeaveAsync(string idText) => PlayAsync<BombGame>(idText, b =>
        b.Lit ? FuseLit
        : b.OrganizerId == Me ? "C'est ta bombe. Tu restes."
        : b.Players.Remove(Me) ? null
        : "Tu ne jouais pas.", PartyCards.BombLobby);

    [ComponentInteraction("bomb:go:*")]
    public async Task OnBombGoAsync(string idText)
    {
        if (await OrganizerOnlyAsync<BombGame>(idText, "allume la mèche") is not { } bomb) return;
        if (Tables.With<BombGame, int>(bomb.Id, b => b?.Players.Count ?? 0) < Bomb.MinPlayers)
        {
            await RespondAsync($"Il faut au moins {Bomb.MinPlayers} joueurs.", ephemeral: true);
            return;
        }
        await DeferAsync();
        Party.LightNow(bomb);
    }

    [ComponentInteraction("bomb:pass:*")]
    public Task OnBombPassAsync(string idText) => PlayAsync<BombGame>(idText, b =>
    {
        if (b.Holder != Me) return "Ce n'est pas toi qui as la bombe. Pour l'instant.";
        var others = b.Players.Where(p => p != Me).ToList();
        b.Holder = others[Random.Shared.Next(others.Count)];
        b.Passes++;
        b.Line = Picker.Format(BotResponses.BombPassLines, $"<@{Me}>", $"<@{b.Holder}>");
        return null;
    }, PartyCards.BombLive, gone: "Trop tard. BOUM.");

    // ---- Quote ------------------------------------------------------------------------------------

    [ComponentInteraction("quote:guess:*:*")]
    public Task OnQuoteGuessAsync(string idText, string choiceText) => PlayAsync<QuoteRound>(idText, q =>
    {
        if (Me == q.AuthorId) return Picker.Pick(BotResponses.QuoteSelfLines);
        if (!q.Guessed.Add(Me)) return "Tu as déjà joué ta carte sur celle-là.";
        if (choiceText != q.AuthorId.ToString()) return Picker.Pick(BotResponses.QuoteWrongLines);
        q.FoundBy = Me;
        return null;
    }, q => PartyCards.QuoteCard(q), Party.FinishQuoteAsync, "Cette devinette est terminée.");

    // ---- Temperature ------------------------------------------------------------------------------

    [ComponentInteraction("temp:open:*")]
    public async Task OnTemperatureOpenAsync(string idText)
    {
        if (await GameOrRefuseAsync<TemperatureRound>(idText, "Ce pari est terminé.") is null || !await CanPayAsync(TemperatureRules.Stake)) return;
        await RespondWithModalAsync<TemperatureGuessModal>($"temp:guess:{idText}");
    }

    // The guess stays secret: a private answer, and only their number on the card behind it.
    [ModalInteraction("temp:guess:*")]
    public async Task OnTemperatureGuessAsync(string idText, TemperatureGuessModal modal)
    {
        if (TemperatureRules.ParseGuess(modal.Guess) is not { } guess)
        {
            await RespondAsync($"Un nombre entre {TemperatureRules.MinGuess:0} et {TemperatureRules.MaxGuess:0}, s'il te plaît. Je suis une bot, pas une étoile.", ephemeral: true);
            return;
        }
        _ = int.TryParse(idText, out var id);
        var round = Tables.With<TemperatureRound, TemperatureRound?>(id, t =>
        {
            if (t is not null) t.Guesses[Me] = guess;
            return t;
        });
        await RespondAsync(round is null
            ? "Trop tard, j'ai déjà regardé mon thermomètre."
            : $"Pari enregistré : **{guess:0.#} °C**. Tu peux le changer jusqu'au résultat.", ephemeral: true);
        if (round is not null) await Arcade.RedrawAsync(round, PartyCards.TemperatureCard);
    }

    // ---- Guess (plus ou moins) --------------------------------------------------------------------

    // « Deviner » opens the form; the guess itself arrives in OnNumberGuessAsync.
    [ComponentInteraction("num:try:*")]
    public async Task OnNumberTryAsync(string idText)
    {
        if (await GameOrRefuseAsync<GuessGame>(idText) is not { } game) return;
        if (game.PlayerId != Me)
        {
            await RespondAsync("Ce n'est pas ta partie. Lance la tienne avec `/arcade guess`.", ephemeral: true);
            return;
        }
        Tables.With<GuessGame, bool>(game.Id, g => { g?.Touch(); return true; });   // typing is activity
        await RespondWithModalAsync<GuessModal>($"num:m:{idText}");
    }

    [ModalInteraction("num:m:*")]
    public async Task OnNumberGuessAsync(string idText, GuessModal modal)
    {
        if (NumberGuess.Parse(modal.Guess) is not { } number)
        {
            await RespondAsync($"Un nombre entier entre {NumberGuess.Min} et {NumberGuess.Max}, s'il te plaît.", ephemeral: true);
            return;
        }
        await PlayAsync<GuessGame>(idText, g =>
        {
            g.Guess(number);
            return null;
        }, g => PartyCards.GuessCard(g), Party.FinishGuessAsync);
    }

    // ---- Boards -----------------------------------------------------------------------------------

    [ComponentInteraction("board:accept:*")]
    public async Task OnBoardAcceptAsync(string idText)
    {
        if (await AcceptAsync<BoardGame>(idText) is not { } game) return;
        // The ping that came with the challenge goes; a new one tells the challenger.
        await ShowCardAsync(PartyCards.BoardCard(game), "");
        await Arcade.PostAsync(game, $"<@{game.ChallengerId}>, <@{game.OpponentId}> a accepté ! À toi de commencer.", [game.ChallengerId]);
    }

    [ComponentInteraction("board:decline:*")]
    public async Task OnBoardDeclineAsync(string idText)
    {
        if (await DeclineAsync<BoardGame>(idText) is not { } game) return;
        await ShowCardAsync(PartyCards.BoardCard(game, Picker.Format(BotResponses.BoardDeclinedLines, $"<@{Me}>")), "");
    }

    [ComponentInteraction("board:quit:*")]
    public Task OnBoardQuitAsync(string idText) => PlayAsync<BoardGame>(idText, g =>
        {
            if (!g.IsPlayer(Me)) return "Rien à abandonner ici.";
            g.Leave(Me);
            return null;
        }, g => PartyCards.BoardCard(g),
        g => Party.FinishBoardAsync(g, Picker.Format(BotResponses.BoardForfeitLines, $"<@{Me}>", $"<@{g.Other(Me)}>")));

    [ComponentInteraction("c4:drop:*:*")]
    public Task OnConnect4Async(string idText, string colText) => BoardMoveAsync(idText, colText);

    [ComponentInteraction("ttt:play:*:*")]
    public Task OnTicTacToeAsync(string idText, string cellText) => BoardMoveAsync(idText, cellText);

    // The move and her answer are one step.
    private async Task BoardMoveAsync(string idText, string moveText)
    {
        if (await IdsOrRefuseAsync(Gone, moveText) is not [var move]) return;
        await PlayAsync<BoardGame>(idText, g =>
        {
            if (!g.IsPlayer(Me)) return "Tu ne joues pas dans cette partie.";
            if (g.PlayerFor(g.Turn) != Me) return "Ce n'est pas ton tour.";
            if (!g.Play(move)) return "Ce coup n'est pas possible.";
            if (g.AgainstHer && !g.Over && g.AnswerAsHer(Random.Shared)) g.Line = Picker.Pick(BotResponses.BoardCheatLines);
            return null;
        }, g => PartyCards.BoardCard(g), g => Party.FinishBoardAsync(g));
    }

    // ---- Quokka -----------------------------------------------------------------------------------

    // The first click only.
    [ComponentInteraction("quokka:hit:*")]
    public async Task OnQuokkaHitAsync(string idText)
    {
        if (!int.TryParse(idText, out var id) || Tables.Find<QuokkaVisit>(id) is not { } visit || !Tables.End(id))
        {
            await RespondAsync(Picker.Pick(BotResponses.QuokkaTooLateLines), ephemeral: true);
            return;
        }
        await DeferAsync();
        await ShowCardAsync(await Party.FinishQuokkaAsync(visit, Me));
    }
}
