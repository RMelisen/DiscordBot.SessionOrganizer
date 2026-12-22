namespace ProjectSYNCS.Helpers;

// Does a chat message answer an open quiz question? Pure, so it can be checked without a
// gateway.
//
// Forgiving where people really type differently, and strict where forgiveness would let
// someone win without knowing:
//
// - **Case, accents, punctuation and spacing don't count.** "Pétrichor !" and "petri chor"
//   both match "pétrichor": the comparison runs on accent-stripped letters and digits, with
//   the spaces squashed out of both sides.
// - **The answer may sit inside a sentence** ("je pense que c'est backrub non ?"), as long
//   as the rest is filler. More than MaxExtraWords other words and the message is a list of
//   guesses, not an answer: « mario luigi peach bowser » must not win "Luigi".
// - **Typos** are tolerated by length: none under 5 letters (a one-letter slip on "link" is
//   another word), one from 5, two from 10. Never on an answer holding a digit ("h2o").
//
// Authoring rule this relies on (see QuizBank): an open question's answer space is too big
// to brute-force. Years, small numbers and yes/no are multiple choice.
public static class QuizAnswer
{
    /// <summary>How many non-filler words a message may carry besides the answer.</summary>
    public const int MaxExtraWords = 2;

    // Words that say nothing about which answer was meant. Accent-stripped, lowercase,
    // as TypedText.Words gives them ("c'est" arrives as "c" + "est").
    private static readonly HashSet<string> Filler = new(StringComparer.Ordinal)
    {
        "je", "j", "pense", "crois", "dirais", "dis", "que", "qu", "c", "est", "ce", "cest", "ca",
        "sont", "serait", "non", "oui", "euh", "heu", "hmm", "bah", "ben", "alors", "peut", "etre",
        "le", "la", "les", "l", "un", "une", "des", "de", "du", "d", "en", "a", "au", "aux",
        "the", "an", "it", "is", "its", "reponse", "facile", "trop", "ez", "lol", "mdr",
    };

    // Stripped from the front of an accepted answer, so "le Vatican" is stored naturally
    // and still matches a bare "vatican".
    private static readonly HashSet<string> Articles = new(StringComparer.Ordinal)
    {
        "le", "la", "les", "l", "un", "une", "des", "the", "a", "an",
    };

    /// <summary>
    /// Whether <paramref name="message"/> gives one of <paramref name="accepted"/>.
    /// </summary>
    public static bool Matches(string message, IReadOnlyList<string> accepted)
    {
        var words = TypedText.Words(message);
        if (words.Count == 0) return false;

        foreach (var answer in accepted)
        {
            var target = TypedText.Words(answer);
            while (target.Count > 1 && Articles.Contains(target[0])) target.RemoveAt(0);
            if (target.Count == 0) continue;

            if (Contains(words, target)) return true;
        }
        return false;
    }

    // Slides a window of one to (answer words + 1) message words, squashed together, over
    // the message; a window within tolerance of the squashed answer is a hit, provided the
    // words outside it are mostly filler.
    private static bool Contains(List<string> words, List<string> target)
    {
        var squashed = string.Concat(target);
        var tolerance = ToleranceFor(squashed);
        var maxWindow = Math.Min(words.Count, target.Count + 1);

        for (var size = 1; size <= maxWindow; size++)
        {
            for (var start = 0; start + size <= words.Count; start++)
            {
                var window = string.Concat(words.Skip(start).Take(size));
                if (Math.Abs(window.Length - squashed.Length) > tolerance) continue;
                if (TypedText.Distance(window, squashed) > tolerance) continue;

                var extra = words
                    .Where((_, i) => i < start || i >= start + size)
                    .Count(w => !Filler.Contains(w));
                if (extra <= MaxExtraWords) return true;
            }
        }
        return false;
    }

    private static int ToleranceFor(string squashed)
    {
        if (squashed.Any(char.IsDigit)) return 0;
        if (squashed.Length >= 10) return 2;
        if (squashed.Length >= 5) return 1;
        return 0;
    }
}
