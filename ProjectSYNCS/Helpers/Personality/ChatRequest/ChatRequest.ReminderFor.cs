using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// A reminder for someone else (« rappelle à @Luca de sortir le chien à 18h »): who, what and when.
/// Who is one of three: <see cref="TargetIds"/> (tags, up to <see cref="ChatRequest.MaxReminderTargets"/>:
/// « à @Luca et @Léa »), <see cref="TargetName"/> (typed, one to three words: « à Luca », « à Max
/// Power »), or <see cref="Replied"/> (« rappelle-lui », the person whose message this replies to).
/// <see cref="Due"/> is null when no time was said, or when the time sits inside a « que » straight
/// after the person (« rappelle à @Luca que la game est à 21h » passes a message on now: a relay).
/// </summary>
/// <see cref="WithAsker"/>: « à @Luca et moi », the asker reminded too.
public sealed record ReminderForAsk(IReadOnlyList<ulong> TargetIds, string TargetName, bool Replied, string Text,
    DateTimeOffset? Due, bool WithAsker = false);

public static partial class ChatRequest
{
    public const int MaxReminderTargets = 5;

    // The asking verb: « rappelle / rappeler », « préviens / prévenir », « fais penser » (« fais-lui
    // penser »), « réveille », or the noun with its « pour » (« mets un rappel pour »). Not after a
    // letter: « tu te rappelles » is no ask (the target test rules it out anyway).
    [GeneratedRegex(@"(?<![\p{L}\p{N}])(?<verb>(?<noun>(?:mets?|programme[rz]?|cr[ée]e[rz]?|ajoute[rz]?|pose[rz]?|fai[st]|lance[rz]?)\s+(?:un|le)\s+(?:petit\s+)?rappel\s+(?:pour|à|a)(?=\s))|(?<rappel>rappel(?:le[rsz]?|er|ez))|pr[ée]vien[st]?|pr[ée]venir|r[ée]veill?e[rz]?|(?<penser>fai[st](?<lui>[-\s]+lui)?\s+penser))(?<rest>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderForVerbRegex();

    // The asker as the one reminded, before the verb: « rappelle-moi de rappeler à Léa… » reminds them.
    [GeneratedRegex(@"(?:rappel\w*|pr[ée]vien\w*|penser)[-\s]+(?:moi|nous)\b|(?<![\p{L}])(?:me|m['’]|nous)\s*(?:rappel|pr[ée]ven|fai)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderSelfRegex();

    // « -lui », « lui » after « rappelle »; « -le », « -la », « -lui » after « préviens ».
    [GeneratedRegex(@"^[-\s]+(?<p>lui|le|la)(?![\p{L}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderPronounRegex();

    [GeneratedRegex(@"^\s+(?:à|a)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderToRegex();

    // « moi et @Luca », « @Luca et moi »: the asker too.
    [GeneratedRegex(@"^\s*moi\s*(?:,|\bet\b)\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderMeFirstRegex();

    [GeneratedRegex(@"^\s*(?:,|\bet\b)\s*moi(?![\p{L}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderMeTooRegex();

    // A colon before what to remind (« à 18h : sortir le chien »), not inside a time (« 18:30 »).
    [GeneratedRegex(@"(?<!\d)\s*:\s*(?!\d)", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderColonRegex();

    // One or more tags: « @Luca », « @Luca et @Léa », « @A, @B et @C ».
    [GeneratedRegex(@"^\s*<@!?(?<id>\d+)>(?:\s*(?:,|\bet\b)\s*<@!?(?<id>\d+)>)*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderTagsRegex();

    // A typed name's words, three at most; trimmed in code at a link, a time or politeness.
    [GeneratedRegex(@"^\s*@?(?<w>[\p{L}\p{N}_][\p{L}\p{N}_.\-]*)(?:\s+(?<w>[\p{L}\p{N}_][\p{L}\p{N}_.\-]*)){0,2}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ReminderNameRegex();

    // What follows the verb without being someone: pronouns, determiners, everyone.
    private static readonly HashSet<string> NotSomeone = new()
    {
        "moi", "toi", "lui", "elle", "elles", "eux", "nous", "vous", "on", "tout", "tous", "toute", "toutes", "tlm", "tt",
        "le", "la", "les", "l", "un", "une", "des", "du", "ma", "mon", "mes", "ta", "ton", "tes", "sa", "son", "ses",
        "notre", "nos", "votre", "vos", "leur", "leurs", "ce", "cet", "cette", "ces", "chacun", "chacune", "personne",
        "quelqu", "quelquun", "partir", "chaque", "syncs", "sync", "de", "d", "que", "qu", "a", "au", "aux", "en", "y",
        "everyone", "here", "toi", "te", "t", "vous", "pour", "demain",
    };

    // Where a typed name stops: its link, « et », politeness.
    private static readonly HashSet<string> NameStops = new()
    {
        "de", "d", "que", "qu", "et", "stp", "svp", "steuplait", "sil", "please", "plz", "syncs", "sync", "aussi", "encore",
        "a", "au", "pour", "dans", "ce", "cette", "ces", "le", "la", "les", "l", "un", "une",
    };

    private static readonly HashSet<string> ReminderLinks = new() { "de", "d", "que", "qu" };

    /// <summary>
    /// « rappelle à @Luca de sortir le chien à 18h », « rappelle à Luca demain 9h d'appeler sa mère »,
    /// « préviens @Luca à 21h que la game commence », « fais penser à Léa de voter ce soir », « rappelle
    /// Luca de… » (a link right after), « rappelle-lui de… » (a reply): a reminder for someone else, or
    /// null when the message names nobody to remind. The time may sit anywhere (« à 18h, rappelle à
    /// Luca de… »). Not when the asker is the one reminded (« rappelle-moi de rappeler à Léa… »).
    /// </summary>
    public static ReminderForAsk? ReadReminderFor(string content, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxLength) return null;
        try
        {
            if (ReminderForVerbRegex().Match(content) is not { Success: true } m) return null;
            if (ReminderSelfRegex().IsMatch(content[..m.Index])) return null;
            var isRappel = m.Groups["rappel"].Success;
            var isPenser = m.Groups["penser"].Success;
            var isNoun = m.Groups["noun"].Success;
            var rest = m.Groups["rest"].Value;
            var withAsker = false;

            var skipped = string.Empty;

            var ids = new List<ulong>();
            var name = string.Empty;
            var replied = m.Groups["lui"].Success;
            var mustLink = false;
            string after;

            if (!replied && !isNoun && ReminderPronounRegex().Match(rest) is { Success: true } p
                && (isRappel ? p.Groups["p"].Value.Equals("lui", StringComparison.OrdinalIgnoreCase) : !isPenser))
            {
                replied = true;
                rest = rest[p.Length..];
            }

            if (replied)
            {
                after = rest;
                mustLink = true;
            }
            else
            {
                // « rappelle demain 9h à Luca de… »: a time between the verb and the person is kept for
                // the date and stepped over. After the pronoun test: « préviens-la à 20h ».
                if (!isNoun && SkipLeadingWhen(rest, nowUtc) is { } past)
                {
                    skipped = rest[..past];
                    rest = rest[past..];
                }

                if (isNoun) { }
                else if (ReminderToRegex().Match(rest) is { Success: true } to)
                {
                    rest = rest[to.Length..];
                    // « fais penser à acheter du pain »: what to think of, unless what to remind follows.
                    if (isPenser) mustLink = true;
                }
                // « fais penser » needs its « à »; « rappelle » without one is « call back » unless a
                // link follows the person straight away (« rappelle Luca de… »).
                else if (isPenser) return null;
                else if (isRappel) mustLink = true;
                else rest = " " + rest.TrimStart();

                if (ReminderMeFirstRegex().Match(rest) is { Success: true } meFirst)
                {
                    withAsker = true;
                    rest = " " + rest[meFirst.Length..];
                }

                if (ReminderTagsRegex().Match(rest) is { Success: true } tags)
                {
                    foreach (Capture c in tags.Groups["id"].Captures)
                        if (ulong.TryParse(c.Value, out var id) && !ids.Contains(id)) ids.Add(id);
                    if (ids.Count > MaxReminderTargets) return null;
                    after = rest[tags.Length..];
                }
                else
                {
                    if (ReadTypedName(rest, nowUtc) is not { } typed) return null;
                    (name, after) = typed;
                    if (ReminderMeTooRegex().Match(after) is { Success: true } meName)
                    {
                        withAsker = true;
                        after = after[meName.Length..];
                    }
                    // A name must be followed by what to remind (after a time, maybe) or by nothing:
                    // « rappelle à Luca sortir le chien » names nobody she can be sure of.
                    // After the noun, what to remind is needed: « un rappel pour acheter du pain » is for the asker.
                    if (!OpensOnLink(after, nowUtc, allowEnd: !mustLink && !isNoun, pour: isNoun)) return null;
                }
                if (ReminderMeTooRegex().Match(after) is { Success: true } meToo)
                {
                    withAsker = true;
                    after = after[meToo.Length..];
                }
            }

            var trimmed = after.TrimStart(' ', ',', '\t', '\n', ':');
            if (trimmed.StartsWith("et ", StringComparison.OrdinalIgnoreCase)) return null;
            // « fais-lui penser à voter »: after « penser », « à » opens what to remind too.
            if (mustLink && !OpensOnLink(after, nowUtc, allowEnd: false, allowWhen: !isRappel || replied, penser: isPenser && replied))
                return null;

            // What: after the person, behind the asking verb, so its head ends at the link. When: the
            // whole message, so a time said before the verb counts too.
            var what = ReadReminder("rappelle " + trimmed, nowUtc);
            var due = ReadReminder(content[..m.Index] + " rappelle " + skipped + " " + trimmed, nowUtc).Due
                      ?? ReadReminder("rappelle " + skipped, nowUtc).Due ?? what.Due;
            var said = trimmed.StartsWith("que ", StringComparison.OrdinalIgnoreCase)
                       || trimmed.StartsWith("qu'", StringComparison.OrdinalIgnoreCase)
                       || trimmed.StartsWith("qu’", StringComparison.OrdinalIgnoreCase);
            return new ReminderForAsk(ids, name, replied, what.Text, said ? null : due, withAsker);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether the message asks for a reminder for someone else at a time (« rappelle à @Luca de
    /// sortir le chien à 18h »): a relay leaves it to the request, and the request reads it as a
    /// reminder whatever else it names (« de voter ce soir » is no poll, no `/tonight`). Shape only.
    /// </summary>
    public static bool RemindsSomeoneLater(string content) =>
        ReadReminderFor(content, DateTimeOffset.UtcNow) is { Due: not null };

    // The typed name opening text: its words up to a link, « et », politeness or a time, and what
    // follows it. Null when the first word is nobody (« moi », « tout », « 18h », « midi »).
    private static (string Name, string After)? ReadTypedName(string text, DateTimeOffset nowUtc)
    {
        if (ReminderNameRegex().Match(text) is not { Success: true } m) return null;
        var words = m.Groups["w"].Captures.Cast<Capture>().ToList();
        var kept = 0;
        for (; kept < words.Count; kept++)
        {
            var norm = FrenchDate.Clean(words[kept].Value).Replace(" ", "");
            if (kept == 0 && (norm.Length < 2 || NotSomeone.Contains(norm) || !norm.Any(char.IsLetter))) return null;
            if (kept > 0 && NameStops.Contains(norm)) break;
            // « Luca demain », « Léa dans 2h », « Max ce soir »: the time ends the name. « Sam » alone is a name.
            if (AmbiguousAlone.Contains(norm)) continue;
            var pair = kept + 1 < words.Count ? $"{words[kept].Value} {words[kept + 1].Value}" : null;
            if (IsWhen(words[kept].Value, nowUtc) || (kept > 0 && pair is not null && IsWhen(pair, nowUtc)))
            {
                if (kept == 0) return null;
                break;
            }
        }
        var last = words[kept - 1];
        return (text[words[0].Index..(last.Index + last.Length)], text[(last.Index + last.Length)..]);
    }

    private static bool IsWhen(string text, DateTimeOffset nowUtc) =>
        ReminderTime.Parse(text, nowUtc) is not null
        || FrenchDate.Parse(text, nowUtc, SessionTime.DefaultHour, SessionTime.DefaultHour) is not null;

    // Whether text, past a leading time when allowed (« demain 9h de… »), opens on « de », « d' »,
    // « que », « qu' » (« à » too after « fais-lui penser ») — or holds nothing but politeness, when allowEnd.
    private static bool OpensOnLink(string text, DateTimeOffset nowUtc, bool allowEnd, bool allowWhen = true, bool penser = false,
        bool pour = false)
    {
        // « à 18h : sortir le chien »: the colon is the link.
        var (clean, words) = Words(ReminderColonRegex().Replace(text, " de ", 1));
        var i = 0;
        if (allowWhen && FindWhen(clean, words, w => ReminderTime.Parse(w, nowUtc)) is { First: 0 } when) i = when.Last + 1;
        while (i < words.Count && words[i].Norm is "stp" or "svp" or "steuplait" or "please" or "plz") i++;
        if (i >= words.Count) return allowEnd;
        return ReminderLinks.Contains(words[i].Norm) || (penser && words[i].Norm == "a") || (pour && words[i].Norm == "pour");
    }

    // Where a time opening text ends (« demain 9h » in « demain 9h à Luca de… »), or null when text
    // doesn't open on one. Only when nothing before its end is markup: positions are the cleaned text's.
    private static int? SkipLeadingWhen(string text, DateTimeOffset nowUtc)
    {
        var (clean, words) = Words(text);
        if (FindWhen(clean, words, w => ReminderTime.Parse(w, nowUtc)) is not { First: 0 } when) return null;
        var end = words[when.Last].End;
        return end <= text.Length && clean[..end] == text[..end] ? end : null;
    }
}
