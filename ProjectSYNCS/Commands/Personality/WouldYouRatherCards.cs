using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

/// <summary>/wouldyourather's card, open then revealed. Static and Context-free, so its size is checkable.</summary>
public static class WouldYouRatherCards
{
    // How many voter mentions a result field lists before « … et N autres »: a field value caps at 1024.
    private const int MaxNames = 30;

    /// <summary>The open card: both options, how many have voted, when it closes. Never the split.</summary>
    public static (Embed Embed, MessageComponent Buttons) Open(WyrRound round, int votes) => (
        new EmbedBuilder()
            .WithTitle("Tu préfères…")
            .WithDescription(
                $"{round.Intro}\n\n🅰️ **{round.A}**\n*ou*\n🅱️ **{round.B}**\n\n" +
                $"-# {FrenchText.Count(votes, "vote", "votes")} · résultats <t:{round.EndsAt.ToUnixTimeSeconds()}:R>")
            .WithColor(Color.Teal)
            .Build(),
        Buttons(round, over: false));

    /// <summary>The revealed card: each side's share and voters, her comment on the split, her own pick.</summary>
    public static (Embed Embed, MessageComponent Buttons) Result(WyrRound round, ResponsePicker picker)
    {
        List<ulong> For(int side) => round.Votes.Where(v => v.Value == side).Select(v => v.Key).ToList();
        var (forA, forB) = (For(0), For(1));
        var total = forA.Count + forB.Count;
        var embed = new EmbedBuilder()
            .WithTitle("Tu préfères… — résultats")
            .WithDescription($"{picker.Pick(Comments(forA.Count, forB.Count))}\n\n{picker.Format(BotResponses.WyrHerPickLines, HerPick(round))}")
            .AddField($"🅰️ {round.A}", Side(forA, total))
            .AddField($"🅱️ {round.B}", Side(forB, total))
            .WithFooter(FrenchText.Count(total, "vote", "votes"))
            .WithColor(Color.Teal)
            .Build();
        return (embed, Buttons(round, over: true));
    }

    private static string Side(IReadOnlyList<ulong> voters, int total)
    {
        var names = voters.Count == 0 ? "personne" : FrenchText.Mentions(voters, " ", MaxNames);
        return $"{TextChart.Bar(voters.Count, total, 10)} **{TextChart.Percent(voters.Count, total)}** ({voters.Count})\n{names}";
    }

    private static MessageComponent Buttons(WyrRound round, bool over) =>
        new ComponentBuilder()
            .WithButton(customId: $"wyr:pick:{round.Id}:0", emote: new Emoji("🅰️"), style: ButtonStyle.Primary, disabled: over)
            .WithButton(customId: $"wyr:pick:{round.Id}:1", emote: new Emoji("🅱️"), style: ButtonStyle.Primary, disabled: over)
            .Build();

    private static string[] Comments(int a, int b)
    {
        var (min, max) = (Math.Min(a, b), Math.Max(a, b));
        if (max == 0) return BotResponses.WyrNobodyLines;
        if (a == b) return BotResponses.WyrTieLines;
        if (min == 0) return BotResponses.WyrUnanimousLines;
        if (max >= 3 * min) return BotResponses.WyrLandslideLines;
        return BotResponses.WyrCloseLines;
    }

    // Her own choice: stable for the same dilemma, so asking the same thing twice gets the same
    // answer from her, whatever the room voted.
    private static string HerPick(WyrRound round)
    {
        var a = StableRoll.Unit(Rating.Hash($"{round.A}\u0001{round.B}"), 9201, 0) < 0.5;
        return a ? $"🅰️ « {round.A} »" : $"🅱️ « {round.B} »";
    }
}
