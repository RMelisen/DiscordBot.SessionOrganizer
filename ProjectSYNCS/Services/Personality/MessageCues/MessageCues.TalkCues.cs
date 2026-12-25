namespace ProjectSYNCS.Services;

// The cue lists for intents: talk (love, apologies, greetings, agreement, retorts, requests). What is
// about her is in HerCues.
internal static partial class MessageCues
{
    // ---- Intents ----------------------------------------------------------
    // What a message aimed at her is doing (ChatIntent). Phrases, not bare words, as on the mean
    // side: a phrase is nearly always meant, a bare word misfires. Every cue is lowercase,
    // accent-stripped and survives TypedText.Words — the apostrophe becomes a space, so
    // « t'es qui » is "t es qui". Matched on adjacent tokens, raw or squashed.
    // Chat spellings included: the apostrophe dropped (« jtaime », « je taime »), glued (« jtm »),
    // SMS (« jt »), English. A negator inside a phrase breaks it (« je suis pas amoureux de toi »).
    private static readonly string[] _lovePhrases =
    {
        "je t aime", "jtm", "jtaime", "jt aime", "je taime", "je t adore", "jt adore", "je tadore",
        "je te kiffe", "jte kiffe", "je t kiffe", "je craque pour toi",
        "je suis amoureux de toi", "je suis amoureuse de toi", "amoureux de toi", "amoureuse de toi",
        "je suis fou de toi", "je suis folle de toi",
        "on t aime", "on t adore", "tu me plais", "t es l amour de ma vie", "tu es l amour de ma vie", "t es la femme de ma vie", "tu es la femme de ma vie", "je tiens a toi", "marry me", "tu veux etre ma petite amie", "veux tu etre ma petite amie",
        "sois ma petite amie", "tu veux etre ma copine", "tu veux etre ma meuf", "sois ma copine", "tu veux etre ma valentine",
        "epouse moi", "epouses moi", "tu veux m epouser", "veux tu m epouser", "marie toi avec moi",
        "je veux t epouser", "on se marie", "tu veux te marier avec moi", "marions nous",
        "sors avec moi", "tu veux sortir avec moi", "on sort ensemble",
        "jtd", "jtadore", "jtkiffe", "je te love", "jte love", "je t apprecie", "jt apprecie",
        "t es mon crush", "tu es mon crush", "je crush sur toi", "j ai un crush sur toi", "t es mon amour",
        "love you", "i love you", "love u", "luv u", "luv you", "love ya", "ily", "ilysm",
        // Missing her is the same affection, answered from the same pool.
        "tu m as manque", "tu m a manque", "tu m avais manque", "tu m as trop manque", "tu m as grave manque",
        "tu nous as manque", "tu me manques", "tu me manque", "tu me manques trop", "i missed you", "missed you", "miss you",
    };

    // « excuse » alone is left out: « c'est une excuse » is the noun. So is a bare « je voulais
    // pas »: « je voulais pas venir » apologises for nothing.
    private static readonly string[] _apologyPhrases =
    {
        "je le pensais pas", "je pensais pas ce que j ai dit", "on se reconcilie",
        "pardon", "pardonne moi", "pardonnez moi", "desole", "desolee", "desoler", "dsl", "dsle", "deso",
        "excuse moi", "excusez moi", "je m excuse", "mes excuses", "toutes mes excuses", "scuse moi",
        "sorry", "sry", "sowwy", "my bad", "my b", "mea culpa",
        "c est ma faute", "c ma faute", "ma faute", "je regrette", "je retire ce que j ai dit", "j ai abuse",
        "tu me pardonnes", "tu me pardonne", "tu m excuses", "tu m excuse",
        "je voulais pas te vexer", "je voulais pas te blesser", "je voulais pas dire ca",
        "pas fait expres", "c etait pas expres", "c etait pas voulu", "mille excuses", "c etait pas contre toi", "c est pas contre toi",
        "j ai ete mechant", "j ai ete mechante",
    };

