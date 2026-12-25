namespace ProjectSYNCS.Services;

// Readings that only count as the whole message, and grief. « c'est toi », « moi aussi », « je pars » mean one
// thing said alone and something else inside a sentence (« c'est toi qui organises ? », « je pars en vacances »),
// so an entry here can never take a longer message: the safest place to teach her a short one.
internal static partial class MessageCues
{
    // Written like every cue (lowercase, no accents, the apostrophe a space), her name and what
    // StripAddress drops left out. Compared squashed, so « omgggg » and « bouuude pas » land.
    // Asked or not.
    private static readonly Dictionary<string, ChatIntent> _alone = Alone(
        (ChatIntent.Apology, ["excuse", "sans rancune", "on fait la paix", "faisons la paix", "la paix entre nous", "j aurais pas du"]),
        // Soothing a mood she denies having, or naming it: « boude pas », « jalouse ? », « t'es jalouse ».
        // Not « t'es triste » or « t'es fâchée » said flat: the first is slang for lame.
        (ChatIntent.AreYouUpset, [
            "boude pas", "boudes pas", "arrete de bouder", "arrete de faire la tete", "arrete de faire la gueule", "fais pas la tete", "fais pas ta tete", "fais pas la gueule", "sois pas fachee", "sois pas triste",
            "sois pas jalouse", "sois pas vexee", "t enerve pas", "te vexe pas", "te fache pas", "le prends pas mal", "prends le pas mal",
            "ne le prends pas mal", "pleure pas", "fachee", "vexee", "jalouse", "t es jalouse", "tu es jalouse", "t es jalouse avoue",
            "t es susceptible", "tu es susceptible", "mal lunee", "tu boudes", "tu boude", "tu fais la tete",
        ]),
        (ChatIntent.HowAreYou, ["et toi ca va", "et toi comment ca va", "tu vas comment", "tu va comment", "how are you", "ca va toi", "tu vas bien", "ca dit quoi"]),
        (ChatIntent.AreYouThere, ["toc toc", "te revoila", "te voila", "te voila enfin", "encore debout", "deja debout", "deja levee"]),
        (ChatIntent.WhatAreYouDoing, ["du nouveau", "des news"]),
        (ChatIntent.AreYouABot, ["c est qui derriere", "qui est derriere", "y a qui derriere"]),
        (ChatIntent.Joke, ["une petite blague", "une bonne blague", "une autre blague", "j ai besoin de rire"]),
        (ChatIntent.FunFact, ["une petite anecdote", "un fait random", "un fait au hasard", "un fait", "instruis moi", "etonne moi", "etonne nous", "surprends moi", "surprend moi", "impressionne moi"]),
        (ChatIntent.Bored, ["propose un truc", "propose nous un truc", "propose quelque chose", "tu proposes quoi"]),
        (ChatIntent.Help, [
            "je comprends pas", "je capte pas", "j y comprends rien",
        ]),
        (ChatIntent.Goodnight, ["bn", "bn a tous", "bn tlm", "bn tout le monde", "bn les gens"]),
        (ChatIntent.Disbelief, ["j ai du mal a te croire", "j ai du mal a y croire", "mdr c est ca", "lol c est ca", "ptdr c est ca"]),
        (ChatIntent.Maybe, ["je reflechis", "faut que je reflechisse", "je vais voir", "plus ou moins", "on sait pas", "on ne sait pas", "moyen moyen", "couci couca"]),
        (ChatIntent.YouAreWrong, [
            "rate", "perdu", "c est rate", "aucun rapport", "c est l inverse", "non c est l inverse", "mauvaise reponse", "pas tout a fait",
        ]),
        (ChatIntent.BackAtYou, [
            "non toi", "nan toi", "toi d abord", "et toi alors", "et toi donc", "tu peux parler toi", "miroir", "effet miroir", "l hopital la charite",
            "c est reciproque", "reciproque", "et reciproquement", "meme chose pour toi", "tu t es vue", "tu t es vu", "tu t es regardee",
            "tu t es regarde", "tu t es entendue",
        ]),
        (ChatIntent.ShutUp, ["j ai pas demande", "j ai rien demande"]),
        (ChatIntent.LowEffort, ["rien a dire", "sans commentaire", "au pire", "c est la vie"]));

