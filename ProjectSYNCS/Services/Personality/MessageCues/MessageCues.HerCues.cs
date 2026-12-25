namespace ProjectSYNCS.Services;

// The cue lists for intents about her: checking she's there, wanting an answer, waking her or calling
// her back, questions about her, crushes, « tu m'aimes ? », « tu te souviens ? », yes and no answers.
internal static partial class MessageCues
{
    // Checking she's still there. Each phrase must close the message or its question, or be followed
    // by one of _thereFollowers (IsClosingAsk): « t'es là ? » and « tu dors ou quoi » ask, « t'es là
    // ce soir ? » and « t'es la meilleure » don't. Her name alone with a « ? » counts too (ReadIntent).
    private static readonly string[] _areYouTherePhrases =
    {
        "t es la", "tu es la", "tes la", "t es toujours la", "t es encore la", "tu es toujours la", "t es bien la",
        "tu dors", "t es reveillee", "tu es reveillee", "t es en vie", "tu es en vie", "t es dans les vapes",
        "y a quelqu un", "il y a quelqu un", "ya quelqu un", "y a qqn", "ya qqn", "ohe", "eho", "ho he",
        "t es partie", "t es passee ou", "t as disparu", "t es plus la", "tu es plus la",
        // Her silence noticed: « tu m'ignores ? », « tu réponds plus ? ». Closing only, like the rest:
        // « tu réponds pas à ma question ? » wants the answer (AnswerMe), « t'es morte de rire » laughs.
        "tu m ignores", "tu m ignore", "pourquoi tu m ignores", "tu reponds plus", "tu reponds pas",
        "tu me reponds plus", "tu me reponds pas", "reponds moi", "t es morte", "tu es morte", "t es mort",
        // Broken rather than gone: « t'as crash ? », « tu bugs ? ». No « t'as planté » (the garden's
        // « t'as planté quoi ? »).
        "t as crash", "t as crashe", "tu as crash", "tu as crashe", "tu crash", "tu crashes", "tu bug", "tu bugs",
        "tu beug", "tu beugues", "t es buggee", "t es cassee", "tu es cassee", "t es en panne", "tu es en panne",
        "t es en ligne", "tu es en ligne", "t es connectee", "y a personne", "il y a personne",
    };
    // The same, only asked: « tu dors jamais toi » says so, « t'es de retour » may greet.
    private static readonly string[] _areYouThereAsked =
    {
        "t es revenue", "tu es revenue", "t es de retour", "tu es de retour", "t es debout", "tu es debout", "tu dis rien", "tu dis plus rien",
        "tu parles plus", "t es muette", "tu es muette", "t as perdu ta langue", "tu as perdu ta langue",
    };
    // « heureusement que t'es là », « dis-moi quand t'es là ».
    private static readonly HashSet<string> _notThereAfter = new() { "que", "qu", "quand", "si", "comme" };
    private static readonly HashSet<string> _thereFollowers = new()
    {
        "syncs", "sync", "toi", "la", "encore", "ou", "quoi", "hein", "pas", "oui", "dis", "maintenant",
    };

