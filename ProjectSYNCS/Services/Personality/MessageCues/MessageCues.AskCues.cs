using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The cue lists for intents: asks (help, boredom, feeling down, should-I, jokes, blame, shut up, stats,
// sessions, rate me). Thanks, laughter and sharing are in ReactionCues.
internal static partial class MessageCues
{
    // Asking how she works or what she can do: pointed at /help, or at the topic's command when one
    // is named (« comment ça marche les sondages ? »). Read before Request, which takes over when a
    // request names a topic (« tu peux m'aider à organiser une session ? »).
    private static readonly string[] _helpPhrases =
    {
        "comment on monte de niveau", "comment monter de niveau", "comment on monte en niveau", "comment monter en niveau", "comment je monte de niveau",
        "comment ca marche", "comment ca fonctionne", "comment ca s utilise",
        "comment on utilise", "comment t utiliser", "comment on t utilise", "comment je t utilise",
        "tu sais faire quoi", "qu est ce que tu sais faire", "que sais tu faire", "tu peux faire quoi",
        "qu est ce que tu peux faire", "c est quoi les commandes", "c est quoi tes commandes", "quelles commandes",
        "tes commandes", "la liste des commandes", "liste des commandes",
        "t as des commandes", "tu as des commandes", "t as quoi comme commandes", "tu as quoi comme commandes",
        // « pas » is inside the phrase, so the negator check before it can't cancel it.
        "sais pas comment t utiliser", "sais pas comment on t utilise", "sais pas comment je t utilise",
        "help", "aide moi", "aidez moi", "a l aide", "j ai besoin d aide", "besoin d aide", "tu peux m aider",
        "tu pourrais m aider",
        "comment tu marches", "comment tu fonctionnes", "montre moi les commandes", "montre les commandes", "donne moi les commandes",
        "c est quoi tes fonctions", "c est quoi tes fonctionnalites", "quoi comme fonctionnalites", "quoi comme fonctions", "quoi comme commandes",
    };
    // Only as the whole message: « merci pour ton aide » thanks, « au secours ce lag » despairs.
    private static readonly HashSet<string> _helpAlone = new() { "aide", "sos", "au secours", "aide stp", "aide svp", "aide moi stp" };
    // Only closing the message: « je suis perdu dans le donjon » is the game, « comment on fait pour
    // battre ce boss » and « je comprends rien à ce boss » ask about it.
    // In a short message only: « … qu'il m'a dit, je comprends rien » is about someone else.
    private const int MaxHelpClosingTokens = 6;
    private static readonly string[] _helpClosingPhrases =
    {
        "je suis perdu", "je suis perdue", "jsuis perdu", "jsuis perdue", "comment on fait", "comment je fais",
        "je comprends rien", "j y comprends rien", "je capte rien", "je pige rien",
    };

    // « comment on fait un sondage ? », « comment je fais pour créer une session ? »: how to use one of
    // her features, anywhere in the message, but only with one of _featureWords. The request topics are
    // too wide for it (« partie », « raid », « équipe »: « comment on fait pour finir le raid ? » is
    // the game), so they still pick the command once this has matched.
    private static readonly string[] _howToPhrases =
    {
        "comment on fait", "comment je fais", "comment faire", "comment on cree", "comment je cree", "comment creer",
        "comment on lance", "comment je lance", "comment lancer", "comment on organise", "comment organiser",
        "comment on programme", "comment on met", "comment je mets", "comment mettre",
    };
    private static readonly HashSet<string> _featureWords = new()
    {
        "sondage", "sondages", "poll", "rappel", "rappels", "remindme", "session", "sessions", "giveaway", "giveaways",
        "quiz", "commande", "commandes",
    };

    // What the server has that nothing else does: « c'est quoi un plynling ? », « comment on gagne des
    // cailloux ? ». The thing within ThingWindow words of the asking, so « c'est quoi le nom de ton plynling ? »
    // asks something else.
    private static readonly string[] _thingAsks =
    {
        "c est quoi", "comment on gagne", "comment je gagne", "comment gagner", "comment avoir", "comment on a", "comment j ai", "comment obtenir",
        "comment on obtient", "ca sert a quoi", "a quoi servent", "a quoi sert", "a quoi ca sert", "comment marchent", "comment marche",
        "comment j adopte", "comment on adopte", "comment adopter",
    };
    private static readonly HashSet<string> _things = new() { "plynling", "plynlings", "cailloux", "caillou", "xp" };
    private static readonly HashSet<string> _thingLeads = new() { "un", "une", "des", "de", "d", "du", "les", "le", "l", "la", "mes", "plus", "ces" };

    private const int MaxThingTokens = 5;
    private static bool AsksAboutAThing(List<string> t)
    {
        foreach (var phrase in _thingAsks)
            for (var i = 0; i < t.Count; i++)
            {
                if (!PhraseStartsAt(t, i, phrase)) continue;
                var at = i + phrase.Split(' ').Length;
                while (at < t.Count && _thingLeads.Contains(t[at])) at++;
                if (at < t.Count && _things.Contains(t[at])) return true;
            }
        return false;
    }

    // Boredom, said to her: she has games for that. A negator around cancels (« je m'ennuie pas »).
    // No bare « rien à faire »: « j'en ai rien à faire » doesn't care. In a message of MaxBoredTokens at most.
    // Never followed by « de » (_missingWords): « je m'ennuie de toi » misses someone.
    private static readonly string[] _boredPhrases =
    {
        "jmennuie", "je mennuie", "je me fais iech", "c est vide ici", "c est desert ici",
        "je m ennuie", "jm ennuie", "je m emmerde", "je me fais chier", "jme fais chier", "je me fais ch",
        "on s ennuie", "on s emmerde", "on se fait chier",
        "je sais pas quoi faire", "jsp quoi faire", "j sais pas quoi faire",
        "c est mort ce soir", "y a personne ici", "ya personne ici", "il y a personne ici", "c est mort ici", "c est calme ici", "personne joue",
        "i m bored", "im bored", "so bored", "boring", "ennui", "l ennui",
        "en train de m ennuyer", "occupe moi", "divertis moi", "distrais moi", "amuse moi",
    };
    private static readonly HashSet<string> _missingWords = new() { "de", "d", "du", "des" };

    // « rien à faire » only closing the message or before _nothingToDoFollowers: « y a rien à faire
    // ce soir » is bored, « y a rien à faire contre ce boss » is hopeless.
    private static readonly string[] _nothingToDoPhrases =
    {
        "y a rien a faire", "ya rien a faire", "il y a rien a faire", "j ai rien a faire",
    };
    private static readonly HashSet<string> _nothingToDoFollowers = new()
    {
        "ici", "la", "aujourd", "ce", "cet", "cette", "en", "sur", "de", "du", "dans", "a", "pendant", "trop",
    };
    // « on fait quoi ? » only closing the message: « on fait quoi pour la session de samedi » plans.
    private static readonly string[] _boredClosingPhrases = { "on fait quoi", "on fait koi", "on fait quoi la", "on fait quoi maintenant" };
    private const int MaxBoredTokens = 10;

    // Feeling down, said about themselves: she answers with something gentle to hold on to. Never
    // when the message is laughing (« j'en peux plus 😂 », « je pleure de rire »).
    // « je suis » / « je me sens », up to two of _downIntensifiers, then one of _downAdjectives:
    // « je suis trop triste », not « je suis pas triste ».
    private static readonly string[] _downSubjects =
    {
        "je suis", "jsuis", "j suis", "chui", "chuis", "je me sens", "jme sens", "je me sent", "je me suis senti",
        "je me suis sentie",
    };
    private static readonly HashSet<string> _downIntensifiers = new()
    {
        "trop", "tellement", "si", "vraiment", "grave", "super", "hyper", "mega", "tres", "un", "peu", "assez",
        "completement", "totalement", "carrement", "encore", "toujours", "tout", "toute", "a", "au", "bien",
    };
    private static readonly HashSet<string> _downAdjectives = new()
    {
        "triste", "tristes", "deprime", "deprimee", "deg", "degoute", "degoutee", "decu", "decue", "down", "sad",
        "abattu", "abattue", "demoralise", "demoralisee", "desespere", "desesperee", "malheureux", "malheureuse",
        "seul", "seule", "stresse", "stressee", "angoisse", "angoissee", "anxieux", "anxieuse", "vide", "nul", "nulle",
        "blase", "blasee", "bout", "plat", "mal",
        "epuise", "epuisee", "depressif", "depressive", "malade",
    };
    // Anywhere in the message; a negator before cancels (« j'ai jamais le cafard »).
    private static readonly string[] _downPhrases =
    {
        "j ai pas le moral", "j ai plus le moral", "jai pas le moral", "pas le moral", "plus le moral", "j ai le cafard",
        "jai le cafard", "coup de cafard", "coup de mou", "coup de blues", "gros coup de mou", "j en peux plus", "jen peux plus", "j en ai marre",
        "jen ai marre", "j en ai ras le bol", "ras le bol", "rien ne va", "plus rien ne va", "tout va mal", "ma vie est nulle",
        "envie de pleurer", "je deprime", "je vais mal", "j ai le seum", "jai le seum",
        "personne m aime", "i m sad", "im sad", "i feel bad",
        // Added after the December 2026 probe. The wish to die gets her gentle lines, not « euh… ok ? »;
        // laughing (« j'ai envie de mourir 😂 ») never reaches here (IsDown).
        "au fond du trou", "gros seum", "la vie est nulle", "la vie est dure", "ma vie est dure", "moral a zero",
        "le moral a zero", "je suis une merde", "envie de mourir", "envie de disparaitre", "je veux mourir",
        "je veux disparaitre",
        // From the second probe.
        "je pete un cable", "jpete un cable", "j ai le coeur brise", "j ai personne a qui parler", "au fond du gouffre", "moral dans les chaussettes", "j ai le bourdon", "envie de rien", "au bout de ma vie", "tout le monde me deteste",
        "personne ne m aime",
    };
    // Bad news of theirs: a job, a breakup, an exam, their health (someone lost is Grief). Told, not asked, and
    // closing the sentence or before when it happened: « il m'a quitté en pleine game » is the game, « je me
    // suis fait virer du vocal » the voice channel.
    private static readonly string[] _badNewsPhrases =
        new[] { "j ai rate", "jai rate", "j ai loupe", "j ai foire", "j ai plante", "j ai pas eu" }
            .SelectMany(_ => new[]
            {
                "mon exam", "mon examen", "mes exams", "mes examens", "mes partiels", "mon partiel", "mon permis", "mon bac", "mon concours", "mon annee",
                "mon entretien", "mon oral", "mon diplome",
            }, (lead, exam) => lead + " " + exam)
            .Concat(new[] { "bras", "poignet", "pied", "doigt", "dos", "nez", "jambe", "cheville", "main", "epaule", "clavicule", "genou" }
                .SelectMany(part => new[] { "casse", "pete", "foule", "tordu" },
                    (part, verb) => $"me suis {verb} {(part is "jambe" or "cheville" or "main" or "clavicule" ? "la" : part is "epaule" ? "l" : "le")} {part}"))
            .Concat(new[] { "m a trompe", "m a trompee", "on a rompu", "a rompu avec moi", "m a quitte", "m a quittee", "m a largue", "m a larguee", "m a plaque", "m a plaquee" })
            .Concat(new[]
            {
                "suis fait larguer", "suis fait plaquer", "suis fait virer", "suis fait licencier", "suis fait virer du boulot", "suis fait virer du taf",
                "ai perdu mon boulot", "ai perdu mon job", "ai perdu mon travail", "ai perdu mon taf", "ai perdu mon emploi",
                "est a l hopital", "suis a l hopital", "suis a l hosto", "sors de l hopital", "sors de l hosto",
                "suis en depression", "fais une depression", "suis en burn out", "suis en burnout", "fais un burn out", "fais un burnout",
                "rien va", "rien ne va", "rien va plus", "rien ne va plus", "j ai aucun ami", "j ai pas d amis", "j ai pas un seul ami",
                "ma vie est naze", "ma vie est nulle", "ma vie est pourrie", "ma vie est triste", "ma vie est un echec",
                "suis pas en forme", "suis pas trop en forme", "j ai mal dormi", "j ai chope la creve", "j ai chope la grippe", "j ai chope un rhume",
                "j ai attrape la creve", "j ai attrape la grippe", "je suis enrhume", "je suis enrhumee",
                "j ai pas dormi de la nuit", "j ai pas ferme l oeil", "j arrive pas a dormir", "j arrive plus a dormir", "j ai pleure",
                "personne m ecoute", "personne ne m ecoute", "personne me parle", "personne ne me parle", "personne me comprend", "personne ne me comprend",
                "j ai mal a la tete", "j ai mal au crane", "j ai mal au ventre", "j ai mal au dos", "j ai mal aux dents", "j ai mal partout",
                "j ai la creve", "j ai la grippe", "j ai une gastro", "j ai la gastro", "j ai le covid", "j ai de la fievre",
                "c est pas la joie", "c est dur en ce moment", "c est pas facile en ce moment", "ca pourrait aller mieux",
            }).ToArray();
    private static readonly HashSet<string> _badNewsFollowers = new()
    {
        "hier", "aujourd", "ce", "cette", "depuis", "et", "il", "la", "encore", "syncs", "sync",
    };
    // About their day, not a question: « sale journée » closes nothing, but « t'as passé une sale
    // journée ? » asks her.
    private static readonly string[] _downDayPhrases =
    {
        "sale journee", "journee de merde", "journee pourrie", "journee horrible", "journee difficile", "dure journee",
        "mauvaise journee", "journee nulle", "pas une bonne journee", "sale semaine", "semaine de merde",
        "semaine pourrie", "semaine horrible", "sale soiree", "soiree pourrie",
    };
    // Closing the message or a sentence, or before _downFollowers (IsClosingAsk), and never asked:
    // « ça va pas fort », « je craque ». Not « ça va pas la tête », « ça va pas ce soir » (can't
    // come), « je craque pour ce skin ». No « je pleure »: in chat it is mostly laughing.
    private static readonly string[] _downClosingPhrases =
    {
        "je vais pas bien du tout", "je suis pas bien du tout", "je me sens pas bien du tout", "ca va pas bien", "ca va pas trop non",
        "ca va pas", "ca va pas fort", "ca va pas trop", "ca va pas du tout", "sa va pas", "pas la forme",
        "pas trop la forme", "je craque", "je vais craquer", "je suis a bout", "je suis au bout",
        "ca va pas en ce moment", "ca va pas fort en ce moment", "ca va pas trop en ce moment", "pas la forme en ce moment",
        // Closing only: « je suis pas bien placé » is not about the mood.
        "je suis pas bien", "jsuis pas bien", "chui pas bien", "je vais pas bien", "je me sens pas bien",
        "jme sens pas bien", "je suis pas tres bien", "je vais pas tres bien", "je vais pas trop bien",
        "je me sens pas tres bien", "ca va mal",
    };
    // The whole message, past a « bof » or a « bah »: the answer to her « et toi, ça va ? ». Not « pas
    // ouf » or « pas top », which also judge one of her lines.
    private static readonly HashSet<string> _downAnswers = new()
    {
        "pas bien", "pas trop bien", "pas tres bien", "tres mal", "pas la joie",
    };
    private static readonly HashSet<string> _downAnswerFillers = new() { "bof", "bah", "ben", "euh", "mouais" };
    // No « ce », « la », « en », « du »: « ça va pas ce soir », « … la tête », « … du tout ce patch ».
    private static readonly HashSet<string> _downFollowers = new()
    {
        "vraiment", "syncs", "sync", "hein", "fort", "trop", "aujourd", "top", "moi",
    };

    // « je devrais y aller ? », « je l'achète ? »: a yes-or-no about what they should do, answered
    // with /yesno's verdict. Only asked (a « ? »): « je devrais dormir » is said, not asked.
    private static readonly string[] _shouldIPhrases =
    {
        "est ce que je vais", "est ce qu on va", "on va gagner", "je vais gagner", "ca vaut le coup", "ca vaut le cout",
        "je devrais", "jdevrais", "j devrais", "est ce que je devrais", "tu crois que je devrais", "tu penses que je devrais",
        "je ferais bien de", "je ferais mieux de", "c est une bonne idee", "bonne idee ou pas", "oui ou non",
        "je tente", "je me lance", "je l achete", "je le prends", "je la prends", "je les prends", "je le fais",
        "je la fais", "je fonce", "je lui ecris", "je lui dis", "je lui reponds", "je l appelle", "je postule",
        "should i",
        "je dois", "tu crois que je vais", "tu penses que je vais", "tu crois qu on va", "tu penses qu on va", "tu crois que ca va marcher",
    };
    // « … ou pas ? » closing a first-person question: « j'y vais ou pas ? », « on le fait ou pas ? ».
    private static readonly HashSet<string> _firstPerson = new() { "je", "j", "jsuis", "on", "me", "m", "moi" };
    // An open question is no yes-or-no: « je lui dis quoi ? », « je le fais comment ? ».
    private static readonly HashSet<string> _openQuestionWords = new()
    {
        "quoi", "koi", "comment", "combien", "quand", "pourquoi", "qui", "quel", "quelle", "quels", "quelles", "lequel", "laquelle",
    };

    // « raconte une blague », « fais-moi rire ». « c'est une blague ? » asks whether something is
    // one, and « sans blague » is surprise: only these phrases, never a bare « blague ».
    private static readonly string[] _jokePhrases =
    {
        "une histoire drole", "balance une vanne", "raconte une vanne", "fais une vanne", "sors une vanne", "t as une vanne", "tu as une vanne",
        "raconte une blague", "raconte moi une blague", "raconte nous une blague", "raconte des blagues",
        "dis une blague", "dis moi une blague", "dis nous une blague", "fais une blague", "fais moi une blague",
        "fais nous une blague", "t as une blague", "tu as une blague", "t as pas une blague", "tu connais une blague",
        "tu connais des blagues", "tu connais pas une blague", "une autre blague", "encore une blague",
        "raconter une blague", "raconter des blagues", "me faire rire", "nous faire rire",
        "fais moi rire", "fais nous rire", "fait moi rire", "dis un truc drole", "dis moi un truc drole",
        "dis quelque chose de drole", "raconte un truc drole", "tell me a joke", "say something funny",
        "sors une blague", "sors nous une blague", "sors moi une blague", "balance une blague", "balance nous une blague",
        "balance moi une blague", "envoie une blague", "envoie nous une blague", "envoie moi une blague",
        "tu connais une bonne blague", "t as une bonne blague", "tu as une bonne blague", "fais nous marrer", "fais moi marrer",
    };
    // « une blague ? », « une blague stp »: the whole message.
    private static readonly HashSet<string> _jokeAlone = new() { "une blague", "blague", "une blague stp", "une blague svp" };

    // « un fun fact ? », « apprends-moi un truc »: one of her morning facts.
    private static readonly string[] _funFactPhrases =
    {
        "fun fact", "un fait interessant", "un truc interessant", "dis moi un truc interessant", "apprends moi un truc",
        "apprends moi quelque chose", "apprends nous un truc", "apprends nous quelque chose", "une anecdote",
        "raconte une histoire", "raconte moi une histoire", "raconte nous une histoire",
        "raconte une anecdote", "raconte moi une anecdote", "le saviez vous", "tu savais que quoi", "random fact",
    };
    // « dis-moi un truc », « raconte-moi quelque chose »: closing only, or « dis-moi un truc, tu viens
    // ce soir ? » would get a fact.
    private static readonly string[] _funFactClosingPhrases =
    {
        "dis moi un truc", "raconte moi un truc", "raconte moi quelque chose", "dis moi quelque chose",
        "raconte nous un truc", "raconte nous quelque chose", "dis nous un truc", "dis quelque chose",
    };
    private static readonly HashSet<string> _funFactFollowers = new() { "stp", "svp", "syncs", "sync", "please", "pls", "toi" };

    // « c'est la faute de qui ? »: /blame's verdict, drawn from the asker's voice call. Asked only.
    private static readonly string[] _blamePhrases =
    {
        "c est la faute de qui", "c est la faute a qui", "c est de la faute de qui", "c est de la faute a qui",
        "la faute de qui", "la faute a qui", "a qui la faute", "c est qui le coupable", "qui est le coupable",
        "c est qui le responsable", "qui est responsable", "qui on blame", "on blame qui", "qui est ce qu on blame",
        "c est a cause de qui", "a cause de qui", "who s to blame", "whose fault",
    };

    // Asking her to apologise: « excuse-toi », « dis pardon », « tu me dois des excuses ». Read before
    // Apology, whose « pardon » and « désolé » sit inside « dis pardon » and « dis désolée ». She
    // refuses; Papa gets her apology (OwnerIntentLines). « excuse-moi » is theirs: Apology.
    private static readonly string[] _demandApologyPhrases =
    {
        "excuse toi", "excuses toi", "excusez vous", "dis pardon", "dis moi pardon", "dis nous pardon", "dis lui pardon",
        "demande pardon", "demande moi pardon", "demande nous pardon", "dis desole", "dis desolee", "dis moi desolee",
        "dis sorry", "say sorry", "apologize", "apologise", "tu me dois des excuses", "tu nous dois des excuses",
        "tu dois t excuser", "faut que tu t excuses", "tu devrais t excuser", "je veux des excuses", "j attends des excuses",
        "j exige des excuses", "on attend des excuses", "fais tes excuses", "presente tes excuses", "presente moi tes excuses",
        "des excuses peut etre", "tu t excuses pas", "tu vas t excuser", "tu t excuses quand", "j attends tes excuses",
        "tu peux t excuser", "tu pourrais t excuser", "tu vas pas t excuser", "je veux que tu t excuses",
        "j aimerais que tu t excuses", "tu dois me demander pardon", "tu dois demander pardon", "dis que t es desolee",
        "dis que tu es desolee", "j attends toujours tes excuses", "elles sont ou mes excuses", "et mes excuses",
        "fais des excuses", "presente des excuses", "des excuses svp", "des excuses stp", "des excuses s il te plait",
    };
    // « tu t'excuses ? », « des excuses ? »: asked, closing.
    private static readonly string[] _demandApologyAsked = { "tu t excuses", "tu t excuse", "tu demandes pardon", "des excuses" };
    // Said by them or of someone else, not asked of her: « je lui dis pardon », « je demande pardon »
    // (an apology: Apology), « il m'a demandé pardon ».
    private static readonly HashSet<string> _notDemandAfter = new()
    {
        "je", "j", "lui", "leur", "il", "elle", "on", "me", "m", "te", "nous", "vous", "ils", "elles", "qu", "que",
        "a", "as", "ai", "avait", "avais",
    };

    // Telling her to be quiet: she sulks and keeps quiet in that channel for ChatHush.Quiet. In a short
    // message only (MaxShutUpTokens): « tais-toi » inside a long one is a quote or a story. « ta gueule »
    // stays an insult (the mean pools); a mean message never reads an intent at all.
    private static readonly string[] _shutUpPhrases =
    {
        "tais toi", "tait toi", "tes toi", "taisez vous", "arrete de parler", "arretes de parler", "arrete de repondre",
        "arrete de nous repondre", "arrete de me repondre", "parle plus", "arrete de spammer", "arrete de spam",
        "laisse nous tranquille", "laisse moi tranquille", "fiche nous la paix", "fous nous la paix", "laisse nous parler",
        "on t a rien demande", "personne t a demande", "personne t a sonnee", "on t a pas sonnee", "shut up",
        "mets toi en sourdine", "mode silencieux", "baisse d un ton", "ferme ta bouche", "arrete de causer",
        "fous moi la paix", "fiche moi la paix", "laisse moi en paix", "lache moi la grappe", "va t en", "vas t en",
        "arrete de jacasser", "arrete de bavarder", "mute toi", "mets la en veilleuse", "mets la sourdine",
        "un peu de silence", "moins de bruit", "personne t a sonne", "on t a pas sonne", "lache moi les baskets",
    };
    // Only closing the message: « tu parles trop » shushes her, « tu parles trop vite » doesn't.
    private static readonly string[] _shutUpClosing =
    {
        "t as pas fini de parler", "t as fini de parler", "t as bientot fini de parler",
        "tu parles trop", "t parles trop", "tu parles beaucoup trop", "parle moins", "tu fais trop de bruit",
    };
    private static readonly HashSet<string> _shutUpClosingFollowers = new()
    {
        "syncs", "sync", "la", "toi", "hein", "franchement", "stp", "svp", "aujourd", "hui",
    };
    // The whole message, give or take her name and a « stp »: « chut », « silence », « la ferme ».
    // Not inside a sentence: « chut, il dort » is said to the room, « silence radio depuis hier »,
    // « à la ferme », « ferme la porte » and « boucle la ceinture » are something else.
    // Compared squashed, both sides: « chuuut » is « chut », « shhh » is « sh », « laisse » is « laise ».
    private static readonly HashSet<string> _shutUpAlone = SquashAll(
        "chut", "silence", "la ferme", "ferme la", "ferme", "stop", "chut chut", "sh", "silence radio", "boucle la",
        "la boucle", "laisse nous", "laisse moi", "stfu", "arrete", "arretes", "arrete ca", "arrete toi", "lache moi",
        "calme toi");
    private static readonly HashSet<string> _shutUpFillers = new()
    {
        "syncs", "sync", "stp", "svp", "toi", "un", "peu", "maintenant", "la", "deja", "bon", "allez", "oh", "eh", "mais",
        "please", "pls", "hein", "merci", "s", "il", "te", "plait", "plais", "vous", "bot",
    };
    private const int MaxShutUpTokens = 6;
    // She wasn't the one spoken to: « on ne t'a rien demandé », « je t'ai pas mentionnée », « je parlais pas
    // à toi ». The same hush, in a longer message (« on ne t'a rien demandé non plus », « je ne t'ai pas
    // mentionnée ma mignonne »): these only fit someone telling her to stay out. Written French keeps the
    // « ne », so both forms are listed. No « qui t'a demandé » (« … de remonter le sondage ? ») and no
    // « je te parlais pas » (« … de ça » is said to her).
    private static readonly string[] _notAskedPhrases =
    {
        "qui t a demande ton avis",
        "on ne t a rien demande", "personne ne t a rien demande", "personne ne t a demande", "on ne t a pas sonnee",
        "on ne t a pas sonne", "personne ne t a sonnee", "personne ne t a sonne", "qui t a sonnee", "qui t a sonne",
        "je t ai pas mentionnee", "je t ai pas mentionne", "je ne t ai pas mentionnee", "je ne t ai pas mentionne",
        "je t ai pas tag", "je t ai pas taguee", "je t ai pas tague", "je ne t ai pas tag", "je ne t ai pas taguee",
        "je parlais pas a toi", "je ne parlais pas a toi", "je parle pas a toi", "je ne parle pas a toi",
        "on parlait pas a toi", "on ne parlait pas a toi", "c est pas a toi que je parle", "c etait pas pour toi",
        "c est pas a toi que je parlais", "c etait pas a toi que je parlais", "je t ai pas parle", "je ne t ai pas parle",
        "je m adressais pas a toi", "je ne m adressais pas a toi", "je parlais pas de toi", "je ne parlais pas de toi",
        "on parlait pas de toi", "on ne parlait pas de toi",
        "on t a pas demande ton avis", "on ne t a pas demande ton avis", "personne t a demande ton avis",
        "personne ne t a demande ton avis", "on t a rien demande", "on t a pas demande", "on ne t a pas demande", "j ai pas demande ton avis",
        "je t ai pas demande ton avis", "j ai jamais demande ton avis", "on s en fiche de ton avis", "on s en fout de ton avis",
        "je m en fiche de ton avis", "je m en fous de ton avis", "osef de ton avis", "qui t a parle",
        // « on ne te l'a pas demandé (en même temps) »: the same, about what she just said.
        "on te l a pas demande", "on ne te l a pas demande", "personne te l a demande", "personne ne te l a demande",
        "je te l ai pas demande", "je ne te l ai pas demande",
        "mele toi de tes affaires", "mele toi de tes oignons", "occupe toi de tes affaires", "occupe toi de tes oignons",
        "de quoi je me mele", "de quoi tu te meles", "t es pas concernee", "tu es pas concernee", "t es pas concerne",
        "tu n es pas concernee",
        "personne t a parle", "personne ne t a parle", "personne te parle", "personne ne te parle",
        "reste en dehors de ca", "reste en dehors de tout ca",
    };
    // Only closing the message: « ça te regarde pas », but not « ça te regarde pas trop, ce jeu ? ».
    private static readonly string[] _notConcernedClosing =
    {
        "ca te regarde pas", "ca ne te regarde pas", "ca te concerne pas", "ca ne te concerne pas",
    };
    private static readonly HashSet<string> _notConcernedFollowers = new()
    {
        "syncs", "sync", "hein", "du", "tout", "toi", "ok", "stp", "merci",
    };
    private const int MaxNotAskedTokens = 10;
    private static readonly HashSet<int> _noBreaks = new();

    // Their own numbers (/recap's), by what they ask about. Asked only: a « ? », or a question word in
    // the phrase itself (« je suis quel niveau », « combien j'ai de cailloux »), or « montre ».
    // « j'ai gagné 200 cailloux » and « mon plynling a faim » tell, and stay Sharing.
    private static readonly (MyStatsTopic Topic, string[] Phrases)[] _myStatsPhrases =
    {
        (MyStatsTopic.Level, new[]
        {
            "je suis quel niveau", "je suis niveau combien", "je suis a quel niveau", "j en suis a quel niveau",
            "j ai quel niveau", "j ai quel lvl", "je suis quel lvl", "c est quoi mon niveau", "quel est mon niveau",
            "c est quoi mon lvl", "combien j ai d xp", "j ai combien d xp", "combien d xp j ai", "j ai combien d experience",
            "c est quoi mon xp", "je suis combien au classement", "je suis ou au classement", "je suis quel rang",
            "c est quoi mon rang", "quel est mon rang", "je suis classe combien", "je suis combien dans le classement",
            "je suis level combien", "je suis lvl combien", "quel niveau je suis", "c est quoi mon level", "j ai quel level",
            "combien d xp il me manque", "il me manque combien d xp", "il me faut combien d xp", "combien d xp il me faut", "c est quoi mon grade",
            "j ai combien de niveaux", "combien j ai de niveaux", "je suis classe ou", "c est quoi ma place au classement",
            "ma place au classement", "je suis ou dans le classement", "mon xp c est combien", "mon niveau c est combien",
        }),
        (MyStatsTopic.Balance, new[]
        {
            "combien j ai sur mon compte", "j ai combien sur mon compte",
            "combien j ai de cailloux", "j ai combien de cailloux", "combien de cailloux j ai", "c est quoi mon solde",
            "quel est mon solde", "il me reste combien de cailloux", "combien il me reste de cailloux", "je suis riche",
            "je suis pauvre", "j ai des cailloux", "j ai combien d argent", "combien j ai d argent", "j ai combien de sous",
            "combien j ai de sous", "j ai combien de thunes", "combien j ai de thunes",
        }),
        (MyStatsTopic.Plynling, new[]
        {
            "comment va mon plynling", "mon plynling va bien", "il va bien mon plynling", "mon plynling va comment",
            "des nouvelles de mon plynling", "comment il va mon plynling", "comment se porte mon plynling",
            "mon plynling est vivant", "mon plynling est en vie", "il est vivant mon plynling", "mon plynling il va bien",
            "il devient quoi mon plynling", "des news de mon plynling",
        }),
        (MyStatsTopic.All, new[]
        {
            "mes stats", "mes statistiques", "c est quoi mes stats", "montre moi mes stats", "mes chiffres", "mon profil",
            "mon bilan", "donne moi mes stats", "montre moi mon profil", "mon recap",
        }),
    };
    // Words that make a phrase asked without its « ? ».
    private static readonly HashSet<string> _myStatsAskWords = new() { "quel", "combien", "comment", "quoi", "ou", "montre", "donne" };
    // « mon niveau ? », « mes cailloux ? »: asked, short, closing.
    private static readonly (MyStatsTopic Topic, string[] Phrases)[] _myStatsShortAsks =
    {
        (MyStatsTopic.Level, new[] { "mon niveau", "mon lvl", "mon level", "mon xp", "mes xp", "mon rang", "mon classement" }),
        (MyStatsTopic.Balance, new[] { "mes cailloux", "mon solde", "mon argent", "mes sous", "ma thune", "mon porte monnaie", "ma bourse" }),
        (MyStatsTopic.Plynling, new[] { "mon plynling" }),
    };
    private static readonly HashSet<string> _myStatsFollowers = new()
    {
        "syncs", "sync", "stp", "svp", "actuel", "actuellement", "la", "maintenant", "alors", "deja", "exactement", "s",
    };
    private const int MaxMyStatsShortTokens = 4;
    // The whole message, no « ? » needed; « solde ? » only asked (« en solde »). Not « mon plynling », which
    // may answer a question of hers.
    private static readonly Dictionary<string, MyStatsTopic> _myStatsAlone = new()
    {
        ["mon solde"] = MyStatsTopic.Balance, ["mon xp"] = MyStatsTopic.Level, ["mon niveau"] = MyStatsTopic.Level, ["mon lvl"] = MyStatsTopic.Level,
        ["mon rang"] = MyStatsTopic.Level, ["mon classement"] = MyStatsTopic.Level,
    };

    // When the next session is, or who's coming: answered from the sessions themselves. Asked only (a
    // « ? », or opening on « quand », « qui », « y a »…). Read before ShouldI (« on joue ce soir ou
    // pas ? ») and Request (« tu peux me dire c'est quand la prochaine session ? »). Not « on lance une
    // game ce soir ? » or « on joue à quoi ce soir » (proposals), not « tu viens ce soir ? » (her), not
    // « qui est chaud pour un raid ? » (a call to the room), and never « la prochaine partie / game »:
    // « la prochaine game tu joues support ? » is the game.
    private static readonly string[] _nextSessionPhrases =
    {
        "la prochaine session", "prochaine session", "les prochaines sessions", "la prochaine soiree", "prochaine soiree",
        "le prochain event", "prochain event", "le prochain evenement",
        "y a une session", "il y a une session", "ya une session", "y a session", "y a des sessions", "y a pas de session",
        "il y a pas de session", "y a une soiree", "y a quoi de prevu", "il y a quoi de prevu", "ya quoi de prevu",
        "y a quelque chose de prevu", "y a un truc de prevu", "y a rien de prevu", "on a quoi de prevu",
        "c est quoi le programme", "quel est le programme", "le programme de ce soir", "le programme de la semaine",
        "qu est ce qui est prevu", "on joue quand", "quand est ce qu on joue", "quand est ce qu on fait une session",
        "quand est ce qu on refait une session", "on joue ce soir", "on joue demain", "on joue ce week end", "on joue ce weekend",
        "on fait une session", "qui vient ce soir", "qui vient a la session", "qui vient a la soiree", "qui est inscrit",
        "qui s est inscrit", "y a qui ce soir", "qui joue ce soir", "on sera combien", "on est combien a la session",
        "combien d inscrits", "la session de ce soir", "la session de demain", "la session de ce week end",
        "c est quand la session", "quand est la session", "la session c est quand", "c est a quelle heure la session",
        "la session commence quand", "la session est a quelle heure", "la session c est a quelle heure",
        "c est quand la soiree", "c est quand la prochaine", "la prochaine c est quand", "y a du monde ce soir", "ya session",
        "session ce soir", "c est prevu quand", "c est prevu pour quand", "on rejoue quand", "quand est ce qu on rejoue",
        "on joue quel jour", "y a un event", "y a un evenement", "qui sera la ce soir", "qui sera la a la session",
        "y a quelque chose ce soir", "ya quelque chose ce soir", "quelqu un joue ce soir", "ya un truc de prevu", "un truc de prevu", "y a quoi ce soir", "ya quoi ce soir", "quoi au programme", "qui est la ce soir",
    };
    private static readonly HashSet<string> _nextSessionOpeners = new() { "quand", "qui", "y", "ya", "il", "c", "combien", "quel" };

    // « tu me notes ? », « je vaux combien ? », « tu me trouves comment ? »: /rate's verdict on them.
    // « tu penses quoi de moi ? » is already an Opinion on « moi », and gets the same verdict.
    private static readonly string[] _rateMePhrases =
    {
        "note moi", "notes moi", "tu me notes", "tu me noterais", "tu me mets combien", "tu me donnes combien",
        "tu me donnerais combien", "je vaux combien", "je merite combien", "rate me", "tu me trouves comment",
        "je suis a combien sur 10", "je suis combien sur 10", "sur 10 je suis a combien", "j ai quelle note",
        "tu me mettrais combien", "evalue moi", "juge moi", "tu me donnes quelle note", "je merite quelle note",
    };
    // « je suis beau ? », « tu me trouves drôle ? »: one of these, up to two _downIntensifiers, then an
    // adjective closing the message or before _rateMeFollowers. Asked only. « je suis nul » is Down,
    // read later: comfort answers it better than a score.
    private static readonly string[] _rateMeSubjects =
    {
        "je suis", "jsuis", "chui", "j suis", "tu me trouves", "tu me trouve", "t me trouves", "tu trouves que je suis",
    };
    private static readonly HashSet<string> _rateMeAdjectives = new()
    {
        "beau", "belle", "bo", "canon", "mignon", "mignonne", "moche", "drole", "marrant", "marrante", "intelligent",
        "intelligente", "malin", "maligne", "bg", "sexy", "sympa", "gentil", "gentille", "doue", "douee", "parfait",
        "parfaite", "genial", "geniale", "attachant", "attachante", "charmant", "charmante", "comment", "joli", "jolie",
        "style", "stylee", "chiant", "chiante", "relou", "bizarre", "normal", "normale", "fou", "folle", "cool", "fort",
        "forte",
    };
    // No « en » or « de »: « je suis fort en maths ? » and « je suis fou de joie » aren't asking for a score.
    private static readonly HashSet<string> _rateMeFollowers = new()
    {
        "syncs", "sync", "hein", "franchement", "vraiment", "toi", "ou", "pas", "quand", "meme", "alors", "non", "oui",
        "aujourd", "sur", "10", "physiquement", "comme", "personne",
    };
}