    // Only asked.
    private static readonly Dictionary<string, ChatIntent> _aloneAsked = Alone(
        (ChatIntent.AreYouUpset, ["triste", "enervee", "en colere", "je t ai vexee", "je t ai vexe", "je t ai blessee", "je t ai blesse", "je t ai fachee", "je t ai enervee"]),
        (ChatIntent.AreYouThere, ["t la", "tu dors deja", "tu dors jamais", "tu me lis"]),
        (ChatIntent.WhatAreYouDoing, ["des nouvelles"]),
        // « c'est quoi un syncs ? » has lost her name by then (StripAddress).
        (ChatIntent.WhoAreYou, ["tu sers a quelque chose", "c est quoi un", "c est quoi un syncs"]),
        (ChatIntent.AreYouABot, ["tu reves"]),
        (ChatIntent.Bored, ["quelqu un pour jouer", "qui pour jouer"]),
        (ChatIntent.Invite, ["tu veux jouer", "tu veux jouer un peu"]));

    // Only said: with a « ? » these ask (« c'est toi ? », « on se voit demain ? », « tu peux parler ? »).
    private static readonly Dictionary<string, ChatIntent> _aloneSaid = Alone(
        (ChatIntent.Goodbye, [
            "bon we", "bon we a toi", "a dem", "belle soiree", "belle soiree a toi", "belle journee", "belle journee a toi", "bonnes vacances",
            "bonnes vacances a toi", "on se voit demain", "on se parle demain", "on se capte demain", "on se capte plus tard", "on se voit plus tard", "allez tcho", "tcho", "je pars", "je m eclipse", "a pluche", "a plush",
        ]),
        (ChatIntent.BackAtYou, ["c est toi", "non c est toi", "nan c est toi", "tu peux parler", "c est toi le bot", "c est toi la bot", "c est toi le robot"]),
        (ChatIntent.Question, [
            "pourquoi", "pourquoi ca", "pk", "pq", "pkoi", "comment ca", "wtf", "what", "explique", "explique toi", "explique moi", "developpe",
            "precise", "de quoi tu parles", "tu parles de quoi", "de quoi tu causes", "tu racontes quoi", "qu est ce que tu racontes", "tu veux dire quoi",
            // One message of hers not understood: not how she works (Help).
            "j ai pas compris", "pas compris", "j ai rien compris", "j ai pas capte", "qu est ce que tu veux dire", "ca veut dire quoi", "t en penses quoi", "tu en penses quoi", "ton avis", "qui ca",
        ]),
        // Their birthday, told: news of theirs, in no « je ».
        (ChatIntent.Sharing, [
            "c est mon anniversaire", "c est mon anniv", "aujourd hui c est mon anniversaire", "aujourd hui c est mon anniv",
            "c est mon anniversaire aujourd hui", "c est mon anniv aujourd hui", "demain c est mon anniversaire", "demain c est mon anniv",
        ]));

    private static readonly HashSet<string> _aloneLeads = new() { "ah", "oh", "eh", "euh", "bon", "bah", "ben", "mais", "ok", "allez", "hey" };
    private static readonly HashSet<string> _aloneTails = new() { "hein", "mdr", "ptdr", "lol", "xd", "stp", "svp", "syncs", "sync" };

    private static Dictionary<string, ChatIntent> Alone(params (ChatIntent Intent, string[] Said)[] readings) =>
        readings.SelectMany(r => r.Said, (r, said) => (Said: Squash(said), r.Intent)).Distinct().ToDictionary(x => x.Said, x => x.Intent);

    // The whole message as said first (« bon we » is no « we » after a « bon »), then without what leads into
    // it (« ah te voilà ») or closes it (« je pars mdr »).
    private static ChatIntent? ReadWholeMessage(List<string> t, bool asks)
    {
        if (t.Count is 0 or > MaxAloneTokens) return null;
        var from = t.TakeWhile(_aloneLeads.Contains).Count();
        var to = t.Count;
        while (to > from && _aloneTails.Contains(t[to - 1])) to--;
        foreach (var said in new[] { string.Join(' ', t), string.Join(' ', t.Skip(from).Take(to - from)) })
        {
            var squashed = Squash(said);
            if (_alone.TryGetValue(squashed, out var intent)
                || (asks ? _aloneAsked : _aloneSaid).TryGetValue(squashed, out intent))
                return intent;
        }
        return null;
    }
    private const int MaxAloneTokens = 8;

    // ---- Grief --------------------------------------------------------------
    // Someone or an animal of theirs has died. Apart from Down, whose lines speak of games gone wrong and
    // of trees that look dead.