    // « oups » apologises only as (nearly) the whole reply: « oups j'ai raté le boss » is about the
    // boss. So does « je voulais pas », which is the whole reply at three tokens.
    private static readonly string[] _apologyShortWords = { "oups", "oops", "oupsi", "whoops", "je voulais pas" };
    private const int MaxShortApologyTokens = 3;
    // Taking back a jab: « je rigolais », « c'était pour rire ». Short only: « je rigolais avec Luca
    // hier » tells a story.
    private static readonly string[] _backpedalPhrases =
    {
        "je rigolais", "jrigolais", "je plaisantais", "je blaguais", "je deconnais", "jdeconnais", "je retire",
        "c etait pour rire", "c etait pour de rire", "c etait une blague", "c etait pour plaisanter", "c est pour rire",
        "je disais ca pour rire", "je dis ca pour rire", "c etait de l humour", "just kidding", "jk",
        "je rigole", "jrigole", "je plaisante", "je blague", "je deconne", "jdeconne", "jdec", "je te taquine", "jte taquine", "je te charrie",
        "c est pour rigoler", "c etait pour rigoler", "c est une blague", "c est de l humour", "c est de l ironie", "c etait de l ironie",
        "c est ironique", "c etait ironique", "c est du second degre", "c etait du second degre",
    };
    private static readonly HashSet<string> _backpedalFollowers = new()
    {
        "hein", "mdr", "lol", "xd", "ptdr", "syncs", "sync", "quoi", "voyons", "bien", "sur", "tkt", "t", "inquiete",
    };
    private const int MaxBackpedalTokens = 6;

    // Only with a « ? » in the message: « ça va, merci » is an answer, not a question. And each
    // phrase must close the message or be followed by one of _askingFollowers (IsClosingAsk):
    // « ça va être long ? » and « comment tu vas faire ? » are about something else.
    private static readonly string[] _howAreYouPhrases =
    {
        "ca va", "sa va", "cava", "sava", "comment tu vas", "comment vas tu", "tu vas bien", "tu vas comment",
        "ca roule", "ca gaze", "ca gaz", "ca dit quoi", "bien ou bien", "bien ou quoi",
        "la forme", "en forme", "la peche", "tu tiens le coup", "bien dormi", "comment tu te sens",
        "tu te sens bien", "ca se passe bien", "comment ca se passe",
        "ca baigne", "ca boume", "tu vas mieux", "tu te sens mieux",
        "comment tu te portes", "tu te portes bien", "comment va", "comment allez vous", "vous allez bien",
        "ta journee", "passe une bonne journee", "how are you", "how r u", "hru", "how you doing",
        "ca va ou quoi", "bien ou quoi ou bien",
        "sa roule", "ca farte", "tu va bien", "tout va bien", "tout roule", "tu te sens comment", "tu tiens le choc", "passe une bonne nuit", "ta journee s est bien passee",
        "ta nuit s est bien passee", "ca se passe la vie", "cmt va", "cmt vas tu", "cmt tu vas",
    };
    // « comment tu vas » needs no « ? », however « comment » is typed.
    private static readonly HashSet<string> _howOpeners = new() { "comment", "cmt", "coment", "koman" };

    // « bien merci et toi ? », « nickel et toi », « bof et toi ? »: how they are, then hers asked. Nothing but
    // these before the « et toi »: « j'ai pris le rouge et toi ? » asks something else.
    private static readonly HashSet<string> _fineWords = new()
    {
        "bien", "merci", "nickel", "super", "oui", "ouais", "bof", "ca", "sa", "va", "vais", "je", "moi", "tranquille", "tranquillou", "pas", "mal", "au",
        "top", "parfait", "impec", "roule", "tout", "tres", "trop", "la", "forme", "bah", "ben", "comme", "un", "moyen", "crevee", "creve", "fatigue",
        "fatiguee", "salut", "coucou", "hello", "slt", "cv",
    };
    private const int MaxFineAndYouTokens = 7;
    private static bool IsFineAndYou(List<string> t) =>
        t.Count is > 2 and <= MaxFineAndYouTokens && EndsWith(t, "et toi") && t.Take(t.Count - 2).All(_fineWords.Contains);

    // What may follow such a phrase when it asks after her: nothing, a « ? » (IsClosingAsk), or
    // one of these. No « ce » and no « pour »: « ça va ce soir ? » and « ça va pour demain ? » ask
    // whether a plan works, not how she is.
    private static readonly HashSet<string> _askingFollowers = new()
    {
        "toi", "bien", "et", "ou", "sinon", "vous", "mieux", "aujourd", "ma", "syncs", "sync", "aussi", "la",
        "depuis", "toujours", "comment", "hein",
    };

