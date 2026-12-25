using System.Text;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Scoring a message's mood, and the small reads beside it (shouting, « quoi », energy drinks).
internal static partial class MessageCues
{
    /// <summary>
    /// Whether what is said to her is an insult: a mean reading, let through when it is really one of these.
    /// <list type="bullet">
    /// <item>Calling her a liar (« t'es une menteuse », « pourquoi tu mens ? »): short and aimed at her it is
    /// teasing, and Disbelief answers it, from Papa too, whose mean pool would take it as hurt. A longer insult
    /// stays one (Disbelief is six words at most).</item>
    /// <item>Feeling down or grieving, when it speaks to nobody: « journée de merde » swears at the day, « j'en ai marre de
    /// toi » at her.</item>
    /// <item>A relay: the words are someone else's, and she refuses to carry an insult rather than roast the one
    /// who asked.</item>
    /// <item>Asking whether she hates them, or whether they are ugly: a worry, answered.</item>
    /// </list>
    /// </summary>
    public static bool IsMean(MessageMood mood, string content)
    {
        if (mood.Emotion != EmotionKind.Mean) return false;
        var intent = ReadIntent(content);
        return intent is not (ChatIntent.Disbelief or ChatIntent.Relay or ChatIntent.DoYouLoveMe or ChatIntent.RateMe)
               && !(intent is ChatIntent.Down or ChatIntent.Grief && !SpeaksToSomeone(content));
    }

    /// <summary>The same, from the text alone.</summary>
    public static bool IsMean(string content) => IsMean(Analyze(content), content);

    /// <summary>
    /// Reads a message: which emotion it carries, and whether it also greets. Mean
    /// wins a tie with Nice, preserving the rule that one nasty word cancels a kind
    /// reading — but now by margin rather than absolutely, so "super nul" reads mean
    /// while "merci, t'es pas nulle" reads nice.
    /// </summary>
    public static MessageMood Analyze(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return MessageMood.Neutral;

        // Elongation is squashed so "nuuuul" still matches "nul", while the fact
        // that it *was* elongated survives as an emphasis signal below.
        var tokens = TypedText.Words(content).Select(Shorten).ToList();
        var (youAreNice, youAreMean) = YouAreScore(tokens);

        var nice = ScoreWords(tokens, _niceCueSet)
                 + ScorePhrases(tokens, _nicePhrases)
                 + ScoreSymbols(content, _niceSymbols, NiceSymbolWeight)
                 + ScoreEmoteIds(content, _niceEmoteIds, NiceSymbolWeight)
                 + PraiseOpenerScore(tokens)
                 + youAreNice;

        var mean = ScoreWords(tokens, _meanCueSet)
                 + ScorePhrases(tokens, _meanPhrases)
                 + ScoreSymbols(content, _meanSymbols, MeanSymbolWeight)
                 + youAreMean;

        var emphasis = Emphasis(content);
        if (nice > 0) nice += emphasis;
        if (mean > 0) mean += emphasis;

        // A greeting is a speech act, not a mood: it rides alongside whatever
        // emotion the message carries. Callers that want the old "a mean word
        // cancels the greeting" behaviour check the emotion themselves.
        var greeting = ScoreWords(tokens, _greetingCueSet) > 0
                       || content.Contains(GreetingEmoteId)
                       || IsShortGreeting(tokens);

        if (mean >= Threshold && mean >= nice) return new MessageMood(EmotionKind.Mean, greeting);
        if (nice >= Threshold) return new MessageMood(EmotionKind.Nice, greeting);

        return new MessageMood(EmotionKind.None, greeting);
    }

    // « Stylé le glitch »: a praise adjective opening the message, right before a
    // determiner, is the exclamative compliment. The adjective already scored weak in
    // ScoreWords; this adds the other weak half, so the pattern alone reaches the
    // threshold while « c'est pas mon style le soir » stays below it.
    private static double PraiseOpenerScore(List<string> tokens)
    {
        var i = 0;
        while (i < tokens.Count && Matches(tokens[i], _praiseOpenerLead)) i++;
        if (i + 1 >= tokens.Count) return 0;

        return Matches(tokens[i], _praiseOpeners) && _praiseOpenerDeterminers.Contains(tokens[i + 1])
            ? WeakWeight
            : 0;
    }

