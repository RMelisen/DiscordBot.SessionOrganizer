using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Reading a reply to her morning hello's fun fact: ReactsToFact.
internal static partial class MessageCues
{
    // Struck by the fact: interest, surprise, « I didn't know », « is that true? », thanks for it.
    // Accent-stripped tokens, as TypedText.Words gives them. Bare enough to mean nothing elsewhere,
    // which is why this is only read under the hello: « wow » under the late call is not about a fact.
    private static readonly string[] _factReactionPhrases =
    {
        // Interest.
        "interessant", "interessante", "passionnant", "fascinant", "instructif", "captivant", "etonnant",
        "surprenant", "impressionnant", "hallucinant", "incroyable", "dingue", "ouf", "de ouf", "trop fou",
        "c est fou", "trop bien", "genial", "pas mal", "cool", "style", "stylax",
        "wow", "waw", "woah", "whoa", "waouh", "ouah", "wouah", "ca alors",
        // News to them.
        "je savais pas", "jsavais pas", "j savais pas", "je le savais pas", "je savais meme pas", "savais pas",
        "j en savais rien", "j ignorais", "jamais entendu", "j ai appris", "j apprends", "appris un truc",
        "en apprend", "en apprends", "bon a savoir", "bonne info", "merci pour l info", "merci pour le fun fact",
        "merci pour l anecdote", "til", "interesting", "good to know", "didn t know",
        // Doubting it.
        "c est vrai", "serieux", "sans deconner", "sans dec",
    };

    // The same, runs squashed, matched against squashed tokens: « woooow », « interessaaant ».
    private static readonly string[] _factReactionSquashed =
        _factReactionPhrases.Select(p => string.Join(' ', p.Split(' ').Select(Squash))).Distinct().ToArray();

    // Surprise that only means it when it is the whole message: « vraiment ? », « ah bon ? ».
    private static readonly HashSet<string> _factSurpriseAlone = new()
    {
        "vraiment", "serieusement", "ah bon", "ah ouais", "ah oui", "ah bah ouais",
    };

    // Struck, in emoji: an emoji-only reply has no tokens, so these are read on the raw text. Not 🤓
    // (« ok le nerd ») nor 👀 (the hello's own jabs).
    private static readonly string[] _factReactionSymbols = { "🤯", "😮", "😲", "😯", "🧐", "🧠" };

    // Narrower than _negators on purpose: « non mais c'est fou », « intéressant, non ? » and « encore
    // plus intéressant » are reactions. Three tokens before a phrase, and « pas » in the two after it
    // (« intéressant ou pas »). « moyennement intéressant » is not one either.
    private static readonly HashSet<string> _factNegators = new()
    {
        "pas", "jamais", "rien", "aucun", "aucune", "guere", "nullement", "moyen", "moyennement",
        // Their squashed forms, for the squashed pass.
        "nulement", "moyenement",
    };

    // Anywhere in the message, it isn't interest: « bof, intéressant », « osef ».
    private static readonly HashSet<string> _factDismissals = new() { "bof", "osef", "balek", "blc", "mouais", "bref" };

    // A reaction is short: past this many words, it is saying something else.
    private const int MaxFactReactionTokens = 8;

    /// <summary>
    /// Whether a short reply reacts to a fun fact (« intéressant », « je savais pas », « wow »,
    /// « sérieux ? », « ah bon ? », 🤯). Not negated (« pas intéressant », « pas ouf », « intéressant ou
    /// pas »), not dismissive (« bof »). ChatterService reads it only under a morning hello that carries
    /// a fun fact.
    /// </summary>
    public static bool ReactsToFact(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return false;
        var text = StripAddress(LinkRegex().Replace(CustomEmoteRegex().Replace(MentionMarkupRegex().Replace(content, " "), " "), " "));
        var t = TypedText.Words(text);
        if (t.Count > MaxFactReactionTokens) return false;
        var squashed = t.Select(Squash).ToList();
        if (squashed.Any(w => _factDismissals.Contains(w))) return false;
        var symbol = _factReactionSymbols.Any(content.Contains);
        if (t.Count == 0) return symbol;
        if (symbol && !t.Any(_factNegators.Contains)) return true;
        if (_factSurpriseAlone.Contains(string.Join(' ', t)) || _factSurpriseAlone.Contains(string.Join(' ', squashed)))
            return true;
        return MatchesFact(t, _factReactionPhrases) || MatchesFact(squashed, _factReactionSquashed);
    }

    private static bool MatchesFact(List<string> t, string[] phrases)
    {
        foreach (var phrase in phrases)
        {
            var length = phrase.Split(' ').Length;
            for (var i = 0; i + length <= t.Count; i++)
            {
                if (!PhraseStartsAt(t, i, phrase)) continue;
                var end = i + length;
                // « c'est vrai que t'es matinale » is about her, not the fact.
                if (phrase == "c est vrai" && end < t.Count && t[end] is "que" or "qu") continue;
                var from = Math.Max(0, i - NegationWindow);
                if (Enumerable.Range(from, i - from).Any(j => _factNegators.Contains(t[j]))) continue;
                if (Enumerable.Range(end, Math.Min(ForwardNegationWindow, t.Count - end)).Any(j => t[j] == "pas")) continue;
                return true;
            }
        }
        return false;
    }
}