    // Words that ask after her only opening a short question (MaxHowAreYouOpenerTokens): « tranquille ? »,
    // « bien et toi ? ». Further in, « on fait une partie tranquille ? » is about the game.
    private static readonly HashSet<string> _howAreYouOpeners = new() { "cv", "tranquille", "tranquillou", "tranquilou", "bien", "forme" };
    private const int MaxHowAreYouOpenerTokens = 3;

    private static readonly string[] _whoAreYouPhrases =
    {
        "qui est ton maitre", "c est qui ton maitre", "rappelle moi ton nom", "tu me rappelles ton nom",
        "t es qui", "tu es qui", "tes qui", "t es ki", "tes ki", "qui es tu", "qui est tu", "c est qui toi",
        "t es quoi", "tu es quoi", "c est quoi toi", "tu sers a quoi", "a quoi tu sers",
        "comment tu t appelles", "tu t appelles comment", "c est quoi ton nom", "ton nom c est quoi",
        "presente toi", "presentez vous", "tu peux te presenter",
        "qui t a cree", "qui t a creee", "qui t a code", "qui t a codee", "qui t a fait", "qui t a faite",
        "qui t a programme", "qui t a programmee",
        "qui est ton createur", "c est qui ton createur", "qui est ton pere", "c est qui ton pere",
        "qui est ton papa", "c est qui ton papa", "t es quoi comme bot", "t es quel genre de bot", "tu es quel genre de bot",
        "who are you", "what are you",
        "ton createur c est qui", "ton pere c est qui", "ton papa c est qui", "c est qui ta mere", "c est qui ta maman",
        "qui est ta mere", "qui est ta maman", "pourquoi tu t appelles", "ton nom veut dire", "ton nom ca veut dire",
        "ton nom signifie",
        "c est quoi ton role", "ton role c est quoi", "c est quoi ton but", "ton but c est quoi", "t as ete creee par qui", "tu as ete creee par qui",
        "t as ete codee par qui", "tu as ete codee par qui", "qui t a fabrique", "qui t a fabriquee", "qui t a developpe", "qui t a developpee",
        "qui t a invente", "qui t a inventee", "tu fais quoi comme bot",
    };

    private static readonly string[] _whatAreYouDoingPhrases =
    {
        "tu fais quoi", "tu fais koi", "tu fe quoi", "tu fai quoi", "tu fais koa", "tu fais quoa", "tfq", "tfk",
        "tu fais quoi de beau", "tu fous quoi", "tu glandes quoi", "tu bosses sur quoi",
        "qu est ce que tu fais", "qu est ce que tu fous", "qu est ce que tu fabriques", "que fais tu", "tu fabriques quoi",
        "quoi de neuf", "koi de neuf", "quoi de 9", "quoi de beau", "quoi de bon", "quoi de nouveau",
        "tu deviens quoi", "qu est ce que tu deviens", "t es occupee", "tu es occupee", "t es ou", "tu es ou",
        // « où es-tu ? »: where she is, like « t'es où ». « ou es tu » can't be the « or » of a choice.
        "ou es tu", "ou est tu", "ou tu es", "ou t es",
        "tu t ennuies", "tu t occupes comment", "what are you doing", "wyd", "whatcha doing",
        "kestufe", "kestu fais", "kestufais", "keske tu fais", "keske tu fai", "kesk tu fais", "kestufou", "tu fesais quoi",
        "tu faisais quoi", "t etais ou", "tu etais ou", "ou t etais", "ou tu etais", "t etais passee ou",
        "t as fait quoi aujourd", "tu as fait quoi aujourd", "t as fait quoi de beau", "tu as fait quoi de beau",
        "what s up", "whats up", "wassup",
    };

    private static readonly string[] _goodnightPhrases =
    {
        "bonne nuit", "bonne nuit a tous", "bne nuit", "bn nuit", "bonnuit", "bonne nuitee", "nuit nuit",
        "good night", "goodnight", "gn", "nighty night", "sleep well", "dors bien",
        "beaux reves", "fais de beaux reves", "doux reves", "douce nuit",
    };

