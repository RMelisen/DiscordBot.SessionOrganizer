using System.Text.RegularExpressions;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The cue lists for reactions to her: thanks, disbelief and doubt, goodbyes, laughter, low effort,
// questions, sharing, and the markup dropped before reading.
internal static partial class MessageCues
{
    // Thanks. A negator before cancels (« non merci »); the short forms count only as (nearly) the
    // whole reply, since « ty » and « thx » can sit in anything.
    private static readonly string[] _thanksPhrases =
    {
        "merci", "mercii", "merci beaucoup", "merci bien", "merci mille fois", "mille mercis", "grand merci",
        "je te remercie", "jte remercie", "je vous remercie", "cimer", "thanks", "thank you", "thank u", "tysm",
        "c est gentil", "c est trop gentil", "tu me sauves la vie", "tu m as sauve la vie",
    };
    private static readonly string[] _thanksShortWords =
    {
        "ty", "thx", "mrc", "mci", "merki", "mrci", "mersi", "gracias", "arigato", "arigatou", "danke", "tu me sauves",
    };

    // Not buying what she said: « fais genre », « mon œil », « avoue ». Teasing more than
    // contradicting, so it gets its own pool — typically after one of her denials. In a reply of
    // MaxDisbeliefTokens at most (« il fait genre qu'il sait jouer » is about him), never after
    // « il », « elle », « on », and never « j'avoue » (« true »: YouAreRight). No « oui bien sûr »:
    // that one is meant.
    private static readonly string[] _disbeliefPhrases =
    {
        "ca sent le mytho", "ca sent le mensonge", "fais genre", "fait genre", "c est ca ouais", "c est ca oui", "mais oui c est ca", "ouais c est ca",
        "oui oui c est ca", "mais bien sur", "mais oui bien sur", "on te croit", "on y croit", "je te crois pas",
        "j te crois pas", "jte crois pas", "je te crois moyen", "personne te croit", "mon oeil", "a d autres",
        "cause toujours", "ben voyons", "bah voyons", "et la marmotte", "pas credible", "t es pas credible",
        "avoue", "avoue le", "avoue tout", "allez avoue", "t es grillee", "tu es grillee", "on t a grillee",
        "je t ai grillee", "t es demasquee", "tu rougis", "t as rougi", "sure jan", "yeah right",
    };
    private static readonly HashSet<string> _notDisbeliefAfter = new() { "il", "elle", "on", "j", "je", "ca" };

    // Doubt, asked: « t'es sûre ? », « sérieux ? ». Only with a « ? », closing the message or its
    // question or before _doubtFollowers (IsClosingAsk): « t'es sûre que tu viens ? » asks about a plan.
    // « sérieux » only opening the message: « il est sérieux ? » is about him.
    private static readonly string[] _sureAsks =
    {
        "t es sure", "tu es sure", "t es sur", "tu es sur", "t es sure de toi", "tu es sure de toi", "t es sur de toi",
        "sure de toi", "t es sure de ca", "tu es sure de ca", "t es serieuse", "tu es serieuse", "t es serieux",
        "pour de vrai", "c est une blague", "tu blagues", "tu deconnes",
    };
    private static readonly HashSet<string> _seriousWords = new() { "serieux", "serieusement", "seriously", "srx" };
    // « ça m'étonnerait », « j'en doute »: closing a sentence or before _doubtFollowers, so « ça
    // m'étonnerait pas » agrees and « ça m'étonnerait qu'il vienne » is about him.
    private static readonly string[] _doubtPhrases =
    {
        "ca m etonnerait", "ca m etonnerais", "sa m etonnerait", "j en doute", "jen doute", "permets moi d en douter",
        "j y crois pas", "jy crois pas", "j y crois moyen",
        // Thinking she jokes, asked or not.
        "tu rigoles", "tu plaisantes", "tu te moques de moi", "tu te fous de moi", "tu te fous de ma gueule", "tu te fiches de moi",
        "tu te payes ma tete",
    };
    private static readonly HashSet<string> _doubtFollowers = new()
    {
        "syncs", "sync", "hein", "la", "quand", "meme", "fort", "beaucoup", "un", "peu", "toi",
    };

