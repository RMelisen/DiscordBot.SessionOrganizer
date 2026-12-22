using System.Globalization;
using System.Text;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// Reading what people type: capitals and accents don't count, and a typo is a distance. Every reader
/// starts here and keeps its own rules on top (the punctuation that matters, the words to drop).
/// </summary>
public static class TypedText
{
    /// <summary>Lower case, accents off: « Été » reads « ete ».</summary>
    public static string Fold(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString();
    }

    /// <summary>
    /// Folded, every run of anything but a letter or digit collapsed to one space. « Pizza ANANAS !! »
    /// and « pizza ananas » are the same thing; so are « jésus » and « jesus ». A mention keeps only its
    /// digits, so it reads as the person. /rate hashes this: a change here moves every score she has given.
    /// </summary>
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        var space = false;
        foreach (var c in Fold(text))
        {
            if (!char.IsLetterOrDigit(c))
            {
                space = true;
                continue;
            }
            if (space && sb.Length > 0) sb.Append(' ');
            sb.Append(c);
            space = false;
        }
        return sb.ToString();
    }

    /// <summary>
    /// The words of <see cref="Normalize"/>, in order. The ligatures are spelled out, since they have no
    /// accent to take off: « cœur » is the word « coeur ».
    /// </summary>
    public static List<string> Words(string text) =>
        Normalize(text).Replace("œ", "oe").Replace("æ", "ae").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

    /// <summary>How many letters to add, drop or change to go from one to the other (Levenshtein). Quadratic: keep both short.</summary>
    public static int Distance(string a, string b)
    {
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            (previous, current) = (current, previous);
        }
        return previous[b.Length];
    }
}
