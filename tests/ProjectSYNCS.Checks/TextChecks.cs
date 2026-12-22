using ProjectSYNCS.Helpers;
using static Check;

// 82. The text pieces everything shares: FrenchText (what she writes) and TypedText (what she reads).
public static class TextChecks
{
    public static void Run()
    {
        Written();
        Read();
    }

    private static void Written()
    {
        void Clipped(string text, int max, string expected) => Same($"Clip(« {text} », {max})", FrenchText.Clip(text, max), expected);
        Clipped("abcde", 5, "abcde");
        Clipped("abcdef", 5, "abcd…");
        Clipped("un mot de trop", 8, "un mot…");
        Clipped("abc", 0, "…");
        // An emoji is two chars: half of one would have Discord refuse the whole message.
        Clipped("abcd😀e", 6, "abcd…");
        Clipped("abc😀ef", 6, "abc😀…");

        Same("Capitalise", FrenchText.Capitalise("étang"), "Étang");
        Same("Capitalise(« »)", FrenchText.Capitalise(""), "");

        Same("JoinAnd, none", FrenchText.JoinAnd(Array.Empty<string>()), "");
        Same("JoinAnd, one", FrenchText.JoinAnd(new[] { "a" }), "a");
        Same("JoinAnd, two", FrenchText.JoinAnd(new[] { "a", "b" }), "a et b");
        Same("JoinAnd, three", FrenchText.JoinAnd(new[] { "a", "b", "c" }), "a, b et c");

        // French counts 0 and 1 as singular.
        Same("Plural", string.Join(' ', new[] { 0, 1, 2 }.Select(n => FrenchText.Plural(n, "jour", "jours"))), "jour jour jours");

        Same("Number", FrenchText.Number(1234567).Replace('\u202f', ' '), "1 234 567");
        Same("Count", FrenchText.Count(1234, "jour", "jours").Replace('\u202f', ' '), "1 234 jours");
        Same("Count, one", FrenchText.Count(1, "jour", "jours"), "1 jour");

        Same("Days", $"{FrenchText.Days(0)}, {FrenchText.Days(1)}, {FrenchText.Days(12)}", "0 jour, 1 jour, 12 jours");

        // A length of time: in hours however long, or in days past 24 hours.
        foreach (var (minutes, hours, days) in new[] { (0, "0 min", "0 min"), (45, "45 min", "45 min"), (60, "1 h 00", "1 h 00"), (185, "3 h 05", "3 h 05"),
                     (1439, "23 h 59", "23 h 59"), (3180, "53 h 00", "2 j 5 h"), (-3, "0 min", "0 min") })
        {
            Same($"Hours({minutes})", FrenchText.Hours(minutes), hours);
            Same($"Duration({minutes})", FrenchText.Duration(minutes), days);
        }

        // People, one after the other; past the cap, how many are left out.
        Same("Mentions, none", FrenchText.Mentions(Array.Empty<ulong>()), "");
        Same("Mentions", FrenchText.Mentions(new ulong[] { 1, 2 }), "<@1> <@2>");
        Same("Mentions, one left out", FrenchText.Mentions(new ulong[] { 1, 2, 3 }, ", ", 2), "<@1>, <@2>, … et 1 autre");
        Same("Mentions, more left out", FrenchText.Mentions(new ulong[] { 1, 2, 3, 4 }, ", ", 2), "<@1>, <@2>, … et 2 autres");

        Same("OneLine", FrenchText.OneLine("  un \n\n deux\ttrois "), "un deux trois");
    }

    private static void Read()
    {
        Same("Fold", TypedText.Fold("Été à l'Œuvre"), "ete a l'œuvre");
        Same("Normalize", TypedText.Normalize("  Pizza ANANAS, l'été-2 !! "), "pizza ananas l ete 2");
        // The ligatures have no accent to take off: they are spelled out.
        Same("Words", string.Join('|', TypedText.Words("Mon CŒUR, c'est l'été-2 !")), "mon|coeur|c|est|l|ete|2");
        Same("Words, none", string.Join('|', TypedText.Words(" !? ")), "");
        foreach (var (a, b, expected) in new[] { ("", "", 0), ("", "abc", 3), ("chat", "chat", 0), ("chat", "chats", 1), ("chat", "caht", 2), ("chien", "niche", 4) })
            Same($"Distance(« {a} », « {b} »)", TypedText.Distance(a, b).ToString(), expected.ToString());
    }

    private static void Same(string what, string got, string expected)
    {
        if (got != expected) Fail($"{what}: « {got} », expected « {expected} »");
    }
}