    // Sums the weight of every un-negated cue in the message.
    private static double ScoreWords(List<string> tokens, HashSet<string> cues)
    {
        double score = 0;

        for (int i = 0; i < tokens.Count; i++)
        {
            if (!Matches(tokens[i], cues)) continue;
            if (IsNegated(tokens, i) || IsPlea(tokens, i) || DislikesAThing(tokens, i)) continue;

            score += IsWeak(tokens[i]) ? WeakWeight : StrongWeight;
        }

        return score;
    }

    // « sois gentille », « un peu de respect », « tout doux »: asked of her, or telling her off, not praise.
    private static bool IsPlea(List<string> tokens, int i) =>
        i > 0 && (tokens[i - 1] is "sois" or "soyez" or "soit"
                  || (tokens[i - 1] == "de" && tokens[i] == "respect")
                  || (tokens[i - 1] is "tout" or "toute" && tokens[i] is "doux" or "douce"));

    // « je déteste ce jeu », « il déteste le poisson », « je hais les araignées »: a dislike told, no insult to
    // her and nothing for /shame. An insult when it is hers (« je déteste ta voix »), her (« ce bot ») or a
    // person (« ce mec »); someone's name after the verb stays one too.
    private static bool DislikesAThing(List<string> tokens, int i)
    {
        if (tokens[i] is not ("deteste" or "hais") || tokens.Any(_secondPerson.Contains)) return false;
        var at = i + 1;
        while (at < tokens.Count && tokens[at] is "trop" or "vraiment" or "tellement" or "tous" or "toutes" or "grave" or "bien") at++;
        if (at >= tokens.Count) return false;
        if (tokens[at] is "noel" or "halloween" or "ca" or "quand") return true;
        return at + 1 < tokens.Count
               && tokens[at] is "ce" or "cet" or "cette" or "ces" or "le" or "la" or "les" or "l" or "mon" or "ma" or "mes" or "un" or "une"
               && !_someoneDisliked.Contains(tokens[at + 1]);
    }
    private static readonly HashSet<string> _someoneDisliked = new()
    {
        "bot", "bots", "robot", "ia", "machine", "mec", "meuf", "gars", "fille", "type", "garce", "gamin", "gamine", "personne",
    };

    // A cue matches on the token as written, or on the token with every repeated
    // letter squashed — so both "gentilllle" (-> "gentille") and "nuuuul"
    // (-> "nuul" -> "nul") land on their cue.
    private static bool Matches(string token, HashSet<string> cues) =>
        cues.Contains(token) || cues.Contains(Squash(token));

    private static bool IsWeak(string token) =>
        _weakCues.Contains(token) || _weakCues.Contains(Squash(token));

    // True when a negator sits within NegationWindow tokens before position i, or —
    // for a verb cue only — within ForwardNegationWindow tokens after it.
    private static bool IsNegated(List<string> tokens, int i)
    {
        var from = Math.Max(0, i - NegationWindow);
        for (int j = from; j < i; j++)
            if (IsNegatorAt(tokens, j)) return true;

        if (!_verbCues.Contains(tokens[i]) && !_verbCues.Contains(Squash(tokens[i])))
            return false;

        var to = Math.Min(tokens.Count - 1, i + ForwardNegationWindow);
        for (int j = i + 1; j <= to; j++)
            if (IsNegatorAt(tokens, j)) return true;

        return false;
    }

    // Negators get the same squashed match as cues do: people stretch "paaas" at
    // least as often as they stretch the word being negated, and missing the
    // negator is the expensive direction — it turns "c'est paaas nul" into an insult.
    private static bool IsNegator(string token) =>
        _negators.Contains(token) || _negators.Contains(Squash(token));

    // « la plus belle », « le plus fort », « en plus t'es nulle », « de plus en plus nul »: « plus »
    // after an article or « en »/« de » is a superlative or an addition, not « ne… plus ». Without
    // this, « tu es la plus belle » read as negated praise.
    private static readonly HashSet<string> _plusNotNegatingAfter = new()
    {
        "au", "aux", "beaucoup", "bien", "de", "des", "du", "en", "encore", "l", "la", "le", "les",
    };

