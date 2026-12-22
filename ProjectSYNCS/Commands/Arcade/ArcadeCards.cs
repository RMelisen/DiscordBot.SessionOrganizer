using System.Text;
using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>
/// The cards of duels and heists, and what every game between two shows. Static and Context-free like every
/// card builder here: the module, the handlers and the runners' timers all render through them. A card is built
/// whole from the game's state, so its buttons always fit the stage it shows. Each button carries its own verb
/// (`duel:accept:`, `duel:decline:`, `duel:pick:`…), so no two ever share an id.
/// </summary>
public static class ArcadeCards
{
    private static readonly Color DuelColor = new(0xB0, 0x3A, 0x2E);
    private static readonly Color HeistColor = new(0x2B, 0x2D, 0x42);

    // ---- Games between two ------------------------------------------------------------------------

    /// <summary>A challenge waiting for its answer.</summary>
    public static MessageComponent ChallengeButtons(string acceptId, string declineId) => new ComponentBuilder()
        .WithButton("Accepter", acceptId, ButtonStyle.Success)
        .WithButton("Refuser", declineId, ButtonStyle.Danger)
        .Build();

    /// <summary>
    /// Who won and lost what, once settled (<see cref="ArcadeRunner.SettleBetweenAsync"/>, which gives
    /// <paramref name="broke"/>). Empty for a game with nothing at stake.
    /// </summary>
    public static string StakesLine(TwoPlayerGame g, ulong winner, IReadOnlyList<ulong> broke)
    {
        if (g.Stake == 0) return "";
        if (broke.Count > 0)
            return g.AgainstHer && winner == g.OpponentId
                ? $"-# <@{g.ChallengerId}> n'avait plus de quoi payer. Je te fais grâce, pour cette fois."
                : $"-# {FrenchText.JoinAnd(broke.Select(MentionUtils.MentionUser))} {FrenchText.Plural(broke.Count, "n'a", "n'ont")} plus la mise : personne ne paie.";

        var gain = $"<@{winner}> gagne **{PebbleEconomy.Cailloux(Duel.WinnerGain(g.Stake))}**";
        var loss = $"<@{g.Other(winner)}> perd **{PebbleEconomy.Cailloux(g.Stake)}**";
        if (g.AgainstHer) return $"-# {(winner == g.OpponentId ? loss : gain)}.";
        return $"-# {gain} · {loss} · l'arbitre garde {PebbleEconomy.Cailloux(Duel.Commission(g.Stake))}.";
    }

    // ---- Duel -------------------------------------------------------------------------------------

    private static string Players(DuelGame d) => $"<@{d.ChallengerId}> contre <@{d.OpponentId}>";

    /// <summary>A running duel: the challenge to answer, then who has played this round — never what.</summary>
    public static (Embed Embed, MessageComponent Buttons) DuelCard(DuelGame d)
    {
        var sb = new StringBuilder();
        sb.AppendLine(d.Line).AppendLine();
        sb.AppendLine(Players(d));
        sb.AppendLine($"Mise : **{PebbleEconomy.Cailloux(d.Stake)}**" +
                      (d.AgainstHer ? "" : $" chacun · commission de l'arbitre : {Duel.CommissionShare:P0}"));
        if (d.Round > 1)
            sb.AppendLine($"Manche **{d.Round}** sur {Duel.MaxRounds}");
        if (d.LastTie is { } tie)
            sb.AppendLine($"Dernière manche : {Duel.Emoji(tie.A)} contre {Duel.Emoji(tie.B)}, égalité.");

        var embed = new EmbedBuilder().WithTitle("🗿📄✂️ Duel").WithColor(DuelColor);
        if (!d.Accepted)
            embed.WithFooter($"Réponse attendue sous {TwoPlayerGame.AcceptWindow.TotalMinutes:0} minutes.");
        else if (!d.AgainstHer)
        {
            sb.AppendLine().AppendLine(string.Join(" · ", new[] { d.ChallengerId, d.OpponentId }.Select(p =>
                d.Picks.ContainsKey(p) ? $"✅ <@{p}> a joué" : $"⏳ <@{p}> réfléchit…")));
            embed.WithFooter($"Choisissez vos coups en secret · {WaitingGame.MoveWindow.TotalMinutes:0} minutes, sinon j'annule.");
        }

        return (embed.WithDescription(sb.ToString().TrimEnd()).Build(), d.Accepted
            // The moves are picked privately, from an ephemeral row (DuelMoves).
            ? new ComponentBuilder().WithButton("Choisir mon coup", $"duel:pick:{d.Id}", ButtonStyle.Primary).Build()
            : ChallengeButtons($"duel:accept:{d.Id}", $"duel:decline:{d.Id}"));
    }