    // Going to sleep, said rather than wished: only closing the message or a sentence, or before
    // one of _sleepFollowers (IsClosingAsk). « je vais dormir, à demain » goes to bed; « je vais
    // dormir chez Luca demain » and « je m'endors devant le film » don't.
    private static readonly string[] _sleepPhrases =
    {
        "je vais dormir", "jvais dormir", "je go dormir", "vais dormir", "go dormir",
        "je vais me coucher", "jvais me coucher", "je me couche", "vais me coucher", "je file me coucher",
        "je vais au lit", "je file au lit", "je go au lit", "je vais au pieu", "je vais pioncer", "je vais me pieuter",
        "je vais roupiller", "je m endors", "je tombe de sommeil",
        "dodo", "au dodo", "go dodo", "je vais faire dodo", "je vais dodo", "jvais dodo",
        "je pars dormir", "jpars dormir", "je pars me coucher", "je file dormir", "jvais au lit", "j vais au lit",
        "j vais dormir", "au lit", "dodo pour moi", "au lit pour moi",
        "jvais pioncer", "j vais pioncer", "je vais aller dormir", "jvais aller dormir", "je vais pas tarder a dormir",
        "je vais pas tarder a aller dormir", "je dois dormir", "je dois aller dormir", "je dois aller me coucher", "faut que je dorme",
        "faut que j aille dormir", "faut que j aille me coucher", "temps d aller dormir", "je suis au lit",
    };
    private static readonly HashSet<string> _sleepFollowers = new()
    {
        "bonne", "bn", "gn", "maintenant", "la", "aussi", "moi", "bye", "ciao", "tchao", "salut", "bisous", "les",
        "allez", "bon", "perso", "direct", "enfin", "hein", "syncs", "sync",
    };

    private static readonly string[] _goodbyePhrases =
    {
        "a demain", "a plus tard", "a tout a l heure", "a tout de suite", "a tantot", "a bientot",
        "a la prochaine", "a la revoyure", "a ce soir", "a lundi", "a mardi", "a mercredi", "a jeudi",
        "a vendredi", "a samedi", "a dimanche",
        "au revoir", "bye", "byebye", "ciao", "tchao", "adieu", "see you", "see ya", "cya",
        "bonne soiree", "bonne journee", "bonne fin de journee", "bonne aprem", "bonne apres midi",
        "bon weekend", "bon week end", "bonne semaine", "bonne continuation", "a la semaine prochaine",
        "a2m1", "a2main", "a plouche",
        "tchuss", "tchus", "tschuss", "adios", "sayonara", "hasta la vista", "take care", "prends soin de toi",
        "je file", "je me casse", "je me tire", "je me barre", "je me sauve", "je decolle", "je m en vais", "je vous laisse",
        "je dois y aller", "faut que j y aille", "je vais y aller", "je vais y go", "je deco", "je me deco",
        "je dois y go", "il faut que j y aille", "je dois te laisser", "je dois vous laisser",
        "bonne fin de soiree", "a la semaine pro", "a un de ces quatre", "a un de ces 4",
    };

    // « dors bien » wishes it; « tu dors bien la nuit ? » asks about it.
    private static readonly HashSet<string> _notGoodnightAfter = new() { "tu", "t" };

    // Goodbyes that count only closing the message: « bon, j'y vais » leaves, « j'y vais aussi
    // samedi » is coming along; « allez salut » leaves, while « salut » alone is a hello.
    private static readonly string[] _closingGoodbyePhrases =
    {
        "j y vais", "je go", "je bouge", "allez salut", "bon salut", "allez ciao", "allez bye",
        "je te laisse", "jte laisse", "je vais te laisser", "je vais vous laisser",
        // Closing only: « il faut que je parte à 22h » plans, it doesn't leave.
        "je dois partir", "je dois filer", "faut que je parte", "faut que je file", "il faut que je parte",
    };

    // « à plus » and « à toute » are matched apart (IsShortFarewell): « y en a plus », « il a
    // toute la nuit » contain them too. They count opening or closing the message, never after one
    // of these words. « a+ » is read as « à plus » before tokenizing (_aPlus).
    private static readonly HashSet<string> _shortFarewells = new() { "plus", "toute", "tte" };
    private static readonly HashSet<string> _notFarewellBefore = new() { "y", "en", "il", "elle", "on", "n", "ya", "qui" };

    // Indecision, her pet peeve: a short reply that is only a « peut-être » (MaxMaybeTokens).
    private static readonly string[] _maybePhrases =
    {
        "peut etre", "ptet", "ptetre", "pt etre", "peutetre", "on verra", "on va voir", "a voir", "faut voir", "je verrai",
        "pourquoi pas", "ca depend", "jsp", "je sais pas", "je ne sais pas", "j sais pas", "jsais pas", "aucune idee",
        "je sais pas trop", "je sais plus", "bof je sais pas", "mouais peut etre", "j en sais rien", "jen sais rien",
        "chais pas", "chai pas", "chaipas", "chepa", "chais po", "qui sait", "on sait jamais", "si ca se trouve",
        "pas sur", "pas sure", "j hesite", "50 50", "idk", "dunno", "maybe", "perhaps",
        "bonne question", "va savoir", "allez savoir", "j en sais trop rien", "ca se discute", "laisse moi reflechir", "j y reflechis",
        "je vais y reflechir",
    };