    // Calling her a liar: the same disbelief, said harder. « menteuse » is an insult cue too, but a
    // short accusation aimed at her is answered as teasing (IsMean). The phrases are
    // cancelled by a negator after them (« tu mens pas »), the single words by one before them
    // (« t'es pas une menteuse »); « il ment » is someone else (_notDisbeliefAfter).
    private static readonly string[] _liarPhrases =
    {
        "tu mens", "tu nous mens", "tu me mens", "tu mentais", "t as menti", "tu as menti", "ta menti",
        "arrete de mentir", "arretes de mentir", "arrete de mytho", "arrete de mythoner", "tu sais mentir",
        "tu mythones", "tu mythonnes", "tu mytho", "tu bluffes", "tu baratines", "tu racontes des bobards",
        "tu racontes des salades", "c est du mytho", "c est du pipeau", "c est du flan", "c est un mensonge",
        "sale menteuse", "sale mytho", "les bots mentent", "une bot qui ment",
    };
    private static readonly string[] _liarWords =
    {
        "menteuse", "menteur", "menteuses", "menteurs", "mytho", "mythomane", "mensonge", "mensonges",
        "bobard", "bobards", "pipeau", "baratin", "bluff", "liar",
    };

    // A bare liar word is about her only in a reply of two words at most (« menteuse ! ») or one
    // that speaks to her: « il est un menteur » is someone else.
    private static readonly HashSet<string> _secondPerson = new() { "t", "tu", "toi", "es", "te", "ta", "ton", "tes" };
    private const int MaxDisbeliefTokens = 6;

    // « ça va, merci », « bien merci »: the politeness closing an answer, not thanks for anything.
    private static readonly HashSet<string> _notThanksAfter = new() { "va", "vais", "bien", "roule", "tranquille" };
    private const int MaxShortThanksTokens = 3;

    // A goodbye is short: « à plus » closes « bon, à plus », but « il y a plus de place » is
    // something else, and so is any long message that happens to contain a farewell.
    private const int MaxFarewellTokens = 8;

    // Matched raw, shortened or squashed, so « mdrrrr » and « ptdrrr » land on their cue (squashed),
    // and so does « jpppp » (shortened to « jpp »: squashing would make it « jp »).
    private static readonly HashSet<string> _laughterWords = new()
    {
        "mdr", "ptdr", "pdtr", "xptdr", "lol", "lool", "lolilol", "xd", "jpp", "jptr", "jpptdr", "lmao", "lmfao",
        "rofl", "kek", "kekw", "lul", "lel", "omegalul", "niark",
    };

    // Phrases that laugh, or say she was funny: answered by the Laughter pool (« Merci, je suis
    // drôle »), which fits both better than a plain compliment. No bare « je pleure »: it cries as
    // often as it laughs.
    private static readonly string[] _laughterPhrases =
    {
        "mort de rire", "morte de rire", "je suis mort", "je suis morte", "jsuis mort", "jsuis morte", "je meurs",
        "j suis mort", "j suis morte", "chui mort", "chui morte", "chuis mort", "chuis morte", "pete de rire",
        "petee de rire", "explose de rire", "explosee de rire",
        "je suis plie", "je suis pliee", "jsuis plie", "jsuis pliee", "plie de rire", "pliee de rire",
        "je pleure de rire", "j en pleure", "tu me tues", "tu m as tue", "ca m a tue",
        "trop drole", "t es drole", "t es trop drole", "c est drole", "tu es drole", "trop marrant",
        "tu m as fait rire", "tu m as bien fait rire", "tu m as fait trop rire", "tu me fais trop rire", "hilarante",
        "t es marrante", "tu es marrante", "hilarant", "bonne blague", "elle est bonne celle la",
    };

    private static readonly string[] _laughterSymbols = { "😂", "🤣", "😆", "😹", "💀", "😄", "😁", "🤭" };

    // Custom emotes that laugh, matched by id on the raw text (ReadIntent drops emote markup before
    // tokenizing, so a message of only the emote still lands here).
    private static readonly string[] _laughterEmoteIds = { Emotes.GigaLaughId };

