using System.Text;
using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>
/// The cards of the other /arcade games, static, Context-free and built whole from the game's state like
/// ArcadeCards. Every button carries its own verb, and the ones that repeat on a card (stakes, columns, cells,
/// choices) carry their value too, so no id ever appears twice on one message.
/// </summary>
public static class PartyCards
{
    private static readonly Color Party = new(0x6A, 0x4C, 0x93);

    private static string Cailloux(long n) => PebbleEconomy.Cailloux(n);

    // One button under the card.
    private static MessageComponent Button(string label, string id, ButtonStyle style = ButtonStyle.Primary, string? emoji = null,
        bool disabled = false) =>
        new ComponentBuilder().WithButton(label, id, style, emoji is null ? null : new Emoji(emoji), disabled: disabled).Build();

    // ---- Race -------------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) RaceLobby(RaceGame r)
    {
        var runners = string.Join("\n", r.Runners.Select((x, i) =>
            $"**{i + 1}. {x.Name}** · à <@{x.OwnerId}> · forme {x.Strength}"));
        var pool = r.Bets.Values.Sum(b => b.Stake);
        var perRunner = string.Join(" · ", r.Runners.Select((_, i) =>
            $"{i + 1} : {Cailloux(r.Bets.Values.Where(b => b.Runner == i).Sum(b => b.Stake))}"));
        var menu = new SelectMenuBuilder().WithCustomId($"race:pick:{r.Id}").WithPlaceholder("Parier sur…");
        for (var i = 0; i < r.Runners.Count; i++)
            menu.AddOption($"{i + 1}. {FrenchText.Clip(r.Runners[i].Name, 90)}", i.ToString());
        return (new EmbedBuilder()
            .WithTitle("🏁 Course de Plynlings")
            .WithDescription($"{r.Line}\n\nDépart <t:{r.StartsAt.ToUnixTimeSeconds()}:R>. Choisis ton champion et ta mise.")
            .AddField("Sur la ligne de départ", runners)
            .AddField($"Paris : {r.Bets.Count} · cagnotte {Cailloux(pool)}", perRunner)
            .WithFooter($"Les gagnants se partagent la cagnotte, moins {Race.Commission:P0}. Le maître du vainqueur reçoit {Race.OwnerBonus} cailloux.")
            .WithColor(Party)
            .Build(), new ComponentBuilder().WithSelectMenu(menu).Build());
    }

    public static MessageComponent RaceStakeButtons(RaceGame r, int runner)
    {
        var b = new ComponentBuilder();
        foreach (var stake in Race.Stakes)
            b.WithButton($"{stake}", $"race:bet:{r.Id}:{runner}:{stake}", ButtonStyle.Primary);
        return b.Build();
    }