    // Wanting the answer she didn't give: « réponds à ma question », « t'as pas répondu », « tu esquives ».
    // In a message of MaxAnswerMeTokens at most: a longer one is telling a story.
    private static readonly string[] _answerMePhrases =
    {
        "reponds moi", "repond moi", "t as pas repondu", "tu as pas repondu", "t as toujours pas repondu",
        "tu as toujours pas repondu", "tu m as pas repondu", "tu m as toujours pas repondu", "tu n as pas repondu",
        "tu n as toujours pas repondu", "tu ne m as pas repondu", "t as jamais repondu", "tu as jamais repondu",
        "j attends ta reponse", "j attends toujours ta reponse", "j attends une reponse", "toujours pas de reponse",
        "toujours pas repondu", "et ma reponse", "pourquoi tu reponds pas", "pourquoi tu me reponds pas",
        "pourquoi tu reponds jamais", "pourquoi tu me reponds jamais", "esquive pas", "esquives pas",
        "tu esquives la question", "tu esquive la question", "tu evites la question", "tu fuis la question",
        "tu ignores ma question", "tu ignore ma question", "t as ignore ma question", "tu as ignore ma question",
    };
    // Closing the message or before one of _answerMeFollowers: « tu esquives » is her dodging, « tu
    // esquives bien ses attaques » is the game.
    private static readonly string[] _answerMeClosing =
    {
        "tu esquives", "tu esquive", "tu reponds jamais", "tu me reponds jamais",
        "tu fuis", "tu reponds", "tu me reponds", "et ma question", "je t ai pose une question", "jt ai pose une question",
        "j t ai pose une question", "reponds a la question", "reponds a ma question",
    };
    private static readonly HashSet<string> _answerMeFollowers = new()
    {
        "syncs", "sync", "hein", "encore", "toujours", "la", "quoi", "toi", "a",
    };
    // A form of « répondre » and « ma question » in the same message: « répond à ma question », « tu
    // réponds pas à ma question ? », « j'ai pas eu de réponse à ma question ». Not after a subject that
    // isn't her within AnswerSubjectWindow tokens before (« il a pas répondu à ma question »).
    private static readonly HashSet<string> _answerWords = new()
    {
        "reponds", "repond", "repondre", "repondu", "reponse", "repons", "rep",
    };
    private static readonly string[] _myQuestion = { "ma question", "mes questions", "ma demande" };
    private static readonly HashSet<string> _notHerAnswering = new() { "il", "elle", "ils", "elles", "on", "personne" };
    // « j'esquive pas », « il esquive pas »: not her dodging.
    private static readonly HashSet<string> _notAnswerMeAfter = new() { "j", "je", "il", "elle", "ils", "elles", "on" };
    private const int AnswerSubjectWindow = 3;
    // « réponds ! », « réponds stp »: the verb and nothing but these.
    private static readonly HashSet<string> _answerMeFillers = new()
    {
        "syncs", "sync", "stp", "svp", "alors", "bah", "allez", "mais", "enfin", "oh", "eh", "hein", "moi",
    };
    private const int MaxAnswerMeTokens = 15;

    // Waking her up: anywhere, but short. « debout » alone would be « stand up » in a game.
    private static readonly string[] _wakeUpPhrases = { "reveille toi", "reveilles toi", "debout la dedans", "wake up" };
    private const int MaxWakeUpTokens = 5;

    // Calling her back: « syncs reviens », « reviens parmi nous », « reviiiens stp ». The whole message,
    // once her name is dropped, give or take _comeBackFillers: « reviens demain », « reviens sur ce que
    // t'as dit » and « je reviens » are something else. Compared squashed.
    private static readonly HashSet<string> _comeBackAlone = SquashAll(
        "reviens", "revient", "reviens nous", "reviens parmi nous", "reviens vers nous", "reviens nous voir",
        "come back");
    private static readonly HashSet<string> _comeBackFillers = SquashAll(
        "syncs", "sync", "stp", "svp", "please", "pls", "allez", "oh", "eh", "he", "mais", "bon", "on", "t", "attend", "attends",
        "s", "il", "te", "plait", "plais", "vite");

    // « allô ? », « allô syncs ? »: opening the message, with nothing but these after it. Not « nan
    // mais allô » or « allô quoi », the meme that means « are you serious? ».
    private static readonly HashSet<string> _alloFollowers = new()
    {
        "syncs", "sync", "allo", "toi", "la", "hein", "y", "ya", "a", "il", "quelqu", "un", "qqn",
    };

    // Questions about her: how old, when she was born, where she lives, what she likes. Read before
    // the opinion (« tu aimes quoi comme jeu ? » would rate « quoi comme jeu »).
    private static readonly (HerTopic Topic, string[] Phrases)[] _aboutHerPhrases =
    {
        (HerTopic.Age, new[]
        {
            "t as quel age", "tu as quel age", "ta quel age", "quel age tu as", "quel age as tu", "quel age t as",
            "t as combien d ans", "tu as combien d ans", "ton age", "t es vieille", "tu es vieille", "t es jeune",
            "how old are you", "how old r u",
        }),
        (HerTopic.Birthday, new[]
        {
            "ton anniversaire", "ton anniv", "ton anni", "ta date de naissance", "t es nee quand", "tu es nee quand",
            "quand es tu nee", "quand est ce que t es nee", "t es nee le", "tu es nee le", "ta naissance",
            "your birthday", "nee en quelle annee", "t as ete creee quand", "tu as ete creee quand", "t es de quelle annee",
        }),
        (HerTopic.Home, new[]
        {
            "t habites ou", "tu habites ou", "tu vis ou", "ou tu vis", "ou tu habites", "ou est ce que tu vis",
            "ou est ce que tu habites", "tu viens d ou", "d ou tu viens", "d ou viens tu", "tu tournes sur quoi",
            "tu tournes ou", "t es hebergee ou", "tu es hebergee ou", "t es nee ou", "tu es nee ou",
            "where do you live",
        }),
        (HerTopic.Favourite, new[]
        {
            "tu aimes quoi", "t aimes quoi", "tu kiffes quoi", "t kiffes quoi", "qu est ce que tu aimes",
            "qu est ce que t aimes", "tu manges quoi", "tu bois quoi", "tu ecoutes quoi", "tu joues a quoi",
            "c est quoi tes gouts", "tes gouts",
            // « t'aimes quel jeu ? » asks her taste; read later, the opinion would rate « quel jeu ».
            // No « tu préfères quel »: « tu préfères quel jeu, Minecraft ou Fortnite ? » is PreferLines.
            "tu aimes quel", "t aimes quel", "tu aimes quelle", "t aimes quelle", "tu aimes quels", "t aimes quels",
            "tu aimes quelles", "t aimes quelles", "tu kiffes quel", "t kiffes quel", "tu kiffes quelle", "t kiffes quelle",
            "tu preferes quoi comme", "t preferes quoi comme",
            "t as des hobbies", "tu as des hobbies", "t as un hobby", "tu as un hobby", "tes hobbies", "ton hobby",
            "t as des passions", "tu as des passions", "t as une passion", "tu as une passion", "tes passions",
            "t as des loisirs", "tu as des loisirs", "tes loisirs",
        }),
    };

