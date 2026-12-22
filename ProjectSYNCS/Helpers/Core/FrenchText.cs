namespace ProjectSYNCS.Helpers;

/// <summary>The small pieces every card and line is written with. Reading what people type is <see cref="TypedText"/>.</summary>
public static class FrenchText
{
    /// <summary>« 1 234 »: the thousands apart, the French way. "12400" reads as an id, "12 400" as a quantity.</summary>
    public static string Number(long n) => n.ToString("N0", AppCulture.Fr);

    /// <summary>The word that goes with a number. French counts 0 and 1 in the singular.</summary>
    public static string Plural(long n, string one, string many) => Math.Abs(n) < 2 ? one : many;

    /// <summary>« 0 jour », « 1 jour », « 1 234 jours ».</summary>
    public static string Count(long n, string one, string many) => $"{Number(n)} {Plural(n, one, many)}";

    /// <summary>« 1 jour », « 12 jours ».</summary>
    public static string Days(long n) => Count(n, "jour", "jours");

    /// <summary>« 45 min », « 3 h 05 », « 53 h 00 »: a length of time in hours, however long.</summary>
    public static string Hours(long minutes) =>
        minutes < 60 ? $"{Math.Max(0, minutes)} min" : $"{minutes / 60} h {minutes % 60:00}";

    /// <summary>The same with days past 24 hours, « 2 j 5 h »: a voice total or a Plynling's age runs into the hundreds of hours.</summary>
    public static string Duration(long minutes) =>
        minutes < 24 * 60 ? Hours(minutes) : $"{minutes / (24 * 60)} j {minutes / 60 % 24} h";

    /// <summary>« A », « A et B », « A, B et C »; empty for nothing.</summary>
    public static string JoinAnd(IEnumerable<string> items)
    {
        var all = items.ToList();
        return all.Count < 2 ? string.Concat(all) : $"{string.Join(", ", all.SkipLast(1))} et {all[^1]}";
    }

    /// <summary>
    /// People as mentions, joined by <paramref name="separator"/>. Past <paramref name="max"/> of them,
    /// « … et 3 autres » stands for the rest. Whether they ping is the sender's call (AllowedMentions).
    /// </summary>
    public static string Mentions(IEnumerable<ulong> ids, string separator = " ", int max = int.MaxValue)
    {
        var all = ids.ToList();
        var shown = string.Join(separator, all.Take(max).Select(id => $"<@{id}>"));
        return all.Count > max ? $"{shown}{separator}… et {Count(all.Count - max, "autre", "autres")}" : shown;
    }

    public static string Capitalise(string text) =>
        text.Length == 0 ? text : char.ToUpper(text[0], AppCulture.Fr) + text[1..];

    /// <summary>Every line break and run of spaces to one space, trimmed.</summary>
    public static string OneLine(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// At most <paramref name="max"/> characters, a cut shown by « … ». Never half an emoji (two
    /// chars each): Discord refuses the whole message over a lone one.
    /// </summary>
    public static string Clip(string text, int max)
    {
        if (text.Length <= max) return text;
        var cut = Math.Max(0, max - 1);
        if (cut > 0 && char.IsHighSurrogate(text[cut - 1])) cut--;
        return text[..cut].TrimEnd() + "…";
    }
}