    public static (Embed Embed, MessageComponent Buttons) RaceFrame(RaceGame r, double[] positions, string line, bool finished = false, int? winner = null)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < r.Runners.Count; i++)
        {
            var cell = (int)Math.Round(positions[i] * Race.Track);
            var bar = new string('·', cell) + "🍄" + new string('·', Race.Track - cell);
            sb.AppendLine($"`{bar}`🏁 **{i + 1}. {r.Runners[i].Name}**{(winner == i ? " 🏆" : "")}");
        }
        return (new EmbedBuilder()
            .WithTitle(finished ? "🏁 Course de Plynlings — arrivée" : "🏁 Course de Plynlings — en cours")
            .WithDescription($"{line}\n\n{sb}")
            .WithColor(finished ? Color.Gold : Party)
            .Build(), MessageEdit.NoButtons);
    }

    // ---- Crash ------------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) CrashLobby(CrashGame c)
    {
        var embed = new EmbedBuilder()
            .WithTitle("🚀 Crash")
            .WithDescription($"{c.Line}\n\nDécollage <t:{c.LobbyEndsAt.ToUnixTimeSeconds()}:R>. Mise, puis clique sur **Encaisser** " +
                             "avant que la fusée explose. Plus tu attends, plus ça rapporte.")
            .AddField($"À bord ({c.Bets.Count})", Bets(c.Bets))
            .WithColor(Party)
            .Build();
        var buttons = new ComponentBuilder();
        foreach (var stake in Crash.Stakes)
            buttons.WithButton($"Miser {stake}", $"crash:bet:{c.Id}:{stake}", ButtonStyle.Primary, row: 0);
        return (embed, buttons.WithButton("Décoller maintenant", $"crash:go:{c.Id}", ButtonStyle.Secondary, row: 1).Build());
    }

    public static (Embed Embed, MessageComponent Buttons) CrashFlight(CrashGame c, double multiplier) => (new EmbedBuilder()
        .WithTitle($"🚀 ×{multiplier:0.00}")
        .WithDescription("La fusée monte… **Encaisse** avant qu'elle explose !")
        .AddField("Encaissé", Cashed(c), inline: true)
        .AddField("Encore à bord", Aboard(c), inline: true)
        .WithColor(Color.Orange)
        .Build(), Button("Encaisser", $"crash:cash:{c.Id}", ButtonStyle.Success));

    public static (Embed Embed, MessageComponent Buttons) CrashBoom(CrashGame c, string line) => (new EmbedBuilder()
        .WithTitle($"💥 Explosée à ×{c.CrashPoint:0.00}")
        .WithDescription(line)
        .AddField("Encaissé à temps", Cashed(c), inline: true)
        .AddField("Restés dans la fusée", Aboard(c), inline: true)
        .WithColor(Color.DarkRed)
        .Build(), MessageEdit.NoButtons);

    private static string Bets(IReadOnlyDictionary<ulong, long> bets) =>
        bets.Count == 0 ? "—" : string.Join("\n", bets.Take(20).Select(b => $"<@{b.Key}> · {Cailloux(b.Value)}"));

    private static string Cashed(CrashGame c) => c.CashedOut.Count == 0 ? "—"
        : string.Join("\n", c.CashedOut.Take(20).Select(x => $"<@{x.Key}> ×{x.Value:0.00} → {Cailloux(Crash.Payout(c.Bets[x.Key], x.Value))}"));

    private static string Aboard(CrashGame c)
    {
        var aboard = c.Bets.Keys.Where(k => !c.CashedOut.ContainsKey(k)).ToList();
        return aboard.Count == 0 ? "—" : FrenchText.Mentions(aboard, "\n", 20);
    }

    // ---- Blackjack --------------------------------------------------------------------------------

    /// <summary>Her second card stays hidden until the hand is over, with <paramref name="result"/>.</summary>
    public static (Embed Embed, MessageComponent Buttons) BlackjackCard(BlackjackGame g, string? result = null)
    {
        var dealer = result is null
            ? $"`{g.Dealer[0]}` `🂠`"
            : $"{Blackjack.Show(g.Dealer)} · **{Blackjack.Total(g.Dealer)}**";
        var embed = new EmbedBuilder()
            .WithTitle("🃏 Blackjack")
            .WithDescription($"{g.Line}\n\n**Moi** : {dealer}\n**<@{g.PlayerId}>** : {Blackjack.Show(g.Player)} · **{Blackjack.Total(g.Player)}**" +
                             (result is null ? "" : $"\n\n{result}"))
            .WithFooter($"Mise : {Cailloux(g.Stake)}{(g.Doubled ? " (doublée)" : "")} · je m'arrête à 17 · un blackjack paie 3 contre 2")
            .WithColor(result is null ? Party : Color.DarkGrey)
            .Build();
        return (embed, result is not null ? MessageEdit.NoButtons : new ComponentBuilder()
            .WithButton("Tirer", $"bj:hit:{g.Id}", ButtonStyle.Primary)
            .WithButton("Rester", $"bj:stand:{g.Id}", ButtonStyle.Secondary)
            .WithButton("Doubler", $"bj:double:{g.Id}", ButtonStyle.Danger, disabled: !g.CanDouble)
            .Build());
    }

    // ---- Guess (plus ou moins) --------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) GuessCard(GuessGame g, string? result = null)
    {
        var text = new StringBuilder(g.Line)
            .Append($"\n\nJe pense à un nombre entre {NumberGuess.Min} et {NumberGuess.Max}.");
        if (g.Guesses.Count > 0)
        {
            var history = g.Guesses.Select(x => x.Hint switch
            {
                NumberGuess.Hint.Higher => $"{x.Guess} ⬆",
                NumberGuess.Hint.Lower => $"{x.Guess} ⬇",
                _ => $"**{x.Guess}** ✅",
            });
            text.Append($"\n{string.Join(" · ", history)}");
            var (last, hint) = g.Guesses[^1];
            if (hint != NumberGuess.Hint.Correct)
                text.Append($"\n{last} ? **C'est {(hint == NumberGuess.Hint.Higher ? "plus" : "moins")} !**");
        }
        if (result is not null)
            text.Append($"\n\nC'était **{g.Secret}**.\n{result}");
        else
            text.Append($"\n-# {FrenchText.Count(g.TriesLeft, "essai restant", "essais restants")}");
        return (new EmbedBuilder()
            .WithTitle("🔢 Plus ou moins")
            .WithDescription(text.ToString())
            .WithFooter(g.Stake > 0
                ? $"Mise : {Cailloux(g.Stake)} · trouvé en {NumberGuess.Tries} essais, je paie ×{NumberGuess.Payout.ToString("0.#", AppCulture.Fr)}"
                : $"Pour le plaisir : {NumberGuess.Tries} essais, rien en jeu")
            .WithColor(result is null ? Party : Color.DarkGrey)
            .Build(), result is null ? Button("Deviner", $"num:try:{g.Id}", emoji: "🔢") : MessageEdit.NoButtons);
    }

    // ---- Bomb -------------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) BombLobby(BombGame b) => (new EmbedBuilder()
        .WithTitle("💣 Patate chaude")
        .WithDescription($"{b.Line}\n\nMise : **{Cailloux(Bomb.Stake)}** chacun. La bombe passe de main en main ; " +
                         $"celui ou celle qui la tient quand elle explose perd sa mise, les autres se la partagent.\n" +
                         $"Allumage <t:{b.LobbyEndsAt.ToUnixTimeSeconds()}:R>, à partir de {Bomb.MinPlayers} joueurs.")
        .AddField($"Joueurs ({b.Players.Count}/{Bomb.MaxPlayers})", b.Players.Count == 0 ? "—" : FrenchText.Mentions(b.Players, "\n"))
        .WithColor(Party)
        .Build(), new ComponentBuilder()
        .WithButton("Jouer", $"bomb:join:{b.Id}", ButtonStyle.Success, disabled: b.Players.Count >= Bomb.MaxPlayers)
        .WithButton("Me retirer", $"bomb:leave:{b.Id}", ButtonStyle.Secondary)
        .WithButton("Allumer la mèche", $"bomb:go:{b.Id}", ButtonStyle.Danger)
        .Build());

    public static (Embed Embed, MessageComponent Buttons) BombLive(BombGame b) => (new EmbedBuilder()
        .WithTitle("💣 Patate chaude — la mèche brûle")
        .WithDescription($"{b.Line}\n\nLa bombe est chez **<@{b.Holder}>**. Vite, passe-la !")
        .AddField("Joueurs", FrenchText.Mentions(b.Players))
        .WithFooter($"Passes : {b.Passes}")
        .WithColor(Color.Orange)
        .Build(), Button("Passer la bombe", $"bomb:pass:{b.Id}", ButtonStyle.Danger, "💣"));

    public static (Embed Embed, MessageComponent Buttons) BombOver(string line, string details, bool exploded) => (new EmbedBuilder()
        .WithTitle(exploded ? "💥 Patate chaude — BOUM" : "💣 Patate chaude")
        .WithDescription($"{line}\n\n{details}")
        .WithColor(exploded ? Color.DarkRed : Color.DarkGrey)
        .Build(), MessageEdit.NoButtons);

    // ---- Quote ------------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) QuoteCard(QuoteRound q, string? result = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine(q.Line).AppendLine();
        sb.AppendLine(MessageFormat.Quote(q.Content, QuoteRules.MaxLength));
        sb.AppendLine($"-# Écrit <t:{q.WrittenAt.ToUnixTimeSeconds()}:D>");
        if (result is not null) sb.AppendLine().AppendLine(result).Append($"-# [Le message d'origine]({q.SourceLink})");
        var embed = new EmbedBuilder()
            .WithTitle("🗨️ Qui a dit ça ?")
            .WithDescription(sb.ToString().TrimEnd())
            .WithColor(result is null ? Party : Color.DarkGrey);
        // Never an empty footer: Discord refuses one.
        if (result is null) embed.WithFooter($"Premier qui trouve : {Cailloux(QuoteRules.Reward)}. Un seul essai par personne.");

        var over = result is not null;
        var buttons = new ComponentBuilder();
        foreach (var (id, name) in q.Choices)
            buttons.WithButton(FrenchText.Clip(name, 80), $"quote:guess:{q.Id}:{id}",
                !over ? ButtonStyle.Primary : id == q.AuthorId ? ButtonStyle.Success : ButtonStyle.Secondary, disabled: over);
        return (embed.Build(), buttons.Build());
    }

    // ---- Temperature ------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) TemperatureCard(TemperatureRound t) => (new EmbedBuilder()
        .WithTitle("🌡️ Devine ma température")
        .WithDescription($"{t.Line}\n\nDevine la température de mon processeur, en °C. Mise : **{Cailloux(TemperatureRules.Stake)}**. " +
                         $"Le plus proche rafle la cagnotte (moins {TemperatureRules.Commission:P0}).\n" +
                         $"Résultat <t:{t.EndsAt.ToUnixTimeSeconds()}:R>.")
        .AddField($"Paris ({t.Guesses.Count})", t.Guesses.Count == 0 ? "—" : FrenchText.Mentions(t.Guesses.Keys))
        .WithFooter("Les réponses restent secrètes jusqu'au résultat.")
        .WithColor(Party)
        .Build(), Button("Deviner", $"temp:open:{t.Id}", emoji: "🌡️"));

    public static (Embed Embed, MessageComponent Buttons) TemperatureResult(TemperatureRound t, string line, double? actual, IReadOnlyCollection<ulong> winners)
    {
        var guesses = actual is { } a
            ? string.Join("\n", t.Guesses.OrderBy(g => Math.Abs(g.Value - a)).Take(20)
                .Select(g => $"{(winners.Contains(g.Key) ? "🏆 " : "")}<@{g.Key}> · {g.Value:0.#} °C"))
            : "—";
        return (new EmbedBuilder()
            .WithTitle(actual is { } v ? $"🌡️ {v:0.#} °C" : "🌡️ Devine ma température")
            .WithDescription(line)
            .AddField("Les paris", guesses)
            .WithColor(Color.DarkGrey)
            .Build(), MessageEdit.NoButtons);
    }

    // ---- Boards -----------------------------------------------------------------------------------

    public static string BoardName(BoardKind kind) => kind == BoardKind.Connect4 ? "Puissance 4" : "Morpion";

    /// <summary>The challenge to answer, the board to play on, then the board as it ended, with <paramref name="result"/>.</summary>
    public static (Embed Embed, MessageComponent Buttons) BoardCard(BoardGame g, string? result = null)
    {
        var over = result is not null;
        var sb = new StringBuilder();
        sb.AppendLine(g.Line).AppendLine();
        var (s1, s2) = g.Kind == BoardKind.Connect4 ? ("🔴", "🟡") : ("❌", "⭕");
        sb.AppendLine($"{s1} <@{g.ChallengerId}> contre {s2} <@{g.OpponentId}>");
        if (g.Stake > 0) sb.AppendLine($"Mise : **{Cailloux(g.Stake)}**");
        if (g.Accepted && !over) sb.AppendLine($"Au tour de <@{g.PlayerFor(g.Turn)}> {(g.Turn == 1 ? s1 : s2)}");
        if (g.Kind == BoardKind.Connect4 && g.Accepted) sb.AppendLine().AppendLine(Connect4.Render(g.Board));
        if (over) sb.AppendLine().AppendLine(result);
        var embed = new EmbedBuilder()
            .WithTitle($"{s1} {BoardName(g.Kind)}")
            .WithDescription(sb.ToString().TrimEnd())
            .WithColor(over ? Color.DarkGrey : Party);
        if (g.Accepted && !over) embed.WithFooter($"{WaitingGame.MoveWindow.TotalMinutes:0} minutes par coup, sinon c'est perdu.");
        return (embed.Build(), g.Accepted ? BoardButtons(g, over)
            : over ? MessageEdit.NoButtons
            : ArcadeCards.ChallengeButtons($"board:accept:{g.Id}", $"board:decline:{g.Id}"));
    }

    // An ended board stays on show, greyed out.
    private static MessageComponent BoardButtons(BoardGame g, bool over)
    {
        var b = new ComponentBuilder();
        if (g.Kind == BoardKind.Connect4)
            for (var c = 0; c < Connect4.Cols; c++)
                b.WithButton($"{c + 1}", $"c4:drop:{g.Id}:{c}", ButtonStyle.Primary,
                    disabled: over || !Connect4.CanDrop(g.Board, c), row: c < 5 ? 0 : 1);
        else
            for (var i = 0; i < 9; i++)
                b.WithButton(null, $"ttt:play:{g.Id}:{i}", g.Board[i] == 0 ? ButtonStyle.Primary : ButtonStyle.Secondary,
                    new Emoji(TicTacToe.Symbol(g.Board[i])), disabled: over || g.Board[i] != 0, row: i / 3);
        if (!over) b.WithButton("Abandonner", $"board:quit:{g.Id}", ButtonStyle.Danger, row: g.Kind == BoardKind.Connect4 ? 1 : 3);
        return b.Build();
    }

    // ---- Quokka -----------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) QuokkaCard(QuokkaVisit v, string? result = null) => (new EmbedBuilder()
        .WithTitle("🦘 Quokka !")
        .WithDescription(result ?? $"{v.Line}\n\nLe premier qui le frappe gagne **{Cailloux(v.Reward)}**. Il repart dans deux minutes.")
        .WithColor(result is null ? Color.Orange : Color.DarkGrey)
        .Build(), Button("Frapper", $"quokka:hit:{v.Id}", ButtonStyle.Danger, "🔨", disabled: result is not null));
}