    // Who can be lost. No « souris » (the mouse of a PC), no « perso », « équipe », « PC ».
    private static readonly HashSet<string> _lovedOnes = new()
    {
        "pere", "mere", "papa", "maman", "frere", "soeur", "papy", "papi", "mamie", "mamy", "pepe", "oncle", "tante", "tonton", "tata", "cousin",
        "cousine", "neveu", "niece", "fils", "fille", "bebe", "mari", "femme", "parrain", "marraine", "ami", "amie", "pote", "copain", "copine",
        "voisin", "voisine", "collegue", "prof", "chat", "chatte", "chaton", "chien", "chienne", "chiot", "lapin", "lapine", "hamster", "poisson",
        "perroquet", "perruche", "oiseau", "cheval", "jument", "tortue", "furet", "cochon", "plynling",
        "parents", "chats", "chiens", "chatons", "chiots", "lapins", "hamsters", "poissons", "perruches", "oiseaux", "chevaux", "poules",
    };
    private static readonly HashSet<string> _theirs = new() { "mon", "ma", "mes", "notre", "nos" };
    private static readonly HashSet<string> _lovedOneLeads = new() { "grand", "grands", "arriere", "petit", "petite", "beau", "belle", "vieux", "vieille", "meilleur", "meilleure" };
    // « mon chat Twitch est mort »: the chat, not the cat.
    private static readonly HashSet<string> _notItsName = new() { "twitch", "discord", "youtube", "vocal", "ecrit", "de", "du", "qui" };
    private static readonly string[] _diedPhrases =
    {
        "est mort", "est morte", "sont morts", "sont mortes", "est decede", "est decedee", "sont decedes", "vient de mourir", "vient de deceder",
        "est partie rejoindre", "est parti rejoindre", "est au paradis", "est au ciel", "nous a quitte", "nous a quittes", "nous a quittee", "nous a quittees", "s est eteint", "s est eteinte",
    };
    private static readonly string[] _lostPhrases =
    {
        "j ai perdu", "jai perdu", "on a perdu", "on a enterre", "j ai enterre", "on enterre", "nous avons perdu", "faire piquer", "fait piquer",
        "faire euthanasier", "fait euthanasier", "la mort de",
    };
    private static readonly string[] _mourningPhrases =
    {
        "je suis en deuil", "on est en deuil", "un enterrement", "l enterrement de mon", "l enterrement de ma", "aux obseques", "aux funerailles",
    };
    // « enterrement de vie de garçon ».
    private static readonly HashSet<string> _notMourningBefore = new() { "de" };

    private static bool IsGrief(List<string> t, HashSet<int> sentenceBreaks)
    {
        if (FindPhrase(t, _mourningPhrases, cancelAfter: false, cancelBefore: true, notFollowedBy: _notMourningBefore)) return true;

        for (var i = 0; i < t.Count; i++)
        {
            if (!_theirs.Contains(t[i])) continue;
            var who = i + 1;
            while (who < t.Count && _lovedOneLeads.Contains(t[who])) who++;
            if (who >= t.Count || !_lovedOnes.Contains(t[who])) continue;

            // « j'ai perdu ma grand-mère ».
            if (IsWhenItEnds(t, who + 1, sentenceBreaks)
                && _lostPhrases.Any(p => i >= p.Split(' ').Length && PhraseStartsAt(t, i - p.Split(' ').Length, p)))
                return true;

            // « la voiture de mon père est morte » mourns nobody; « le chat de ma sœur est mort » does.
            if (i > 0 && t[i - 1] == "de" && !(i > 1 && _lovedOnes.Contains(t[i - 2]))) continue;

            // Its name may come between: « mon chat Félix est mort ».
            for (var verb = who + 1; verb <= who + 2 && verb < t.Count; verb++)
            {
                if (verb == who + 2 && _notItsName.Contains(t[who + 1])) break;
                if (_diedPhrases.Any(p => PhraseStartsAt(t, verb, p) && IsWhenItEnds(t, verb + p.Split(' ').Length, sentenceBreaks))) return true;
            }
        }

        return false;
    }

    private static readonly HashSet<string> _griefWhen = new()
    {
        "hier", "aujourd", "avant", "depuis", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche", "et", "il", "y", "la", "cette",
    };

    // What may follow the news: nothing, when it was, or an illness; « mort de rire », « mort au premier
    // round », « perdu mon pote de vue » are something else.
    private static bool IsWhenItEnds(List<string> t, int at, HashSet<int> sentenceBreaks)
    {
        if (at >= t.Count || sentenceBreaks.Contains(at)) return true;
        var after = at + 1 < t.Count ? t[at + 1] : "";
        return t[at] switch
        {
            "ce" => after is "matin" or "soir" or "midi" or "mois" or "week" or "weekend",
            "l" => after is "annee" or "an" or "autre" or "ete" or "hiver",
            "d" => after is "un" or "une",
            "de" => after is "vieillesse" or "maladie",
            // « mort quand j'avais 10 ans », not « mort quand le boss a tapé ».
            "quand" => after == "j" && at + 2 < t.Count && t[at + 2] is "avais" or "etais",
            "les" => after is "etoiles" or "anges",
            var w => _griefWhen.Contains(w),
        };
    }
}