    // The same, but a negator before them reverses them: « pas possible », « c'est pas probable ».
    // The phrases above take none — « non, je sais pas » is still undecided.
    private static readonly string[] _maybeNegatablePhrases =
    {
        "possible", "probablement", "probable", "eventuellement", "ca se peut",
    };
    private const int MaxMaybeTokens = 5;

    // Whether she is a bot, an AI, a person: asked or stated, anywhere in the message.
    private static readonly string[] _areYouABotPhrases =
    {
        "t es un bot", "tu es un bot", "t es une bot", "t es qu un bot", "t es juste un bot", "c est qu un bot",
        "t es un robot", "tu es un robot", "t es une ia", "tu es une ia", "t es une intelligence artificielle",
        "t es chatgpt", "c est chatgpt", "t es humaine", "tu es humaine", "t es un humain", "t es une humaine",
        "t es une vraie personne", "tu es une vraie personne", "t es reelle", "tu es reelle", "t es vivante",
        "tu es vivante", "t es consciente", "tu es consciente", "tu ressens", "tu as des sentiments",
        "t as des sentiments", "tu as des emotions", "t as des emotions", "tu penses vraiment",
        "y a quelqu un derriere", "c est rodhengard qui", "c est papa qui", "c est un humain qui",
        "es tu un bot", "es tu une ia", "es tu humaine", "es tu reelle", "t es une machine", "tu es une machine",
        "t es un programme", "tu es un programme", "t es un ai", "t es une ai", "t es un llm", "t es chat gpt",
        "t utilises chatgpt", "tu utilises chatgpt", "t utilises chat gpt", "tu utilises chat gpt", "t es basee sur chatgpt",
        "c est chat gpt", "t es gpt", "t es claude", "t es reel", "t es vraie", "tu existes vraiment",
        "t existes vraiment", "tu as une ame", "t as une ame", "tu as un coeur", "t as un coeur",
        "c est qui qui ecrit", "c est toi qui ecris", "qui ecrit derriere", "qui tape derriere",
        "are you a bot", "are you human", "are you real", "r u a bot", "you re a bot", "ur a bot",
        // Told she's only a machine: « t'es programmée pour ça », « sans nous t'existerais pas ».
        "tu es programme", "t es programme", "tu es programmee", "t es programmee", "t existerais pas",
        "tu existerais pas", "sans nous t existes pas", "sans nous tu existes pas", "t es qu une machine",
        "t es juste une machine", "t es qu un robot", "t es qu un programme", "t es qu un script", "t es qu un tas",
        "es tu un robot", "es tu un vrai bot", "t es une intelligence artificielle", "tu es une intelligence artificielle", "tu peux ressentir", "tu fais des reves", "t es vraiment une ia", "t es vraiment un bot", "t es vraiment un robot", "t es un vrai bot",
        "t es une vraie ia", "t es un chatbot", "tu es un chatbot", "t es pilotee par", "tu es pilotee par", "t es pas humaine", "tu es pas humaine",
        "t es pas humain", "t es pas une vraie personne", "t as une conscience", "tu as une conscience",
        "espece de machine", "espece de robot", "espece de bot", "espece de tas",
    };

    // Agreeing with her. The phrases count in a reply of MaxDisagreementTokens at most (« j'ai bien vu
    // le film hier avec mon frère et ma sœur » agrees with nobody), the single words only as (nearly)
    // the whole reply, and « c'est vrai » and « vrai » not as a question (« c'est vrai ? » is « really? »).
    private static readonly string[] _youAreRightPhrases =
    {
        "100 d accord",
        "t as raison", "tu as raison", "ta raison", "tas raison", "t a raison", "t as pas tort", "tu as pas tort",
        "t avais raison", "vous avez raison", "elle a raison", "syncs a raison",
        "trop raison", "grave raison", "tellement raison", "totalement raison", "completement raison",
        "entierement raison", "parfaitement raison", "bien raison",
        "pas faux", "c est pas faux", "bien vu", "trop vrai", "tellement vrai", "si vrai", "bien vrai", "so true",
        "je suis d accord", "d accord avec toi", "entierement d accord", "on est d accord", "tout a fait",
        "je valide", "je confirme", "je plussoie", "tu marques un point", "pas mieux", "j avoue", "javoue",
        "you re right", "youre right", "ur right", "fair enough", "true story",
    };
    private static readonly HashSet<string> _youAreRightWords = new()
    {
        "exact", "exactement", "exacto", "carrement", "grave", "vrai", "true", "facts", "absolument", "clairement",
        "evidemment", "effectivement", "parfaitement", "totalement", "precisement", "bingo", "indeed", "veridique",
        "plussoie",
    };
    private const int MaxAgreementTokens = 3;
    private static readonly string[] _cestVrai = { "c est vrai", "c est clair", "en effet" };