    private static bool IsNegatorAt(List<string> tokens, int j) =>
        IsNegator(tokens[j])
        && !(j > 0 && Squash(tokens[j]) == "plus" && _plusNotNegatingAfter.Contains(tokens[j - 1]));

    // What cancels a phrase: a bare negator right before it — « pas trop bien », « pas bien joué »,
    // « c'est pas n'importe quoi ». Not « non » (« non de rien » thanks) nor « sans » (« sans souci »
    // is itself a phrase), and nothing after it: phrases are idiomatic enough to skip the rest.
    private static readonly HashSet<string> _phraseNegators = new() { "jamais", "pas", "plus" };

    // Each phrase scores once, when it occurs somewhere not cancelled. Matched on whole tokens, as
    // written or with every repeat squashed on both sides, so "taaa gueule" lands on "ta gueule".
    private static double ScorePhrases(List<string> tokens, string[] phrases)
    {
        if (tokens.Count < 2) return 0;
        return phrases.Count(p => HasUncancelledPhrase(tokens, p)) * PhraseWeight;
    }

    private static bool HasUncancelledPhrase(List<string> tokens, string phrase)
    {
        for (var i = 0; i < tokens.Count; i++)
        {
            if (!PhraseStartsAt(tokens, i, phrase)) continue;
            // « envie de rien », « peur de rien »: no « you're welcome ».
            if (phrase == "de rien" && i > 0 && _notWelcomeAfter.Contains(tokens[i - 1])) continue;
            // « tu m'énerves pas »: the « ne » dropped, the negator lands after the verb.
            if (phrase.StartsWith("tu m") && i + phrase.Split(' ').Length is var next && next < tokens.Count
                && (tokens[next] is "pas" or "jamais" || (tokens[next] == "plus" && !(next + 1 < tokens.Count && tokens[next + 1] == "que"))))
                continue;
            var cancelled = i > 0
                            && (_phraseNegators.Contains(tokens[i - 1]) || _phraseNegators.Contains(Squash(tokens[i - 1])))
                            && IsNegatorAt(tokens, i - 1);
            if (!cancelled) return true;
        }

        return false;
    }

    private static readonly HashSet<string> _notWelcomeAfter = new()
    {
        "besoin", "envie", "manque", "parle", "parlent", "parti", "partie", "partir", "peur", "rien", "sert", "vient",
    };

    // ---- Said to the listener ---------------------------------------------------
    // « t'es trop forte », « tu es la plus belle », « t'es une star », « t'es conne », « t'es une
    // merde »: describing the listener, a weak adjective is no longer ambiguous (« forte » is not a
    // boss, « conne » not a pity), and some nouns that are nothing alone become praise or an insult.
    // A weak cue there counts in full (the missing StrongWeight − WeakWeight is added), a frame word
    // counts StrongWeight, a strong cue already did. Once per side per message.

    // What opens the description. « tes » is also the possessive (« tes réponses »), harmless: a noun
    // that is no cue ends the run with nothing found.
    private static readonly string[] _youAreLeads =
    {
        "t es", "tu es", "tes", "t etais", "tu etais", "vous etes", "c est toi", "t as l air", "tu as l air",
        "je te trouve", "j te trouve", "jte trouve", "syncs est", "sync est",
        "you are", "you re", "youre", "ur", "u r",
    };

    // What may sit between the lead and the word: intensifiers, determiners, the « bot » in « t'es mon
    // bot préféré ». « plus » only as a superlative (IsNegatorAt): « t'es plus drôle » is negation.
    private static readonly HashSet<string> _youAreFillers = new()
    {
        "a", "an", "absolument", "assez", "bien", "bot", "carrement", "completement", "deja", "fille", "franchement",
        "grave", "gros", "grosse", "hyper", "ia", "juste", "l", "la", "le", "ma", "meme", "meuf", "mon", "petit",
        "petite", "plus", "plutot", "qu", "quand", "really", "robot", "sacre", "sacree", "sale", "si", "so", "such", "the", "tellement",
        "totalement", "toujours", "tres", "trop", "ultra", "un", "une", "very", "vieille", "vieux", "vrai", "vraie",
        "vraiment", "vrmt",
    };
    private const int MaxYouAreRun = 5;