    // « haha », « ahah », « hihi », « héhé », « hoho », and the villain laughs « bahaha », « bwahaha »,
    // « mouahaha », « muahaha », « mwahaha », « gnahaha »: matched on the squashed token, so
    // « haaaaha » and « bahahaaa » count. Four letters at least (« bah » and « aha » don't).
    [GeneratedRegex(@"^(?:b|bw|bou|mou|mu|mw|gn)?[aeiu]?(?:ha|he|hi|hu|ho)+h?$")]
    private static partial Regex LaughRunRegex();

    // A laugh is the whole message, or nearly: « mdr » answers her, « mdr il a raté » doesn't.
    private const int MaxLaughterTokens = 5;

    // A reply made only of these (three words at most) says nothing she could answer: « ok »,
    // « ah bon », « bah oui », « d'accord » (two tokens once the apostrophe goes).
    private static readonly HashSet<string> _lowEffortWords = new()
    {
        "ok", "okay", "okk", "oki", "okey", "oke", "k", "kk", "dac", "dacc", "daccord", "d", "accord",
        "ouais", "ouai", "ouaip", "ouep", "yep", "yes", "ui", "oui", "non", "nan", "nope", "mouais", "bof",
        "bref", "hm", "hmm", "mh", "ah", "oh", "eh", "bon", "bah", "ben", "euh", "si", "voila", "soit", "certes",
        "okie", "okidoki", "ouki", "acc", "yup", "yeah", "nah", "no", "we", "wai", "hein", "heu", "mm", "mmh",
        "pf", "pff", "ts", "tss", "tsk", "rah", "roh", "oula", "oulah", "olala", "ohlala", "la", "genre",
        "alors", "et", "donc", "enfin", "tiens", "tkt", "tqt", "np", "osef",
    };
    private const int MaxLowEffortTokens = 3;

    // A question typed without its « ? », as chat often does: one of these opening a message of
    // three words or more (« pourquoi t'as dit ça »), or one of _questionOpenerPhrases. No bare
    // « quel » (« quel plaisir » is an exclamation) and no bare « quand » (« quand tu veux »).
    private static readonly HashSet<string> _questionOpeners = new()
    {
        "pourquoi", "pq", "pk", "pkoi", "pourkoi", "pourquoa", "comment", "cmt", "koman", "koment", "combien",
        "estce", "kesk", "keske", "kesako", "kezako", "qui", "why", "how", "what", "who", "when", "where",
    };

    // « où » too, but not « ou alors » / « ou bien » / « ou pas », which go on a sentence rather
    // than ask anything.
    private static readonly HashSet<string> _notQuestionAfterOu = new() { "alors", "bien", "pas", "sinon", "meme", "plutot" };

    private static readonly string[] _questionOpenerPhrases =
    {
        "est ce", "quand est", "c est quand", "c est qui", "c est quoi", "c est ou", "c est combien", "c est comment",
        "quel est", "quelle est", "quels sont", "quelles sont", "quelle heure", "quel jour", "quel jeu",
        "tu sais si", "tu sais ou", "tu sais quand", "tu sais qui", "tu sais comment", "tu crois que", "tu penses que",
        "tu connais", "t as vu",
    };
    private const int MinUnmarkedQuestionTokens = 3;

    // Sharing: telling her about their own day (« j'ai mangé de la soupe », « bon, je suis allé au
    // ciné », « on a perdu la game »). A first-person statement, not a question, opening the message
    // once these fillers are skipped. Read after everything else bar LowEffort, so « j'ai faim »
    // reaches it but « je m'ennuie » (Bored) or « je suis d'accord » (YouAreRight) never do.
    private static readonly HashSet<string> _sharingFillers = new()
    {
        "bon", "bah", "ben", "alors", "moi", "perso", "du", "coup", "sinon", "au", "fait", "ah", "oh", "eh", "et",
        "mais", "ouais", "oui", "non", "nan", "bref", "enfin", "hier", "ce", "matin", "soir", "aujourd", "hui",
        "tiens", "btw", "d", "ailleurs", "la", "mdr", "lol", "ptdr", "wesh", "frr",
        "enfaite", "en", "vrai", "tantot", "omg", "ptn", "putain", "wow", "waw", "olala", "genre", "xd", "nous",
        "news", "info", "anecdote", "storytime", "cette", "nuit", "l", "autre", "jour", "semaine", "dernier",
        "derniere", "weekend", "week", "end", "midi", "tout", "a", "instant", "heure", "finalement", "franchement",
    };