    // Disagreeing, in words that hold an agreement: read first, and « d'accord avec toi », « tout à fait »
    // and the rest then agree with nothing.
    private static readonly string[] _disagreePhrases =
    {
        "pas d accord", "pas trop d accord", "pas du tout d accord", "pas vraiment d accord", "pas tout a fait", "pas tellement d accord",
        "pas entierement d accord", "plus d accord", "pas raison", "pas trop raison", "pas toujours raison",
    };

    // Disagreeing with her. The phrases count in a reply of MaxDisagreementTokens at most; the single
    // words only as (nearly) the whole reply — « c'est un faux compte » is not a contradiction — and
    // never after a negator (« pas faux » is agreement, caught above anyway).
    private static readonly string[] _youAreWrongPhrases =
    {
        "t as tort", "tu as tort", "tu te trompes", "tu t es trompee", "tu t trompes", "c est faux",
        "n importe quoi", "tu dis n importe quoi", "tu racontes n importe quoi",
        "mais non", "pas d accord", "je suis pas d accord", "c est pas vrai", "pas vrai",
        "rien a voir", "t es a cote de la plaque", "t es a l ouest",
        "t as faux", "tu as faux", "t es dans le faux", "tu es dans le faux", "archi faux", "completement faux",
        "totalement faux", "tu delires", "tu delire", "tu dis des betises", "tu dis des conneries",
        "tu racontes des betises", "tu racontes des conneries", "n imp", "c est pas ca",
        "jamais de la vie", "que nenni", "dans tes reves",
        "tu te plantes", "tu t es plantee", "tu t es trompe", "you re wrong", "youre wrong",
        "t as rien compris", "tu as rien compris", "t as tout faux", "tu as tout faux", "t es a cote",
        "tu es a cote", "t es completement a cote", "t as dit de la merde", "tu dis de la merde",
        "tu racontes de la merde",
        "ca veut rien dire", "sa veut rien dire", "ca a aucun sens", "ca n a aucun sens", "c est a dire rien", "cest a dire rien",
        "argument non valide", "argument non valable", "argument invalide", "argument refuse", "argument rejete",
        "argument irrecevable", "objection rejetee",
        "tu te goures", "tu te gourres", "tu te trompe", "absolument faux", "nimporte quoi", "tu dis que des conneries", "tu dis que des betises",
        "tu dis que de la merde", "tu comprends rien", "tu comprends jamais rien", "tu captes rien", "tu piges rien",
    };
    // « merci mais non merci » declines.
    private static readonly HashSet<string> _notWrongBefore = new() { "merci" };

    // Answering her back: not what she said, but who she is to say it. Both in a short reply, like the
    // agreements; the room says these to each other too, so a follow-up never reads them (RoomIntents).
    private const int MaxRetortTokens = 10;
    private static readonly string[] _youDontKnowMePhrases =
    {
        "c est mal me connaitre", "cest mal me connaitre", "c mal me connaitre", "tu me connais pas", "tu ne me connais pas",
        "t me connais pas", "tu me connais mal", "tu connais rien de moi", "tu sais rien de moi",
        "tu sais pas qui je suis",
    };
    private static readonly string[] _backAtYouPhrases =
    {
        "dit celle qui", "dit la bot", "dit le bot", "dixit la bot", "dixit celle qui",
        "je te retourne le compliment", "je te retourne la politesse", "je te le retourne", "retour a l envoyeur",
        "je te renvoie le compliment", "je te renvoie la politesse", "je te le renvoie",
        "c est celui qui dit qui est", "celui qui dit qui est", "je peux en dire autant", "je pourrais en dire autant",
        "dit celle qui", "dixit celle qui", "dit la bot qui", "dit le bot qui", "c est l hopital qui se fout de la charite",
        "l hopital qui se fout de la charite", "l hopital qui se moque de la charite", "venant de toi",
        "ca vient de toi ca", "c est toi qui dis ca", "regarde toi dans un miroir", "regarde toi dans une glace",
    };
    // Closing a sentence only: « toi-même », but not « fais-le toi-même demain ». « toi aussi » only with a
    // word that makes it a riposte (« oh toi aussi visiblement »): alone it answers « bonne nuit ».
    private static readonly string[] _backAtYouClosing =
    {
        "toi meme", "pareil pour toi", "ca vaut pour toi", "parle pour toi", "regarde toi", "toi aussi visiblement",
        "toi aussi apparemment", "toi aussi clairement", "toi aussi on dirait",
    };
    private static readonly HashSet<string> _backAtYouFollowers = new() { "syncs", "sync", "hein", "aussi" };