    // Nothing alone, praise said of her.
    private static readonly HashSet<string> _youAreNiceWords = new()
    {
        "amour", "ange", "attachant", "attachante", "bijou", "boss", "canon", "chef", "cheffe", "crack", "creme",
        "crush", "fraiche", "idole", "merveille", "modele", "prefere", "preferee", "soleil", "star",
    };

    // Nothing alone (or not mean alone), an insult said of her.
    private static readonly HashSet<string> _youAreMeanWords = new()
    {
        "blague", "bug", "buse", "cauchemar", "catastrophe", "cinglee", "dechet", "derangee", "echec", "erreur",
        "aigrie", "flinguee", "gamine", "hautaine", "homophobe", "honte", "lent", "lente", "malaisante", "moisi", "moisie", "peste", "pire", "plaie", "poubelle",
        "quiche", "raciste", "sexiste", "sorciere", "tanche", "taree", "vipere",
    };

    // Cues that stay as they are said of her: her own state (« t'es contente ? » asks), astonishment
    // (« t'es ouf ou quoi »), and the playful (« t'es chelou », « t'es zinzin »).
    private static readonly HashSet<string> _youAreKeepAsIs = new()
    {
        "chelou", "content", "contente", "courage", "dingue", "fier", "fiere", "heureuse", "heureux", "ouah",
        "ouf", "ravi", "ravie", "trash", "waw", "wow", "zinzin",
    };

    private static (double Nice, double Mean) YouAreScore(List<string> tokens)
    {
        double nice = 0, mean = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            var lead = _youAreLeads.FirstOrDefault(l => PhraseStartsAt(tokens, i, l));
            if (lead is null) continue;

            var (n, m) = ReadYouAreRun(tokens, i + lead.Split(' ').Length);
            nice = Math.Max(nice, n);
            mean = Math.Max(mean, m);
        }

