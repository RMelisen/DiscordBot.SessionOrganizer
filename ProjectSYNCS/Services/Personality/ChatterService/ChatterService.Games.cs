using Discord;
using Discord.WebSocket;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

internal sealed partial class ChatterService
{
    // ---- Games asked in chat: « je défie @Luca au morpion », « lance un qui a dit ça » --------------
    // Offered behind a button only the asker can press (`chatreq:arcade:`, in ArcadeModule, which runs
    // the command's own code at the click: balances, one game at a time, the opponent's accept step).
    // Nobody named, or « toi », is her. A duel always has a stake: the minimum when none is said.

    private static string GameName(ChallengeGame game) => game switch
    {
        ChallengeGame.TicTacToe => PartyCards.BoardName(BoardKind.TicTacToe),
        ChallengeGame.Connect4 => PartyCards.BoardName(BoardKind.Connect4),
        ChallengeGame.Quote => "Qui a dit ça ?",
        _ => "Pierre-feuille-ciseaux",
    };

    private async Task<bool> OfferChallengeAsync(SocketUserMessage message, ChatPath path)
    {
        if (message.Author is not SocketGuildUser author) return false;
        if (ChatActions.ReadChallenge(message.Content ?? string.Empty) is not { } ask) return false;

        ulong target = 0;
        if (ask.Game != ChallengeGame.Quote && !ask.AgainstHer)
        {
            var (found, refusal) = ResolveTarget(message, author.Guild, ask.TargetTag, ask.TargetName, false,
                "Les autres bots ne savent pas jouer. Ni à ça, ni à rien.");
            if (refusal is not null) return await ReplyActionAsync(message, path, RequestTopic.Arcade, refusal, "a game with nobody known");
            target = found!.Value;
            if (target == author.Id)
                return await ReplyActionAsync(message, path, RequestTopic.Arcade,
                    "Jouer contre toi-même ? Tu gagnerais. Et tu perdrais. Non.", "a game against oneself");
        }

        var stake = ask.Game switch
        {
            ChallengeGame.Quote => 0,
            ChallengeGame.Duel => Math.Clamp(ask.Stake == 0 ? Duel.MinStake : ask.Stake, Duel.MinStake, Duel.MaxStake),
            _ => Math.Clamp(ask.Stake, 0, Duel.MaxStake),
        };
        var id = _offers.Add(new ChatOffer(author.Id, string.Empty, null, Array.Empty<string>(), TargetId: target, Amount: stake,
            Game: ask.Game));

        string line;
        if (ask.Game == ChallengeGame.Quote) line = _picker.Pick(BotResponses.QuoteOfferLines);
        else
        {
            var summary = $"**{GameName(ask.Game)}** " + (target == 0 ? "contre moi" : $"contre <@{target}>")
                          + (stake > 0 ? $", {PebbleEconomy.Cailloux(stake)} en jeu" : string.Empty);
            line = string.Format(_picker.Pick(target == 0 ? BotResponses.ChallengeHerOfferLines : BotResponses.ChallengeOfferLines),
                summary);
        }
        var components = new ComponentBuilder()
            .WithButton(ask.Game == ChallengeGame.Quote ? "Lancer la devinette" : "Lancer la partie", $"chatreq:arcade:{id}",
                ButtonStyle.Primary, new Emoji("🎮")).Build();
        return await SendActionAsync(message, path, RequestTopic.Arcade, line, components);
    }

    // ---- « qui est premier ? »: the leaderboard's top three, answered from the records -------------

    private static readonly string[] Medals = { "🥇", "🥈", "🥉" };

    private static string TopValue(MemberTally t, LeaderboardView view, StatsPeriod period) => view switch
    {
        LeaderboardView.Voice => $"{SessionTime.DurationLabel((int)Math.Min(t.VoiceMinutes, int.MaxValue))} en vocal",
        LeaderboardView.Reactions => $"{LevelCardUi.Xp(t.ReactionsUsed)} réaction{(t.ReactionsUsed > 1 ? "s" : "")}",
        // A level belongs to the lifetime total: a window shows its XP only.
        _ when period == StatsPeriod.AllTime => $"niveau {t.Level} ({LevelCardUi.Xp(t.TotalXp)} XP)",
        _ => $"{LevelCardUi.Xp(t.TotalXp)} XP",
    };

    private static string PeriodLabel(StatsPeriod period) => period switch
    {
        StatsPeriod.Week => "sur 7 jours",
        StatsPeriod.Month => "sur 30 jours",
        _ => "depuis toujours",
    };

    // The three first, as pills (her reply goes out with mentions off), and where the asker stands
    // when they aren't among them. {0} = the name, {1} = the weekday, {2} = the list, {3} = the period.
    private string TopLine(IReadOnlyList<MemberTally> ranking, TopAsk ask, ulong askerId, string name, string weekday)
    {
        var shown = ranking.Where(t => t.ValueFor(ask.View) > 0).ToList();
        if (shown.Count == 0) return string.Format(_picker.Pick(BotResponses.TopEmptyLines), name, weekday);
        var list = string.Join('\n', shown.Take(3).Select((t, i) => $"{Medals[i]} <@{t.UserId}> · {TopValue(t, ask.View, ask.Period)}"));
        var mine = shown.FindIndex(t => t.UserId == askerId);
        if (mine >= 3) list += $"\n-# Toi : {mine + 1}e.";
        return string.Format(_picker.Pick(BotResponses.TopLines), name, weekday, list, PeriodLabel(ask.Period));
    }
}