    // « c'est quoi ton problème », with or without a « ? ». Closing only: « t'as un problème de ping ? »,
    // « c'est quoi ton problème avec ce boss ? » are something else. Said to the room too (RoomIntents).
    private static readonly string[] _whatsYourProblemPhrases =
    {
        "c est quoi ton probleme", "cest quoi ton probleme", "c quoi ton probleme", "quel est ton probleme",
        "c est quoi ton souci", "c est quoi ton soucis", "c est quoi ton probleme avec moi", "t as un probleme avec moi",
        "tu as un probleme avec moi", "t as un probleme", "tu as un probleme", "t as un souci", "t as un soucis",
    };
    private static readonly HashSet<string> _whatsYourProblemFollowers = new()
    {
        "syncs", "sync", "hein", "encore", "la", "exactement", "au", "juste", "franchement", "aujourd",
    };
    // Cheated by her: « quelle arnaque », « c'est truqué », « tu triches », « remboursez ». Her games, her
    // shop, her draws: she defends the house. In a short message (« y a une arnaque sur Steam, regardez »
    // warns the room), and not negated (« c'est pas une arnaque »). No plural « arnaques » (« attention aux
    // arnaques » warns), no bare « rembourse » (« je te rembourse demain » pays back), no bare « pipé » (a
    // pipe), and « du vol » only as « c'est du vol » with no flight after it (_theftPhrases).
    private static readonly string[] _scamPhrases =
    {
        "arnaque", "arnaquee", "arnaquer", "arnaqueuse", "arnaqueur", "escroquerie", "escroquee", "escroc",
        "c est truque", "c est truquee", "c etait truque", "truque", "truquee", "rigged", "scam", "scammed",
        "c est pipe", "est pipe", "sont pipes", "tricheuse",
        "tu m as vole", "tu m as volee", "voleuse", "remboursez", "remboursez moi", "rembourse moi",
        "je veux etre rembourse", "je veux etre remboursee", "je veux un remboursement",
        "rends moi mes cailloux", "rends moi mon argent", "rends l argent", "rends mes cailloux", "rendez l argent",
        "je veux mes cailloux",
    };
    // Cheating said outright; after « que » it is teasing (« avoue que t'as triché » is Disbelief).
    private static readonly string[] _cheatPhrases = { "tu triches", "t as triche", "tu as triche" };
    private static readonly HashSet<string> _notCheatAfter = new() { "que", "qu" };
    private static readonly string[] _theftPhrases = { "c est du vol", "c etait du vol", "c est du vol pur" };
    // « c'est du vol plané », « … en planeur », « … de nuit »: flying.
    private static readonly HashSet<string> _notTheftAfter = new() { "plane", "libre", "en", "de", "d", "a", "au", "dans", "pour" };
    private const int MaxScamTokens = 8;

    private static readonly string[] _youAreWrongWords = { "faux", "fake", "nope", "nimp", "wrong", "erreur", "objection", "irrecevable" };
    private const int MaxDisagreementTokens = 8;

    // Adverbs that negate whatever verb they follow: « pas du tout » contradicts her as (nearly) the
    // whole reply, but « je m'ennuie pas du tout » is about being bored.
    private static readonly string[] _youAreWrongShortPhrases =
    {
        "pas du tout", "absolument pas", "pas vraiment", "certainement pas", "surement pas",
        "carrement pas", "evidemment pas", "clairement pas", "totalement pas",
    };
    private const int MaxShortDisagreementTokens = 4;