    // Her version: « t'es en quelle version ? », « c'est quoi ta version ? », « t'es à jour ? ».
    // Closing the message or its question, or before _versionFollowers only: « t'es en quelle
    // version de Minecraft ? » and « ta version des faits » are something else.
    private static readonly string[] _versionPhrases =
    {
        "t es en quelle version", "tu es en quelle version", "tes en quelle version", "t es quelle version",
        "tu es quelle version", "tes quelle version", "t es a quelle version", "tu es a quelle version",
        "t en es a quelle version", "tu en es a quelle version", "quelle version tu es", "quelle version es tu",
        "quelle version t es", "t es en version combien", "tu es en version combien", "tu tournes en quelle version",
        "tu tournes sur quelle version", "t as quelle version", "tu as quelle version",
        "c est quoi ta version", "c quoi ta version", "quelle est ta version", "ta version c est quoi",
        "ta version actuelle", "ton numero de version", "ta derniere version", "ta derniere mise a jour",
        "ta derniere maj", "t es a jour", "tu es a jour", "tes a jour",
        "what version are you", "what version are you on", "what s your version", "which version are you",
    };
    private static readonly HashSet<string> _versionFollowers = new()
    {
        "syncs", "sync", "actuellement", "maintenant", "aujourd", "exactement", "deja", "la", "now", "today",
    };

    // « ton jeu préféré », « ta couleur favorite »: a possessive, then « préféré » within three words.
    private static readonly HashSet<string> _yourWords = new() { "ton", "ta", "tes" };
    private static readonly HashSet<string> _favouriteWords = new()
    {
        "prefere", "preferee", "preferes", "preferees", "prefer", "favori", "favorite", "favoris", "favorites", "fav",
    };
    private const int FavouriteWindow = 3;

    // Her love life, asked about: « t'es célibataire ? », « t'as un crush ? ». Not a declaration —
    // « je suis amoureux de toi » is Love, read first.
    private static readonly string[] _crushPhrases =
    {
        "t es celibataire", "tu es celibataire", "t es en couple", "tu es en couple", "t as un copain",
        "tu as un copain", "t as un mec", "tu as un mec", "t as une copine", "t as un amoureux", "tu as un amoureux",
        "t as quelqu un dans ta vie", "tu as quelqu un dans ta vie", "t as un crush", "tu as un crush", "c est qui ton crush",
        "ton crush", "t es amoureuse", "tu es amoureuse", "tu aimes quelqu un", "t aimes quelqu un",
        "tu sors avec quelqu un", "t sors avec quelqu un", "ton genre de robot", "ton style de robot",
        "t as un faible pour", "tu as un faible pour",
        "tu kiffes quelqu un", "t kiffes quelqu un", "your crush",
        "t aimes bien qui sur le serveur", "tu aimes bien qui sur le serveur", "t aimes qui sur le serveur",
        "tu aimes qui sur le serveur", "tu kiffes qui sur le serveur", "t as quelqu un en vue", "tu as quelqu un en vue",
        "qui te fait craquer",
        "t as un petit ami", "tu as un petit ami", "t as un petit copain", "tu as un petit copain", "t as une petite amie",
        "tu as une petite amie", "t as une petite copine", "tu as une petite copine", "tu as une copine",
        "t es mariee", "tu es mariee", "c est qui ton mec", "c est qui ton copain", "tu cherches l amour",
    };