    // The private row. The round rides in the id, so a row from a tied round can't count twice.
    public static MessageComponent DuelMoves(DuelGame d)
    {
        var row = new ComponentBuilder();
        foreach (var move in Enum.GetValues<DuelMove>())
            row.WithButton(Duel.Name(move), $"duel:rps:{d.Id}:{d.Round}:{(int)move}", ButtonStyle.Primary, new Emoji(Duel.Emoji(move)));
        return row.Build();
    }

    // The reveal: both moves, then her line and the money.
    public static (Embed Embed, MessageComponent Buttons) DuelResult(DuelGame d, string line, string outcome)
    {
        string Played(ulong player) => $"<@{player}> {Duel.Emoji(d.Picks[player])} **{Duel.Name(d.Picks[player])}**";
        return (new EmbedBuilder()
            .WithTitle("🗿📄✂️ Duel — résultat")
            .WithDescription($"{Played(d.ChallengerId)}\n{Played(d.OpponentId)}\n\n{line}\n\n{outcome}")
            .WithColor(DuelColor)
            .Build(), MessageEdit.NoButtons);
    }

    // Over without a result: just the line.
    public static (Embed Embed, MessageComponent Buttons) DuelClosed(DuelGame d, string line) => (new EmbedBuilder()
        .WithTitle("🗿📄✂️ Duel")
        .WithDescription($"{line}\n\n{Players(d)}")
        .WithColor(Color.DarkGrey)
        .Build(), MessageEdit.NoButtons);

    // ---- Heist ------------------------------------------------------------------------------------

    public static (Embed Embed, MessageComponent Buttons) HeistLobby(HeistGame h)
    {
        var n = h.Crew.Count;
        var embed = new EmbedBuilder()
            .WithTitle("🦘 Le casse de Quokka")
            .WithDescription(
                $"{h.Line}\n\n" +
                $"Mise : **{PebbleEconomy.Cailloux(Heist.Stake)}** par tête, payée au départ.\n" +
                $"Départ <t:{h.LobbyEndsAt.ToUnixTimeSeconds()}:R>, ou quand <@{h.OrganizerId}> donne le signal.")
            .AddField($"L'équipe ({n}/{Heist.MaxCrew})", string.Join("\n", h.Crew.Select((id, i) => $"{i + 1}. <@{id}>")))
            .AddField("Si on y allait maintenant",
                $"Chances : **{Heist.SuccessChance(n):P0}** · butin par tête : **{PebbleEconomy.Cailloux(Heist.Payout(n))}**")
            .WithFooter("Plus on est nombreux, plus ça passe — mais plus le butin se partage.")
            .WithColor(HeistColor)
            .Build();
        return (embed, new ComponentBuilder()
            .WithButton("Rejoindre l'équipe", $"heist:join:{h.Id}", ButtonStyle.Success, disabled: n >= Heist.MaxCrew)
            .WithButton("Me retirer", $"heist:leave:{h.Id}", ButtonStyle.Secondary)
            .WithButton("Lancer le casse", $"heist:go:{h.Id}", ButtonStyle.Danger)
            .Build());
    }

    // The narration and the result: a line, then the crew.
    public static (Embed Embed, MessageComponent Buttons) HeistStory(string story, IReadOnlyList<ulong> crew, bool? success = null)
    {
        var embed = new EmbedBuilder()
            .WithTitle("🦘 Le casse de Quokka")
            .WithDescription(story)
            .WithColor(success switch { true => Color.Green, false => Color.DarkRed, null => HeistColor });
        if (crew.Count > 0)
            embed.AddField("L'équipe", FrenchText.Mentions(crew));
        return (embed.Build(), MessageEdit.NoButtons);
    }
}