    // A Request: asking her to do something (« tu peux… », « organise… »). Markers anywhere, or an
    // imperative opening the message; then a topic word says which command does it.
    private static readonly string[] _requestMarkers =
    {
        "tu peux", "peux tu", "tu pourrais", "pourrais tu", "tu veux bien", "tu voudrais", "est ce que tu peux",
        "tu sais faire", "stp", "svp", "s il te plait", "s il te plais", "s il vous plait", "n oublie pas de me",
        // These carry their own « pas », which would otherwise cancel the marker: « tu veux pas
        // lancer un sondage ? » asks for one.
        "tu veux pas", "tu pourrais pas", "tu voudrais pas",
        "j aimerais que tu", "je voudrais que tu", "je veux que tu", "faudrait que tu", "ca te dirait de",
    };
    // A marker right after one of these is a condition or a statement, not a request: « quand tu
    // peux », « si tu peux », « dès que tu peux », « je sais que tu peux ». « est-ce que tu peux » is
    // its own marker, so it still counts.
    private static readonly HashSet<string> _notRequestAfter = new() { "quand", "si", "que", "qu", "comme" };

    private static readonly HashSet<string> _requestImperatives = new()
    {
        "organise", "organiser", "lance", "lancer", "relance", "fais", "fait", "cree", "creer", "prepare", "programme",
        "planifie", "rappelle", "mute", "ban", "kick", "vire", "tire", "montre", "aide",
        "ouvre", "ajoute", "mets", "trouve", "choisis", "genere", "envoie", "donne", "annule", "decale", "reporte",
        "modifie", "previens", "melange", "prevois", "separe", "repartis", "repartit", "divise",
    };
    // Openers of two words: « réveille-toi » is said to her, « rappel moi », « met moi » are how the verb is typed, « rappel : session à
    // 21h » announces.
    private static readonly string[] _requestImperativePhrases = { "reveille moi", "reveille nous", "rappel moi", "met moi", "met un", "met nous" };
    // The imperatives that set something up: with a day or a time and no topic word, a session
    // (« lance un valo samedi »). Not « fais », « mets », « donne »: « fais gaffe demain » plans nothing.
    private static readonly HashSet<string> _sessionVerbs = new()
    {
        "organise", "organiser", "lance", "lancer", "relance", "relancer", "cree", "creer", "prepare", "preparer",
        "programme", "programmer", "planifie", "planifier", "prevois",
    };

    // A proposal said to her, which with a day or a time is a session (« on se fait un valo samedi
    // 21h ? »). Asking what is planned (« on fait une session samedi ? ») is NextSession, read first.
    private static readonly string[] _sessionProposals =
    {
        "on se fait", "on fait", "on se refait", "on refait", "on organise", "on lance", "on se lance",
        "et si on faisait", "et si on se faisait", "et si on organisait", "ca te dit", "ca vous dit", "ca vous dirait",
    };

    private static readonly (RequestTopic Topic, string[] Words)[] _requestTopics =
    {
        // Tonight before Session: « organise une partie ce soir » is /tonight's job.
        (RequestTopic.Tonight, new[] { "ce soir", "tonight" }),
        (RequestTopic.Moderation, new[] { "mute", "ban", "bannir", "bannis", "kick", "expulse", "expulser", "vire", "virer",
            "timeout", "warn", "punis", "punir", "exclus", "exclure" }),
        (RequestTopic.Poll, new[] { "sondage", "sondages", "vote", "voter", "votes", "poll", "strawpoll" }),
        (RequestTopic.Reminder, new[] { "rappel", "rappels", "rappelle", "rappelles", "rappeler", "remind", "remindme",
            "previens", "prevenir", "reveiller", "reveille moi", "reveille nous", "fais moi penser", "fait moi penser" }),
        (RequestTopic.Teams, new[] { "equipe", "equipes", "team", "teams", "groupes" }),
        (RequestTopic.Giveaway, new[] { "giveaway", "giveaways", "tirage", "concours", "loterie", "tombola" }),
        (RequestTopic.Quiz, new[] { "quiz", "interro", "questionnaire", "trivia", "culture generale", "culture g" }),
        (RequestTopic.Session, new[] { "session", "sessions", "soiree", "partie", "game", "event", "evenement", "planning",
            "seance", "raid", "lan", "rdv", "rendez vous" }),
    };

    private static HashSet<string> SquashAll(params string[] cues) => cues.Select(Squash).ToHashSet();
}