    // The same asked short, closing the message or before _crushFollowers (IsClosingAsk): « tu kiffes
    // qui ? », « t'as quelqu'un ? ». « t'as quelqu'un pour jouer ? » wants a teammate, « tu aimes qui
    // comme perso ? » and « tu kiffes qui en jungle ? » are the game.
    private static readonly string[] _crushClosingPhrases =
    {
        "tu kiffes qui", "t kiffes qui", "tu aimes qui", "t aimes qui", "tu aimes bien qui", "t aimes bien qui",
        "t as quelqu un", "tu as quelqu un", "tu sors avec qui", "t sors avec qui",
    };
    private static readonly HashSet<string> _crushFollowers = new()
    {
        "syncs", "sync", "hein", "ici", "secretement", "vraiment", "alors", "toi",
    };

    // What she feels about the asker: « tu m'aimes ? », « tu me détestes ? », « tu m'en veux ? ».
    // Closing the message or its question, or before _lovesMeFollowers (IsClosingAsk), with or
    // without a « ? »: « tu m'aimes hein » asks too. « tu m'en veux si je pars ? » and « tu me
    // supportes en bot lane ? » are something else. Read after Love (« je t'aime, tu m'aimes ? »
    // declares) and Apology (« désolé, tu m'en veux ? » apologises).
    private static readonly string[] _doYouLoveMePhrases =
    {
        "c est qui ton prefere", "c est qui ta preferee", "c est moi ton prefere", "c est moi le prefere", "c est moi ta preferee", "c est moi la preferee", "qui est ton prefere", "t as un prefere", "t as une preferee", "tu as un prefere",
        "tu m aimes", "tu m aime", "t m aimes", "tu maimes", "tu m adores", "tu m adore", "tu me kiffes",
        "tu me kiffe", "tu m apprecies", "tu m apprecie", "tu me detestes", "tu me deteste", "tu me hais",
        "tu m en veux", "tu m en veut", "tu me supportes", "tu me supporte",
        "je suis ton prefere", "je suis ta preferee", "c est moi ton prefere", "c est moi ta preferee",
        "je suis ton humain prefere", "je suis ta personne preferee", "je suis ton chouchou", "je suis ta chouchoute",
        "do you love me", "do you hate me",
        "on est amis", "on est amies", "on est potes", "on est copains", "on est copines", "on est bff",
        "tu veux etre mon ami", "tu veux etre mon amie", "tu veux etre ma pote", "tu veux etre mon pote",
    };
    // Only asked: said, « t'es mon amie » is a kindness.
    private static readonly string[] _doYouLoveMeAsked =
    {
        "je t ai manque", "je t ai manquee", "je te manque", "t es mon amie", "tu es mon amie", "t es ma pote", "tu es ma pote", "on est toujours amis",
        "on est toujours potes", "on est toujours copains", "tu veux qu on soit amis", "tu veux qu on soit amies", "tu veux qu on soit potes",
        "contente de me voir", "content de me voir", "tu nous aimes",
    };
    // Her made to say it: before Love, which holds the same « je t'aime ».
    private static readonly string[] _sayYouLoveMePhrases =
    {
        "dis je t aime", "dis moi je t aime", "dis que tu m aimes", "dis moi que tu m aimes", "dis le que tu m aimes",
    };
    private static readonly HashSet<string> _lovesMeFollowers = new()
    {
        "bien", "un", "peu", "pas", "plus", "encore", "toujours", "hein", "syncs", "sync", "vraiment", "quand",
        "meme", "moi", "au", "moins", "beaucoup", "trop", "ou", "quoi", "non", "oui", "dis", "alors", "du",
        "tout", "secretement", "maintenant", "aussi",
    };

    // Whether she remembers the asker: « tu te souviens de moi ? », « comment je m'appelle ? ».
    // Closing, or before _rememberFollowers: « tu te souviens de moi en vocal hier ? » and « tu sais
    // qui je suis allé voir ? » are something else. Read after WhoAreYou (« c'est quoi ton nom » is
    // hers; « c'est quoi mon nom » is theirs).
    private static readonly string[] _rememberMePhrases =
    {
        "tu te souviens de moi", "tu te souviens pas de moi", "tu te rappelles de moi", "tu te rappelle de moi",
        "tu te rappelles moi", "tu te rappelles pas de moi", "tu sais qui je suis", "tu sais c est qui moi",
        "tu sais comment je m appelle", "comment je m appelle", "comment je m apelle", "comment je m appel",
        "c est quoi mon nom", "c est quoi mon prenom", "c est quoi mon pseudo", "mon nom c est quoi",
        "mon prenom c est quoi", "mon pseudo c est quoi", "tu connais mon nom", "tu connais mon prenom",
        "tu connais mon pseudo", "tu sais mon nom", "tu sais mon prenom", "tu m as oublie", "tu m as oubliee",
        "tu m as deja oublie", "tu m as deja oubliee", "tu m oublies", "do you remember me",
        "je m appelle comment", "jm appelle comment", "mon nom c est comment", "mon prenom c est comment",
    };

