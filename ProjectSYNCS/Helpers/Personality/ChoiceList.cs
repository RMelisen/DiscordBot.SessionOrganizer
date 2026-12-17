using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// A pick among several, pure: « choisis entre Valo, LoL et CS », « tire au sort entre @A, @B et @C »,
/// « Valo, LoL ou CS ? ». Two options need the lead verb (« choisis entre X et Y »); the bare « X ou
/// Y ? » is MessageCues.ReadChoice's. Options are kept as written, tags included (the caller mutes
/// them): drawing a name among the people tagged is the same pick.
/// </summary>
public static partial class ChoiceList
{
    public const int MaxOptions = 10;
    private const int MaxOptionWords = 5;
    private const int MaxOptionLength = 60;

    // « choisis entre », « tire au sort entre », « pioche pour moi entre », « départage ».
    [GeneratedRegex(@"^(?:(?:hey|eh|oh|yo|allez|bon|alors|ok|dis)\s+)?(?:syncs?\b[\s,:!]*)?(?:(?:tu\s+peux|peux[\s-]tu|tu\s+pourrais)\s+)?(?:choisi[srt]?|choisir|tire|tirer|pioche|piocher|d[ée]signe|d[ée]signer|d[ée]cide|d[ée]cider)(?:\s+(?:au\s+sort|au\s+hasard|pour\s+moi|pour\s+nous|quelqu['’]un|qqn|un|une|lequel|laquelle|qui))*\s+entre\s+(?<list>.+?)[\s?!.]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, matchTimeoutMilliseconds: 200)]
    private static partial Regex LeadRegex();

    // « choisis : Valo, LoL ou CS », « on joue à quoi : Valo, LoL ou CS ? », « tu choisis quoi entre
    // Valo et LoL ? »: a list after a colon whose head picks or asks which, never a vote's.
    [GeneratedRegex(@"^(?<head>[^:]{1,60}?)\s*:\s*(?<list>[^:?!;]+?)[\s?!.]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, matchTimeoutMilliseconds: 200)]
    private static partial Regex ColonRegex();

    [GeneratedRegex(@"\b(?:choisis|choisi|choisit|choisir|tire\s+au\s+sort|pioche|d[ée]signe|quoi|quel|quelle|lequel|laquelle)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex PickHeadRegex();

    [GeneratedRegex(@"\b(?:sondage|vote|votes|voter|poll)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex VoteRegex();

    [GeneratedRegex(@"^(?:(?:hey|eh|oh|yo|allez|bon|alors|ok|dis)\s+)?(?:syncs?\b[\s,:!]*)?(?:tu\s+)?(?:choisi[srt]?|prends?|prendrais)\s+(?:quoi|qui|lequel|laquelle)\s+entre\s+(?<list>.+?)[\s?!.]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, matchTimeoutMilliseconds: 200)]
    private static partial Regex WhichRegex();

    // « Valo, LoL ou CS ? »: a list with commas, closed by « ou » and a question mark.
    [GeneratedRegex(@"^(?:(?:alors|bon|du coup|bref|dis|dis[\s-]moi|syncs?)[\s,]+)?(?<list>[^?;!:]+,[^?;!:]+\sou\s[^?;!:,]+?)\s*\?[\s?!]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline, matchTimeoutMilliseconds: 200)]
    private static partial Regex BareRegex();

    [GeneratedRegex(@"\s*,\s*(?:et\s+|ou\s+)?|\s+(?:et|ou)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex SplitRegex();

    [GeneratedRegex(@"<a?:\w+:\d+>", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex CustomEmoteRegex();

    // An option opening on these is a sentence (« tu préfères quel jeu, X ou Y ? »), a question word
    // anywhere asks something else, « moi » or « toi » is taking sides (TakeSides).
    private static readonly HashSet<string> NotOptionStart = new(StringComparer.OrdinalIgnoreCase)
    {
        "tu", "t", "vous", "je", "j", "on", "il", "elle", "ils", "elles", "c", "ca", "ça", "est", "mais", "sinon",
        "pas", "non", "rien", "autre", "moi", "toi",
    };
    private static readonly HashSet<string> QuestionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "qui", "quoi", "quel", "quelle", "quels", "quelles", "comment", "pourquoi", "quand", "combien", "lequel", "laquelle",
    };

    /// <summary>The options, two or more after a lead verb, three or more bare; else null.</summary>
    public static IReadOnlyList<string>? Read(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > 400) return null;
        try
        {
            var text = CustomEmoteRegex().Replace(content, " ").Trim();
            int min;
            Match m;
            if ((m = LeadRegex().Match(text)).Success || (m = WhichRegex().Match(text)).Success) min = 2;
            else if ((m = BareRegex().Match(text)).Success) min = 3;
            else if ((m = ColonRegex().Match(text)).Success && PickHeadRegex().IsMatch(m.Groups["head"].Value)
                     && !VoteRegex().IsMatch(text)) min = 2;
            else return null;

            var options = SplitRegex().Split(m.Groups["list"].Value)
                .Select(o => o.Trim(' ', '«', '»', '"', '\'', '*', '_')).Where(o => o.Length > 0).ToList();
            if (options.Count < min || options.Count > MaxOptions) return null;
            foreach (var option in options)
            {
                var words = option.Split(new[] { ' ', '\'', '’' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > MaxOptionWords || option.Length > MaxOptionLength || NotOptionStart.Contains(words[0])
                    || words.Any(QuestionWords.Contains)) return null;
            }
            if (options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count) return null;
            return options;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    /// <summary>The options not picked, quoted as one phrase: « LoL », « CS » et « Valo ».</summary>
    public static string Others(IReadOnlyList<string> options, int picked)
    {
        var rest = options.Where((_, i) => i != picked).Select(o => $"« {o} »").ToList();
        return rest.Count == 1 ? rest[0] : string.Join(", ", rest.Take(rest.Count - 1)) + " et " + rest[^1];
    }
}
