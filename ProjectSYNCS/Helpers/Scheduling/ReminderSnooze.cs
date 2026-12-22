using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// « dans 10 min », « demain », « plus tard » replied to one of her reminders (PersonalReminderService):
/// the same reminder again, pure. Stateless, so a restart loses nothing: her reminder is known by its
/// « -# Demandé &lt;t:…:R&gt; » footer, what it reminded is its quote, and who it was for is its leading tag
/// (in a channel; a DM is the replier's own). <see cref="Read"/> gives the text and the new time.
/// </summary>
public static partial class ReminderSnooze
{
    // Said alone (or with « encore »), a snooze of this long.
    public static readonly TimeSpan Default = TimeSpan.FromMinutes(10);

    // A reply this long is a conversation, not a snooze.
    public const int MaxReplyLength = 60;

    // The footer every reminder ends on: the contract with PersonalReminderService.
    public const string Footer = "\n-# Demandé <t:";

    [GeneratedRegex(@"^<@!?(?<id>\d+)>", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex LeadTagRegex();

    // A snooze without a time: « plus tard », « encore », « snooze », « pas maintenant ».
    [GeneratedRegex(@"^(?:(?:ok|oui|ouais|ah|oh|mince|zut|oups|merde|bon|attends?|stp|svp|syncs?|encore|re|rappelle(?:\s+moi)?|redis\s+moi|reviens|repousse|reporte)\s+)*(?:plus\s+tard|encore|snooze|pas\s+maintenant|tout\s+a\s+l\s+heure|apres|dans\s+un\s+moment|re\s*rappelle\s+moi|rappelle\s+moi|repousse|reporte)(?:\s+(?:stp|svp|syncs?|merci))*$",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex BareSnoozeRegex();

    /// <summary>Whether her message is one of her reminders.</summary>
    public static bool IsReminder(string herContent) =>
        herContent.Contains(Footer, StringComparison.Ordinal);

    /// <summary>Who her reminder pings, or null (a DM's reminder pings nobody).</summary>
    public static ulong? For(string herContent) =>
        LeadTagRegex().Match(herContent) is { Success: true } m && ulong.TryParse(m.Groups["id"].Value, out var id) ? id : null;

    /// <summary>What her reminder quoted, as it was saved (« > » taken off, « […] » kept).</summary>
    public static string Quoted(string herContent) =>
        string.Join('\n', herContent.Split('\n').Where(l => l.StartsWith("> ", StringComparison.Ordinal)).Select(l => l[2..])).Trim();

    /// <summary>
    /// The new time a reply asks for: a time it reads (« dans 20 min », « demain 9h », « à 19h »), or
    /// <see cref="Default"/> from now for a bare « plus tard ». Null: the reply is no snooze.
    /// </summary>
    public static DateTimeOffset? Read(string reply, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reply) || reply.Length > MaxReplyLength) return null;
        try
        {
            var folded = TypedText.Normalize(reply);
            reply = Spelled(reply);
            if (ChatRequest.ReadReminder(reply, nowUtc) is { Due: { } due } read
                && TypedText.Normalize(read.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries).All(SnoozeWords.Contains))
                return due;
            return BareSnoozeRegex().IsMatch(folded) ? nowUtc + Default : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // Durations said in words, which ReminderTime reads only as digits: « une demi-heure », « un quart
    // d'heure », « une heure », « cinq minutes », and « dans 5 » (minutes, said under a reminder).
    private static string Spelled(string reply)
    {
        reply = HalfHourRegex().Replace(reply, "30 min");
        reply = QuarterRegex().Replace(reply, m => m.Groups["three"].Success ? "45 min" : "15 min");
        reply = WordNumberRegex().Replace(reply, m => $"{Number(m.Groups["n"].Value)} {m.Groups["u"].Value}");
        return BareInRegex().Replace(reply, "${head}${n} min");
    }

    private static int Number(string word) => word.ToLowerInvariant() switch
    {
        "un" or "une" => 1, "deux" => 2, "trois" => 3, "quatre" => 4, "cinq" => 5, "dix" => 10, "quinze" => 15,
        "vingt" => 20, "trente" => 30, _ => 45,
    };

    [GeneratedRegex(@"\b(?:une\s+)?demi[\s-]+heure\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex HalfHourRegex();

    [GeneratedRegex(@"\b(?:(?<three>trois)\s+quarts?|un\s+quart)\s+d['’\s]?heure\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex QuarterRegex();

    [GeneratedRegex(@"\b(?<n>une?|deux|trois|quatre|cinq|dix|quinze|vingt|trente|quarante[\s-]cinq)\s+(?<u>heures?|minutes?|min|mn)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex WordNumberRegex();

    [GeneratedRegex(@"^(?<head>.*\bdans\s+)(?<n>\d{1,2})\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex BareInRegex();

    // What may sit around the time in a snooze (« ok dans 10 min stp », « encore 5 minutes »):
    // anything else makes it a sentence (« je l'ai fait demain »).
    private static readonly HashSet<string> SnoozeWords = new()
    {
        "ok", "oui", "ouais", "ah", "oh", "mince", "zut", "oups", "bon", "attends", "attend", "stp", "svp", "syncs", "sync",
        "encore", "re", "rappelle", "moi", "redis", "repousse", "reporte", "merci", "plutot", "alors", "euh", "hmm",
        "reviens", "relance", "snooze", "remets", "le", "la", "ca", "plus", "tard", "laisse", "donne", "redemande",
    };
}