    // Openers that announce news but would trip the checks below: « devine quoi, j'ai gagné » asks
    // nothing, and « tu sais quoi » isn't about « toi ». Skipped with the fillers.
    private static readonly string[] _sharingOpeners =
    {
        "devine quoi", "devinez quoi", "tu sais quoi", "vous savez quoi", "guess what", "breaking news",
        "petite info", "story time", "oh la la",
    };

    // « je », « j' », and the SMS forms glued to their verb.
    private static readonly HashSet<string> _sharingSelf = new()
    {
        "je", "j", "jai", "jsuis", "chui", "jsui", "jme", "jviens", "jvais", "jsors", "jrentre", "jpars", "jmange",
        "jdois", "jfais", "jreviens", "jjoue", "jregarde",
    };
    private static readonly HashSet<string> _sharingUsVerbs = new()
    {
        "a", "est", "s", "vient", "sort", "part", "rentre", "mange", "regarde", "etait", "avait",
    };
    // « nous avons », « nous sommes » — « nous » itself is a filler (« nous on a perdu »).
    private static readonly HashSet<string> _sharingWeVerbs = new() { "avons", "sommes", "etions", "avions" };

    // Their own things: « mon chat a vomi sur le clavier », « ma sœur m'a offert un jeu ». A possessive,
    // then one of these within three words.
    private static readonly HashSet<string> _sharingMine = new() { "mon", "ma", "mes" };
    private static readonly HashSet<string> _sharingMineVerbs = new()
    {
        "a", "est", "m", "ont", "sont", "vient", "viennent", "etait", "avait", "s",
    };
    private const int SharingMineWindow = 3;
    private static readonly HashSet<string> _notSharingMineNouns = new()
    {
        "avis", "opinion", "idee", "impression", "question", "reponse", "choix", "vote", "probleme",
    };

    // What comes after « je » when it isn't news: an opinion or a wish (« je pense », « je veux »), or
    // something said to the listener (« je t'envoie le lien », « je te rejoins »).
    private static readonly HashSet<string> _notSharingAfterSelf = new()
    {
        "sais", "pense", "crois", "trouve", "veux", "voudrais", "aimerais", "peux", "pourrais", "comprends",
        "t", "te", "vous", "ne", "prefere", "aime", "adore", "deteste", "kiffe", "arrive", "reviens", "y", "en",
    };
    // A message about « toi » or asking « quoi » isn't news about their day: « je suis pas amoureux de
    // toi » answers her, « on joue à quoi ce soir » proposes.
    private static readonly HashSet<string> _notSharingWords = new()
    {
        "toi", "tu", "t", "te", "ton", "ta", "tes", "quoi", "koi", "pourquoi", "comment", "quand", "combien",
    };
    private const int MinSharingTokens = 3;
    private const int MaxSharingTokens = 20;

    // Quoted words, French or English quotes, and Discord's « > » quote lines.
    [GeneratedRegex(@"«[^»]*»|“[^”]*”|""[^""]*""|^>.*$", RegexOptions.Multiline)]
    private static partial Regex QuotedSpeechRegex();

    // « a+ » / « @+ » is « à plus »: the tokenizer would keep only the « a », and nothing of a « ++ » alone.
    [GeneratedRegex(@"(?<![\w<])[aà@]\s?\+(?!\w)|^\s*\+{2,}\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex APlusRegex();
    [GeneratedRegex(@"^\s*\+\s?1\s*!*\s*$")]
    private static partial Regex PlusOneRegex();

    // Mentions (« <@123> »), custom emotes and links are dropped before reading, or a mention
    // would tokenize into a number and count as a word.
    [GeneratedRegex(@"<[@#][!&]?\d+>")]
    private static partial Regex MentionMarkupRegex();
}
