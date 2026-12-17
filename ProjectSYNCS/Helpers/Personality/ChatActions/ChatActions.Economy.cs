using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// « donne 50 cailloux à @Luca » read (<see cref="ChatActions.ReadPay"/>): how many, and to whom: a tag
/// (<see cref="TargetTag"/>), the person replied to (« file-lui 50 cailloux », <see cref="ToReplied"/>),
/// her (« donne-toi… », <see cref="ToHer"/>, refused by the caller), or a typed name
/// (<see cref="TargetName"/>, matched by the caller against the server, MemberName).
/// </summary>
public sealed record PayAsk(long Amount, ulong? TargetTag, string TargetName, bool ToHer, bool ToReplied);

// The cailloux, asked in chat: /daily claimed at once, /pay offered behind a button.
public static partial class ChatActions
{
    private const string DailyThing = @"(?:daily|recompense du jour|recompense quotidienne|recompense journaliere|cailloux du jour|bonus du jour|bonus quotidien)";

    // « daily », « mon daily stp », « donne-moi mon daily », « je récupère mes cailloux du jour »,
    // « tu peux me donner mon daily ? ». Not « j'ai pris mon daily » (done), « le daily c'est quoi ? ».
    [GeneratedRegex(@"^(?:et\s+)?(?:(?:mon|ma|mes|le|la)\s+)?(?:daily|" + DailyThing + @")(?:\s+(?:stp|svp|please|steuplait|merci|syncs?|du jour|maintenant|vite|please))*$|^(?:claim|claime|fais|fait|valide)\s+(?:mon\s+|le\s+)?daily(?:\s+(?:stp|svp|please|merci|syncs?))*$|\b(?:donne|file|envoie|balance|passe|redonne|reclame|recupere|prends|prend)\s+(?:moi\s+)?(?:mon|ma|mes|le|la)\s+" + DailyThing + @"\b|\b(?:je\s+(?:prends|recupere|reclame|recolte|touche|veux|voudrais|peux avoir|viens chercher|viens prendre|viens recuperer|viens reclamer)|j\s+(?:prends|recupere|reclame))\s+(?:mon|ma|mes|le|la)\s+" + DailyThing + @"\b|" + AskHer + @"(?:donner|filer|envoyer|passer|reclamer|recuperer)\s+(?:mon|ma|mes|le|la)\s+" + DailyThing + @"\b",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex DailyRegex();

    private const string PayVerb = @"(?<v>donne|file|envoie|passe|verse|transfere|refile|offre|paie|paye|rembourse|vire|donner|filer|envoyer|passer|verser|transferer|refiler|offrir|payer|rembourser|virer)";
    // Who asks: her (« tu peux… », or the message opening on the verb), or a wish (« je veux donner… »).
    private const string PayLead = @"(?:" + AskHer + @"|^(?:je\s+(?:veux|voudrais)|j\s+aimerais|j\s+voudrais)\s+)";
    private const string PayAmount = @"(?<n>\d{1,6})\s*(?<c>cailloux|caillou|c|pebbles|pieces)?";
    private const string PayTail = @"(?:\s+(?:de ma part|stp|svp|s il te plait|steuplait|merci|syncs?|pour moi|direct|maintenant))*$";
    private const string PayWho = @"(?<who>tag\d+|lui|toi|moi|[a-z][a-z0-9]*(?:\s+[a-z][a-z0-9]*){0,2}?)";

    // « donne 50 cailloux à @Luca », « tu peux envoyer 100 cailloux à Léa de ma part ? ».
    [GeneratedRegex(PayLead + PayVerb + @"\s+(?:de ma part\s+)?" + PayAmount + @"\s+(?:de ma part\s+)?(?:a|pour)\s+" + PayWho + PayTail,
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex PayToRegex();

    // « paie @Luca 50 », « file-lui 50 cailloux », « tu peux lui donner 50 cailloux ? ».
    // « paie Luca 50 », « rembourse Léa 40 »: a typed name before the amount, for paying verbs only.
    // « fais un virement de 50 cailloux à Luca ».
    [GeneratedRegex(PayLead + @"(?:" + PayVerb + @"\s+(?<who>tag\d+|lui)|(?<who>lui)\s+" + PayVerb + @"|(?<v>paie|paye|rembourse|payer|rembourser)\s+(?<who>[a-z][a-z0-9]*))\s+" + PayAmount + PayTail + @"|^(?:fais|fait|faire|envoie)\s+(?:un\s+)?(?<v>virement)\s+de\s+" + PayAmount + @"\s+(?:a|pour)\s+" + PayWho + PayTail,
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex PayWhoFirstRegex();

    // Not a person: « donne 50 cailloux à tout le monde », « à la banque ».
    private static readonly HashSet<string> NotPayee = new()
    {
        "un", "une", "le", "la", "les", "des", "du", "mon", "ma", "mes", "ton", "ta", "tes", "son", "sa", "ses", "tout",
        "tous", "toutes", "chacun", "chacune", "quelqu", "quelqun", "personne", "eux", "elle", "elles", "nous", "vous",
        "qui", "quoi", "ce", "cette", "ces",
    };

    /// <summary>« donne 50 cailloux à @Luca »: the amount and who, or null. The asker gives, from their
    /// own cailloux; « donne-moi… » (to the asker) is not a payment.</summary>
    public static PayAsk? ReadPay(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            var text = FoldTags(content);
            var m = PayToRegex().Match(text);
            if (!m.Success) m = PayWhoFirstRegex().Match(text);
            if (!m.Success) return null;

            // A number alone is cailloux for a payment verb, or given to a tag or « lui »: « envoie 2 à
            // Luca » says nothing, « donne 50 à @Luca » and « file-lui 50 » do.
            var verb = m.Groups["v"].Value;
            var who0 = m.Groups["who"].Value.Trim();
            if (!m.Groups["c"].Success && !verb.StartsWith("pai", StringComparison.Ordinal)
                && !verb.StartsWith("pay", StringComparison.Ordinal) && !verb.StartsWith("rembours", StringComparison.Ordinal)
                && verb != "virement" && who0 != "lui" && TagId(who0) is null)
                return null;
            if (!long.TryParse(m.Groups["n"].Value, out var amount) || amount <= 0) return null;

            var who = m.Groups["who"].Value.Trim();
            if (who == "moi") return null;
            if (who == "toi") return new PayAsk(amount, null, string.Empty, true, false);
            if (who == "lui") return new PayAsk(amount, null, string.Empty, false, true);
            if (TagId(who) is { } tag) return new PayAsk(amount, tag, string.Empty, false, false);
            var first = who.Split(' ')[0];
            if (NotPayee.Contains(first) || who.Length < 2 || first is "toi" or "moi") return null;
            return new PayAsk(amount, null, who, false, false);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }
}