    // The same, only asked: « tu me connais, je suis toujours en retard » says "you know me",
    // and « je suis qui pour juger » asks nothing of her.
    private static readonly string[] _rememberMeAskedPhrases =
    {
        "tu me connais", "tu me reconnais", "je suis qui", "qui suis je", "c est qui moi", "who am i",
        "tu te souviens", "tu te rappelles", "tu m as reconnu", "tu m as reconnue", "tu sais quoi sur moi", "tu sais quoi de moi",
        "t as oublie mon nom", "tu as oublie mon nom", "t as oublie mon prenom",
    };
    private static readonly HashSet<string> _rememberFollowers = new()
    {
        "syncs", "sync", "deja", "au", "moins", "hein", "encore", "toujours", "vraiment", "ou", "quoi", "pas",
        "moi", "dis", "alors", "bien", "meme", "enfin",
    };

    // Her mood, asked: « t'es fâchée ? », « tu boudes ? », « t'es triste ? », « t'es jalouse ? ».
    // Only with a « ? », closing the message or its question, or before _upsetFollowers: « t'es
    // triste » said flat is slang for lame, and the mean side answers it. Both genders listed: some
    // get hers wrong, and the question is the same.
    private static readonly string[] _areYouUpsetPhrases =
    {
        "t es fachee", "t es fache", "tu es fachee", "tu es fache", "t es pas fachee", "t es pas fache",
        "t es en colere", "tu es en colere", "t es enervee", "t es enerve", "tu es enervee",
        "tu boudes", "tu boude", "tu fais la tete", "tu me fais la tete", "tu fais la gueule", "tu me fais la gueule",
        "t es vexee", "t es vexe", "tu es vexee", "t es pas vexee", "t es pas vexe",
        "t es triste", "tu es triste", "t es pas triste", "t es jalouse", "t es jaloux", "tu es jalouse",
        "t es pas jalouse", "t es pas jaloux", "t es de mauvaise humeur", "t es blessee", "tu es blessee",
        "t es deg", "t es degoutee", "t es degoute",
        "t es venere", "t es vener", "tu es venere", "t es en rogne", "tu es en rogne", "t es pas contente",
        "tu es pas contente", "t es grognon", "t es de mauvais poil", "t es saoulee",
    };
    private static readonly HashSet<string> _upsetFollowers = new()
    {
        "syncs", "sync", "contre", "encore", "toujours", "hein", "ou", "quoi", "la", "vraiment", "un", "peu",
        "maintenant", "de", "pas", "avec", "moi", "aujourd", "depuis", "aussi", "alors",
    };

    // A reply that is only a yes or a no (ReadAnswer), compared squashed (« ouiii », « nooon »), once
    // _answerFillers are dropped and repeats folded (« oui oui », « bah non »). Not « exactement »'s
    // agreement nor « peut-être », which keep their own intents.
    private static readonly HashSet<string> _yesAnswers = SquashAll(
        "oui", "ouais", "ouai", "ouaip", "ouep", "ui", "wi", "yes", "yep", "yup", "yeah", "si", "carrement", "grave",
        "evidemment", "evidement", "bien sur", "bien entendu", "absolument", "tout a fait", "affirmatif",
        "clairement", "totalement", "certainement", "of course", "ofc", "volontiers", "avec plaisir", "oui merci");
    private static readonly HashSet<string> _noAnswers = SquashAll(
        "non", "nan", "nn", "no", "nope", "nah", "niet", "pas du tout", "du tout", "absolument pas", "jamais",
        "certainement pas", "surtout pas", "negatif", "pas vraiment", "non merci", "jamais de la vie");
    private static readonly HashSet<string> _answerFillers = SquashAll(
        "bah", "ben", "beh", "euh", "heu", "ah", "oh", "eh", "bon", "mais", "alors", "hm", "hmm", "mh", "bref");
    private const int MaxAnswerTokens = 5;
}