        return (nice, mean);
    }

    // The last describing word of the run is the one that counts: « t'es super conne » is « conne ».
    // Negated, it turns: « t'es pas drôle » is a dig, « t'es pas si nulle » a compliment, both in
    // full since ScoreWords gave the negated word nothing.
    private static (double Nice, double Mean) ReadYouAreRun(List<string> tokens, int start)
    {
        var last = -1;
        var negated = false;
        var byPlus = false;
        for (var k = start; k < tokens.Count && k < start + MaxYouAreRun; k++)
        {
            if (IsNegatorAt(tokens, k))
            {
                if (last >= 0) break;
                negated = true;
                byPlus = Squash(tokens[k]) == "plus";
                continue;
            }

            var w = tokens[k];
            if (Matches(w, _youAreKeepAsIs)) return (0, 0);
            if (IsDescribing(w))
            {
                last = k;
                continue;
            }

            if (!Matches(w, _youAreFillers)) break;
        }

        if (last < 0) return (0, 0);

        var word = tokens[last];
        var praise = Matches(word, _youAreNiceWords) || (!Matches(word, _youAreMeanWords) && Matches(word, _niceCueSet));
        // « t'es plus sympa que l'autre bot »: a comparison, not « ne… plus ». The word was negated in
        // ScoreWords, so it counts in full here.
        if (negated && byPlus && last + 1 < tokens.Count && tokens[last + 1] is "que" or "qu")
            return praise ? (StrongWeight, 0) : (0, StrongWeight);
        if (negated) return praise ? (0, StrongWeight) : (StrongWeight, 0);
        if (IsNegated(tokens, last)) return (0, 0);

        if (Matches(word, _youAreNiceWords)) return (StrongWeight, 0);
        if (Matches(word, _youAreMeanWords)) return (0, StrongWeight);
        if (!IsWeak(word)) return (0, 0);

        const double upgrade = StrongWeight - WeakWeight;
        return praise ? (upgrade, 0) : (0, upgrade);
    }

    private static bool IsDescribing(string w) =>
        Matches(w, _niceCueSet) || Matches(w, _meanCueSet) || Matches(w, _youAreNiceWords) || Matches(w, _youAreMeanWords);

    /// <summary>
    /// Whether the whole message is one word of praise with nothing but an intensifier or her name
    /// around it: « stylé », « trop stylé », « super syncs », « la classe », « pas mal ». Not a mood
    /// (the bare word scores weak, so general chat's « stylé » under a screenshot stays neutral),
    /// but said to her, under a line of hers that asked nothing, it praises that line.
    /// </summary>
    public static bool IsBarePraise(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return false;

        var tokens = TypedText.Words(content).Select(Shorten).ToList();
        var joined = string.Join(' ', tokens);
        if (_barePraisePhrases.Contains(joined) || _barePraisePhrases.Contains(Squash(joined))) return true;
        if (tokens.Count is 0 or > MaxBarePraiseTokens) return false;

        var praise = tokens.Count(t => Matches(t, _barePraiseWords));
        return praise == 1
               && tokens.All(t => Matches(t, _barePraiseWords) || Matches(t, _praiseOpenerLead) || Matches(t, _barePraiseFillers));
    }

    // « ok cool », « ah c'est stylé », « ça c'est top ».
    private static readonly HashSet<string> _barePraiseFillers = new() { "c", "ca", "carrement", "est", "franchement", "ok", "okay", "oui", "ouais" };

    private const int MaxBarePraiseTokens = 4;
    private static readonly HashSet<string> _barePraiseWords = new()
    {
        "badass", "beau", "belle", "classe", "clean", "cool", "impressionnant", "impressionnante", "insane", "joli",
        "jolie", "nice", "ouah", "propre", "solide", "style", "stylee", "super", "top", "waouh", "waw", "whoa", "woah",
        "wouah", "wow",
    };
    private static readonly HashSet<string> _barePraisePhrases = new()
    {
        "la classe", "quelle classe", "pas mal", "trop la classe", "grave la classe", "pas mal du tout",
        "pas mal syncs", "la classe syncs",
        // From the second probe.
        "la meilleure", "le meilleur", "les meilleurs", "bisou", "un bisou", "gros bisou", "pas bete", "c est pas bete", "pas bete ca", "pas con", "pas con ca", "c est pas con", "malin", "c est malin ca", "bien envoye", "bien balance",
        "ca c est envoye", "c est envoye", "elle est bien envoyee celle la", "je m incline", "j suis fan", "je suis fan", "jsuis fan", "chui fan",
        "t es pas mal", "t es pas si mal", "t es pas mal du tout", "c est pas mal", "t as du style", "t as du talent", "quel talent", "jolie robe",
        "trop aimable", "trop bon", "trop bonne", "trop bon ca", "c est beau", "que c est beau", "c est si beau", "aw", "aww", "oh aww", "10 10", "11 10",
        "20 20", "100 100",
    };

    // « wesh », « wsh syncs », « revoilà »: greetings only as the whole message, give or take a name.
    // Not inside a sentence or before « alors » (« wesh alors », « wsh t'es sérieux ») where they are
    // an interjection.
    private static readonly HashSet<string> _shortGreetingCues = new() { "revoila", "wech", "wesh", "wsh" };
    private static readonly HashSet<string> _notShortGreetingAfter = new() { "alors", "quoi", "serieux", "frere", "frero" };
    private const int MaxShortGreetingTokens = 3;

    private static bool IsShortGreeting(List<string> tokens)
    {
        // « me revoilà », « nous revoilà ».
        var from = tokens.Count > 1 && tokens[0] is "me" or "nous" ? 1 : 0;
        return tokens.Count - from is > 0 and <= MaxShortGreetingTokens
               && Matches(tokens[from], _shortGreetingCues)
               && !tokens.Skip(from + 1).Any(t => Matches(t, _notShortGreetingAfter));
    }

    // Distinct symbols present, capped at two so a wall of hearts doesn't
    // outweigh the words.
    private static double ScoreSymbols(string content, string[] symbols, double weight) =>
        Math.Min(symbols.Count(content.Contains), 2) * weight;

    // Custom emotes are spotted by the ID inside their markup, so renaming the
    // emote on the server cannot break detection.
    private static double ScoreEmoteIds(string content, string[] ids, double weight) =>
        Math.Min(ids.Count(content.Contains), 2) * weight;

    /// <summary>
    /// How many letters the message has, and what share of them are uppercase.
    /// </summary>
    /// <remarks>
    /// One measurement, two policies. <see cref="Emphasis"/> uses a loose threshold
    /// because caps there only ever *adds* to a side that already scored on words —
    /// a false positive costs nothing. <see cref="IsShouting"/> uses a much stricter
    /// one because it stands alone and puts someone on the wall of shame. Sharing the
    /// arithmetic and not the thresholds is deliberate: the two can never disagree
    /// about how much of a message is uppercase, only about how much is too much.
    /// </remarks>
    public static (int Letters, double UpperRatio) CapsProfile(string content)
    {
        if (string.IsNullOrEmpty(content)) return (0, 0);

        var letters = content.Count(char.IsLetter);
        if (letters == 0) return (0, 0);

        return (letters, content.Count(char.IsUpper) / (double)letters);
    }

    // Long enough to be a sentence rather than a word. "LOL", "OK", "MDRRR" and "GG WP"
    // are all-caps and none of them is hysteria — they are how people write those words.
    // Roughly two or three words of French.
    private const int ShoutMinLetters = 12;

    // Stricter than Emphasis's 0.6: at 0.6 a sentence that merely EMPHASISES a word or
    // two would qualify, and emphasis is not shouting.
    private const double ShoutRatio = 0.7;

    /// <summary>
    /// Whether the message is shouted — long enough to be a sentence, and almost all of
    /// it in capitals. Feeds "L'Hystérique" on the wall of shame.
    /// </summary>
    /// <remarks>
    /// Deliberately not <see cref="Analyze"/>'s business: shouting is a *delivery*, not
    /// a mood, and an angry shout and a delighted one are both shouts. Callers ration it
    /// themselves — see ShameTracker, where it needs the same per-channel cooldown
    /// "Le Perfide" has, because shouting arrives in bursts.
    /// </remarks>
    public static bool IsShouting(string content)
    {
        var (letters, ratio) = CapsProfile(content);
        return letters >= ShoutMinLetters && ratio >= ShoutRatio;
    }

    // Every spelling of "quoi" worth catching. The reply is *derived* from whichever
    // one was used rather than looked up, so adding a spelling here is the whole edit
    // — "kwa" gives "Kwacoubeh" for free.
    //
    // Deliberately no "coi": "rester coi" is real French, and the joke is not worth
    // firing on it. Same reasoning as the weak cues elsewhere in this file.
    private static readonly HashSet<string> _quoiBait = new()
    {
        "koi", "koua", "kwa", "kwoi", "qoi", "quoa", "quoi",
    };

    /// <summary>
    /// The "quoicoubeh" answer to a message that ends on some spelling of "quoi", or
    /// null when it doesn't end on one.
    /// </summary>
    /// <remarks>
    /// <para><b>The last word, and only the last word.</b> The joke is an interruption
    /// of someone finishing on "quoi ?" — "quoi tu fais" is not bait, and catching it
    /// mid-sentence would fire on ordinary questions constantly.</para>
    /// <para>Punctuation costs nothing to handle: the tokenizer drops it, so "quoi ?",
    /// "quoi ??" and "quoi ? 😅" all end on the same token. Elongation is squashed as
    /// well, so "quoiiii" still lands — and still answers "Quoicoubeh" rather than
    /// repeating the stretch back.</para>
    /// <para>Note "c'est n'importe quoi" *does* qualify. That is the joke working, not
    /// a false positive: the bait is any sentence ending on the word.</para>
    /// </remarks>
    public static string? ReadQuoiBait(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;

        var tokens = TypedText.Words(content);
        if (tokens.Count == 0) return null;

        var last = tokens[^1];
        var word = _quoiBait.Contains(last) ? last
                 : _quoiBait.Contains(Squash(last)) ? Squash(last)
                 : null;

        return word is null ? null : FrenchText.Capitalise(word) + "coubeh " + Emotes.Sparkle;
    }

    // Endings that sound like "si". Matched as suffixes of the last word, so "merci",
    // "aussi", "ici", "ainsi", "pharmacie" and "démocratie" all land.
    //
    // "tie" is deliberately not a suffix of its own: it only sounds like "si" after a, é,
    // u or i ("démocratie", "prophétie", "minutie"), while "partie", "sortie" and
    // "garantie" say "ti". "sie" is absent for the same reason ("Asie", "poésie" say "zi").
    private static readonly string[] _siEndings =
    {
        "si", "ssi", "ci", "cie", "ssie", "cy", "atie", "etie", "utie", "itie",
    };

    /// <summary>
    /// Whether the message ends on a word that sounds like "si" — the bait for the
    /// "Tron" / "Trouille" answer. Same rule as <see cref="ReadQuoiBait"/>: the last
    /// word only, punctuation and elongation ("merciii") already absorbed.
    /// </summary>
    public static bool EndsOnSiSound(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return false;

        var tokens = TypedText.Words(content);
        if (tokens.Count == 0) return false;

        var last = tokens[^1];
        var squashed = Squash(last);
        return _siEndings.Any(e => last.EndsWith(e, StringComparison.Ordinal)
                                || squashed.EndsWith(e, StringComparison.Ordinal));
    }

    // Energy drinks she answers with a can, every time (ReactionService). "monster"
    // alone means the drink here; "Monster Hunter" is a game this server talks about,
    // so "hunter" right after it doesn't count. Posting the :monster: emote counts
    // too, since its markup tokenizes to the word — she adds one to theirs.
    private static readonly HashSet<string> _energyDrinkWords = new()
    {
        "monstre", "monstres", "monster", "monsters", "redbull", "redbulls", "energydrink", "energydrinks",
    };

    private static readonly string[] _energyDrinkPhrases =
    {
        "red bull", "energy drink", "energy drinks", "boisson energisante", "boissons energisantes", "boissons energisante", "boisson energisantes",
    };

    /// <summary>Whether the message mentions Monster or an energy drink.</summary>
    public static bool MentionsEnergyDrink(string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return false;

        // Raw or squashed, so "monsteeer" still lands while "redbull" keeps its double l.
        var tokens = TypedText.Words(content);
        for (var i = 0; i < tokens.Count; i++)
        {
            var word = _energyDrinkWords.Contains(tokens[i]) ? tokens[i]
                     : _energyDrinkWords.Contains(Squash(tokens[i])) ? Squash(tokens[i])
                     : null;
            bool hunterNext = i + 1 < tokens.Count && Squash(tokens[i + 1]) == "hunter";
            if (word is not null && !(word.StartsWith("monster") && hunterNext))
                return true;

            if (_energyDrinkPhrases.Any(p => PhraseStartsAt(tokens, i, p))) return true;
        }

        return false;
    }

    // How emphatic the message is, regardless of what it says: shouting, drawn-out
    // letters, exclamation marks. Only ever added to a side that already scored.
    private static double Emphasis(string content)
    {
        double bonus = 0;

        var (letters, upperRatio) = CapsProfile(content);
        if (letters >= 4 && upperRatio > 0.6) bonus += CapsBonus;

        if (HasElongation(content)) bonus += ElongationBonus;

        var bangs = content.Count(c => c == '!');
        bonus += Math.Min(bangs * ExclamationBonus, MaxExclamationBonus);

        return bonus;
    }

    // True when some letter is repeated three or more times running — "nuuuul",
    // "geniaaal". No French word does this, so it is always deliberate stretching.
    private static bool HasElongation(string content)
    {
        int run = 1;
        for (int i = 1; i < content.Length; i++)
        {
            if (char.IsLetter(content[i]) && char.ToLowerInvariant(content[i]) == char.ToLowerInvariant(content[i - 1]))
            {
                if (++run >= 3) return true;
            }
            else
            {
                run = 1;
            }
        }

        return false;
    }

    // Collapses runs of three or more identical characters down to two, keeping
    // legitimate French doubles ("gentille") intact.
    private static string Shorten(string token) => CollapseRuns(token, 2);

    // Collapses every run down to a single character. Used only as a fallback
    // match, so the "gentille" -> "gentile" it produces costs nothing.
    private static string Squash(string token) => CollapseRuns(token, 1);

    private static string CollapseRuns(string token, int max)
    {
        var sb = new StringBuilder(token.Length);
        int run = 0;

        for (int i = 0; i < token.Length; i++)
        {
            run = i > 0 && token[i] == token[i - 1] ? run + 1 : 1;
            if (run <= max) sb.Append(token[i]);
        }

        return sb.ToString();
    }
}
