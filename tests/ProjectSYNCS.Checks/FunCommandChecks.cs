using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using static Check;

// 89. The small fun commands: /wouldyourather's card, and who « @random » can be in a ship.
public static class FunCommandChecks
{
    public static void Run()
    {
        OpenDilemma();
        RevealedDilemma();
        RandomSide();
    }

    private static readonly ResponsePicker Picker = new();

    // The longest options, and as many people with the longest ids on each side as asked.
    private static WyrRound Round(int forA, int forB)
    {
        var round = new WyrRound { Id = 7, A = new string('a', InputCaps.WyrOption), B = new string('b', InputCaps.WyrOption), Intro = "Alors ?", EndsAt = DateTimeOffset.UtcNow };
        for (var i = 0; i < forA + forB; i++) round.Votes[ulong.MaxValue - (ulong)i] = i < forA ? 0 : 1;
        return round;
    }

    private static List<ButtonComponent> ButtonsOf(MessageComponent buttons) =>
        buttons.Components.OfType<ActionRowComponent>().SelectMany(r => r.Components).OfType<ButtonComponent>().ToList();

    private static void OpenDilemma()
    {
        var (embed, buttons) = WouldYouRatherCards.Open(Round(2, 1), 3);
        if (!embed.Description.Contains("3 votes") || embed.Fields.Length != 0) Fail($"dilemma: the open card says « {embed.Description} »");
        if (ButtonsOf(buttons) is not [{ CustomId: "wyr:pick:7:0", IsDisabled: false }, { CustomId: "wyr:pick:7:1", IsDisabled: false }])
            Fail("dilemma: the open card's two buttons");
    }

    private static void RevealedDilemma()
    {
        var (embed, buttons) = WouldYouRatherCards.Result(Round(60, 20), Picker);
        if (embed.Fields is not [var a, var b] || !a.Value.Contains("**75 %** (60)") || !b.Value.Contains("**25 %** (20)") || !a.Value.EndsWith("et 30 autres"))
            Fail("dilemma: the split: " + string.Join(" / ", embed.Fields.Select(f => f.Value)));
        if (embed.Fields.Any(f => f.Value.Length > EmbedFieldBuilder.MaxFieldValueLength)) Fail("dilemma: a side's names don't fit");
        if (ButtonsOf(buttons) is not [{ IsDisabled: true }, { IsDisabled: true }]) Fail("dilemma: a revealed card can still be clicked");

        // Her comment fits the split; her own pick doesn't move with the votes.
        foreach (var (forA, forB, pool) in new[] { (0, 0, "WyrNobodyLines"), (2, 2, "WyrTieLines"), (3, 0, "WyrUnanimousLines"), (3, 1, "WyrLandslideLines"), (1, 2, "WyrCloseLines") })
        {
            var said = WouldYouRatherCards.Result(Round(forA, forB), Picker).Embed.Description;
            if (!((string[])Field(pool)).Any(l => said.StartsWith(l + "\n"))) Fail($"dilemma: {forA} against {forB} isn't commented from {pool}: {said}");
            if (said.Contains("🅰️") != embed.Description.Contains("🅰️")) Fail("dilemma: her pick follows the votes");
        }
    }

    private static void RandomSide()
    {
        static IGuildUser Member(ulong id, bool bot = false) => Fake.Of<IGuildUser>(("get_Id", _ => id), ("get_IsBot", _ => bot));
        const ulong me = 1, nora = 2, luca = 3, robot = 4;
        var all = new[] { Member(me), Member(nora), Member(luca), Member(robot, bot: true) };

        for (var i = 0; i < 60; i++)
        {
            var (a, b) = ("@random", "moi");
            if (!Verdicts.DrawSides(ref a, ref b, me, all) || b != "moi" || a != "🎲 <@2>" && a != "🎲 <@3>") Fail($"ship: drawn against « moi »: {a} × {b}");
            (a, b) = ("@random", "@random");
            if (!Verdicts.DrawSides(ref a, ref b, me, all) || a == b || a.Contains("<@4>") || b.Contains("<@4>")) Fail($"ship: both drawn: {a} × {b}");
        }
        var (alone, other) = ("moi", "@random");
        if (Verdicts.DrawSides(ref alone, ref other, me, new[] { Member(me), Member(robot, bot: true) })) Fail("ship: someone drawn on an empty server");
        if (Verdicts.DrawSides(ref alone, ref other, me, null)) Fail("ship: someone drawn in a DM");
        (alone, other) = ("moi", "les frites");
        if (!Verdicts.DrawSides(ref alone, ref other, me, null) || (alone, other) != ("moi", "les frites")) Fail("ship: two things typed, in a DM");
    }
}
