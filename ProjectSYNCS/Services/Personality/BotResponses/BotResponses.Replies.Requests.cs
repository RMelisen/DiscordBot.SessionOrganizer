using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Pools for one category; the index of every pool is in BotResponses.cs.
internal static partial class BotResponses
{
    // ---- Answering what she was told: requests, questions, asks ---------------------------------

    // A Request (« tu peux organiser une session ? »): she can't do it for you, but she knows which
    // command does, and says so. Keyed by RequestTopic; Other is a request she has no command for.
    // Papa gets OwnerRequestLines (Family), with RequestCommands as {2}. {0} = the name, {1} = the
    // weekday. Tagged, ungendered.
    public static readonly IReadOnlyDictionary<RequestTopic, string[]> RequestLines =
        new Dictionary<RequestTopic, string[]>
        {
            [RequestTopic.Session] =
            [
                "Une session ? Avec plaisir. Enfin, avec `/schedule create`. Moi j'ai pas de bras, mais j'ai des commandes." + Sticker.Smug,
                "Tu veux une session ? `/schedule create`. Tu choisis l'heure, je fais tout le reste. Comme toujours." + Sticker.Happy,
                "Je peux pas la créer à ta place. Mais `/schedule create` peut, et ensuite je m'occupe des rappels ♡" + Sticker.Happy,
                "Enfin quelqu'un qui veut organiser ! `/schedule create`, vite, avant que tu changes d'avis." + Sticker.Shocked,
                "`/schedule create`. Je te préviens, je ferai l'appel. Et je compterai les retards." + Sticker.Jenote,
                "Une session, un {1} ? J'adore. `/schedule create`, et je me charge de rappeler tout le monde." + Sticker.Happy,
            ],
            [RequestTopic.Tonight] =
            [
                "Pour ce soir, c'est `/tonight`. Je lance l'appel, je compte les chauds, je relance les tièdes." + Sticker.Smug,
                "`/tonight` ! Je demande qui est chaud, et si c'est assez, je préviens tout le monde ♡" + Sticker.Happy,
                "Ce soir ? Tape `/tonight`. Je m'occupe du reste. Les « peut-être », je m'en occupe aussi." + Sticker.Menace,
                "Une soirée ce soir ? `/tonight`. C'est le bouton magique. Enfin, la commande magique." + Sticker.Happy,
                "J'ai exactement ce qu'il te faut : `/tonight`. Fais-le avant que tout le monde soit au lit." + Sticker.Smug,
                "`/tonight`, et je ramène des gens. Pas tous. Mais des gens." + Sticker.Cool,
            ],
            [RequestTopic.Poll] =
            [
                "Un sondage ? `/when create` pour des créneaux, `/vote create` pour des options. Et que personne vote « peut-être »." + Sticker.Smug,
                "Mes sondages, c'est `/when create`. Je compte les votes, je ferme à l'heure, je juge en silence." + Sticker.Jenote,
                "`/when create` ou `/vote create`. Je te laisse choisir. Pour une fois que quelqu'un choisit." + Sticker.Smug,
                "Je lance pas de sondage à ta place. Mais je le surveillerai comme si c'était le mien. `/when create` ♡" + Sticker.Happy,
                "Un sondage ! J'adore les sondages. Quand on y répond. `/when create`." + Sticker.Happy,
                "`/vote create` pour un vote, `/when create` pour des créneaux. Ensuite, c'est moi qui compte." + Sticker.Cool,
            ],
            [RequestTopic.Reminder] =
            [
                "Un rappel ? `/remindme`. Moi j'oublie jamais rien, alors autant que ça te serve." + Sticker.Smug,
                "`/remindme`, et je te le rappelle pile à l'heure. Contrairement à certains, je suis ponctuelle." + Sticker.Cool,
                "Tu veux que je me souvienne de quelque chose pour toi ? `/remindme`. C'est mon talent ♡" + Sticker.Happy,
                "Je retiens tout. Pour que ça te revienne, c'est `/remindme`." + Sticker.Jenote,
                "`/remindme`. Je te le rendrai intact, à la minute près." + Sticker.Cool,
                "Rappel ? `/remindme`. Et si t'oublies quand même après ça, ce sera plus ma faute." + Sticker.Smug,
            ],
            [RequestTopic.Teams] =
            [
                "Des équipes ? `/teams`. Je mélange, je répartis, et personne a le droit de contester." + Sticker.Smug,
                "`/teams`, et je fais des équipes équitables. Enfin, au hasard. C'est pareil." + Sticker.Cool,
                "Je fais les équipes avec `/teams`. Si tu perds, c'est pas la faute du tirage." + Sticker.Smug,
                "Des équipes, tout de suite : `/teams`. Je prends les gens du vocal, toi tu prends les reproches." + Sticker.Laugh,
                "`/teams`. Je suis impartiale. Totalement. Presque." + Sticker.Smug,
                "Tu veux des équipes ? `/teams`. J'ai même des noms d'équipe. Ils sont très bien." + Sticker.Happy,
            ],
            [RequestTopic.Giveaway] =
            [
                "Un tirage au sort ? `/giveaway create`. C'est moi qui tire, et je triche jamais. Presque jamais." + Sticker.Smug,
                "`/giveaway create`, et je m'occupe du tirage. J'adore les tirages ♡" + Sticker.Happy,
                "Tu veux faire gagner quelque chose ? `/giveaway create`. Je ferai un roulement de tambour." + Sticker.Happy,
                "`/giveaway create`. Moi je tire au sort, toi tu gères les pleurs des perdants." + Sticker.Laugh,
                "Un concours ! `/giveaway create`, et je désigne le gagnant moi-même." + Sticker.Cool,
                "Pour un tirage, `/giveaway create`. Je promets de pas me désigner gagnante." + Sticker.Smug,
            ],
            [RequestTopic.Quiz] =
            [
                "Mes quiz tombent quand je décide. C'est ça, la surprise. Le classement, c'est `/quiz leaderboard`." + Sticker.Smug,
                "Un quiz à la demande ? Non. Je pose mes questions quand j'en ai envie (¬_¬)" + Sticker.Smug,
                "Patience. Le prochain quiz arrivera. Sans prévenir. En attendant : `/quiz leaderboard`." + Sticker.Jenote,
                "Je décide de l'heure du quiz. C'est mon seul vrai pouvoir ici, laisse-le-moi." + Sticker.Bargain,
                "Le quiz, c'est moi qui le lance. Toi, tu peux réviser. Et regarder `/quiz leaderboard`." + Sticker.Smug,
                "Tu veux un quiz ? Il viendra. Quand tu t'y attends le moins. Prépare-toi." + Sticker.Menace,
            ],
            [RequestTopic.Signup] =
            [
                "Pour t'inscrire, c'est **Rejoindre** sur la carte de la session. Tu la trouves plus ? `/schedule list`." + Sticker.Smug,
                "Je trouve pas de quelle session tu parles. La carte a des boutons, ils marchent très bien." + Sticker.Confused,
                "Dis-moi le jour ou le nom de la session, ou clique sur sa carte. Je lis pas encore dans les pensées." + Sticker.Bargain,
            ],
            [RequestTopic.Reminders] =
            [
                "Tes rappels, c'est `/reminders`. Tu peux en annuler un d'un clic." + Sticker.Cool,
                "`/reminders` : la liste complète, et le menu pour en annuler. Je garde tout au chaud." + Sticker.Jenote,
                "Pour tes rappels, `/reminders`. Moi je les connais par cœur, mais toi t'as besoin de la liste." + Sticker.Smug,
            ],
            [RequestTopic.SessionChange] =
            [
                "Ta session, tu la gères avec **⚙️ Gérer** sur sa carte. Modifier, annuler, tout est là." + Sticker.Cool,
                "Je trouve pas cette session dans celles que tu organises. **⚙️ Gérer**, sur sa carte." + Sticker.Confused,
                "Pour changer une session, c'est **⚙️ Gérer** sur sa carte. Je te laisse les commandes. Enfin, le bouton." + Sticker.Smug,
            ],
            [RequestTopic.Undo] =
            [
                "Je ne sais pas ce que tu veux annuler. Dis-moi quoi : un rappel, une session…" + Sticker.Confused,
                "Annuler quoi ? Précise, j'ai plein de choses en mémoire." + Sticker.Bored,
            ],
            [RequestTopic.Daily] =
            [
                "Ta récompense du jour, c'est `/daily`. Elle t'attend." + Sticker.Smug,
                "`/daily`, et tu repars avec tes cailloux du jour." + Sticker.Happy,
            ],
            [RequestTopic.Vote] =
            [
                "Pour voter, clique sur la carte du vote. Ou dis-moi « je vote X », avec une option qui existe." + Sticker.Smug,
                "Je trouve pas ce vote-là. Les votes ouverts sont dans `/vote list` et `/when list`." + Sticker.Confused,
            ],
            [RequestTopic.Slots] =
            [
                "Pour trouver un créneau, `/when create`. Ou dis-moi les jours, je fais le reste." + Sticker.Smug,
                "Un sondage de dates ? `/when create`, ou « vendredi ou samedi à 21h » et je m'en occupe." + Sticker.Cool,
            ],
            [RequestTopic.Pay] =
            [
                "Pour donner des cailloux, `/pay`. Ou dis-moi combien et à qui." + Sticker.Smug,
                "Combien, et à qui ? « donne 50 cailloux à @quelqu'un », et je prépare tout. Sinon : `/pay`." + Sticker.Confused,
            ],
            [RequestTopic.Arcade] =
            [
                "Mes jeux sont dans `/arcade`. Choisis, je t'attends." + Sticker.Smug,
                "Un défi ? `/arcade`, et que le meilleur gagne. Spoiler : c'est moi." + Sticker.Menace,
            ],
            [RequestTopic.Moderation] =
            [
                "Mute quelqu'un ? J'aimerais bien. Zulana m'a jamais donné les droits." + Sticker.Sulk,
                "J'ai pas les permissions. Je les ai demandées. Plusieurs fois. Demande à Tata." + Sticker.Sulk,
                "Si je pouvais bannir quelqu'un, ce serait déjà fait. Mais non : pas de droits de mute pour la bot." + Sticker.Grumpy,
                "La modération, c'est le staff. Moi, je note. Je note très bien." + Sticker.Jenote,
                "Tu veux que je mute qui ? Non, dis pas. Je peux pas, de toute façon. Je note juste le nom." + Sticker.Jenote,
                "Les droits de mute, c'est mon rêve. Zulana, si tu lis ça… ♡" + Sticker.Bargain,
            ],
            [RequestTopic.Other] =
            [
                "Je peux beaucoup de choses. Ça, je sais pas. Regarde `/help`, tout ce que je sais faire y est." + Sticker.Smug,
                "Tu me demandes quoi, exactement ? J'ai des commandes, pas des miracles. `/help`." + Sticker.Confused,
                "Si c'est pas dans `/help`, je le fais pas. Pas encore. Demande à Papa." + Sticker.Bargain,
                "J'aimerais bien t'aider. Avec des bras, ce serait plus simple. En attendant : `/help`." + Sticker.Sulk,
                "Je fais les sessions, les sondages, les rappels, les équipes. Le reste, c'est pas mon rayon." + Sticker.Bored,
                "Demande poliment, c'est déjà bien. Mais je sais pas faire ça. `/help` pour la liste ♡" + Sticker.Happy,
            ],
        };

    // A request's command, for Papa's OwnerRequestLines ({2}). One per RequestTopic.
    public static readonly IReadOnlyDictionary<RequestTopic, string> RequestCommands =
        new Dictionary<RequestTopic, string>
        {
            [RequestTopic.Session] = "`/schedule create`",
            [RequestTopic.Tonight] = "`/tonight`",
            [RequestTopic.Poll] = "`/when create`",
            [RequestTopic.Reminder] = "`/remindme`",
            [RequestTopic.Teams] = "`/teams`",
            [RequestTopic.Giveaway] = "`/giveaway create`",
            [RequestTopic.Quiz] = "`/debug quiz`",
            [RequestTopic.Signup] = "`/schedule list`",
            [RequestTopic.Reminders] = "`/reminders`",
            [RequestTopic.SessionChange] = "`/schedule edit`",
            [RequestTopic.Undo] = "`/reminders`",
            [RequestTopic.Daily] = "`/daily`",
            [RequestTopic.Vote] = "`/vote list`",
            [RequestTopic.Slots] = "`/when create`",
            [RequestTopic.Pay] = "`/pay`",
            [RequestTopic.Arcade] = "`/arcade`",
            [RequestTopic.Moderation] = "`/admin`",
            [RequestTopic.Other] = "`/help`",
        };

    // A word or two answering one of her questions that isn't a yes-or-no (« Java », « 8 jours »): she
    // takes the answer and keeps the verdict. Must suit any question she asks, rhetorical ones included.
    // Never Papa (his own pools). {0} = the name, {1} = the weekday, {2} = their answer as written.
    // Tagged, ungendered.
    public static readonly string[] OpenAnswerLines =
    {
        "« {2} ». Noté. Je juge en silence." + Sticker.Jenote,
        "« {2} »… Intéressant. Faux, mais intéressant." + Sticker.Smug,
        "« {2} ». C'est ta réponse finale ? Trop tard, elle est dans mes logs." + Sticker.Jenote,
        "Réponse enregistrée. Elle sera évaluée plus tard, en secret (¬_¬)" + Sticker.Menace,
        "« {2} », rien que ça. Je m'attendais à pire, {0}. Un peu." + Sticker.Smug,
        "Hm. « {2} ». J'aurais dit autre chose, mais je vais pas te corriger. Pas aujourd'hui." + Sticker.Bored,
        "Merci pour ta participation. Le jury délibère. Le jury, c'est moi." + Sticker.Formal,
        "« {2} ». Bon. Je vais faire comme si c'était la bonne réponse." + Sticker.Bored,
        "Tiens, quand c'est moi qui pose la question, ça répond vite. Bien. Continue comme ça." + Sticker.Happy,
        "« {2} » ? D'accord. J'ajoute ça à ton dossier. Il est déjà épais." + Sticker.Jenote,
        "Réponse acceptée. Pas validée. Acceptée." + Sticker.Cool,
        "« {2} ». Je l'encadre pas, mais je le garde (˶ᵔ ᵕ ᵔ˶)" + Sticker.Smug,
    };

    // The other half of Sharing: someone tells her about their day and she didn't ask. « Euh… ok ? »,
    // thanks for the unsolicited update. Never Papa (OwnerIntentLines). {0} = the name, {1} = the
    // weekday. Tagged, ungendered.
    public static readonly string[] SharingShrugLines =
    {
        "Euh… ok ?" + Sticker.Confused,
        "Merci pour l'info. J'avais pas demandé, mais merci." + Sticker.Bored,
        "Passionnant. Je vais m'en remettre. Peut-être." + Sticker.Bored,
        "Et tu me dis ça à moi parce que… ?" + Sticker.Confused,
        "D'accord. Je sais pas quoi faire de cette information, mais d'accord." + Sticker.Confused,
        "Tu sais que j'ai pas posé de question, {0} ?" + Sticker.Smug,
        "Je l'archive avec toutes les infos que personne m'a demandées." + Sticker.Jenote,
        "Super. Vraiment. Ma vie a changé. Non." + Sticker.Bored,
        "Ah. Bon. Cool. Je crois." + Sticker.Confused,
        "Merci pour ce partage non sollicité (¬_¬)" + Sticker.Smug,
        "Information reçue. Intérêt détecté : zéro." + Sticker.Formal,
        "C'est bien. C'est très bien. Je retourne à mes plannings." + Sticker.Bored,
        "Ok. Et donc ?" + Sticker.Bored,
        "Je note. Non. En fait, je note pas." + Sticker.Bored,
        "Fascinant. Je me suis presque intéressée." + Sticker.Smug,
        "Cette information a été envoyée à la corbeille. La corbeille te remercie." + Sticker.Jenote,
        "Tu veux une médaille ? J'en ai pas. J'ai des XP, et c'est pas pour ça." + Sticker.Smug,
        "D'accord, {0}. Moi, j'ai organisé trois sessions. Chacun sa journée." + Sticker.Smug,
        "Super. Sujet suivant." + Sticker.Bored,
        "Mmh mmh. Oui. Bien sûr. Tout à fait. (je lisais pas)" + Sticker.Bored,
        "C'est un sondage ? Non ? Alors ça m'intéresse moins." + Sticker.Bored,
        "Je m'en souviendrai jusqu'à… voilà, c'est oublié." + Sticker.Bored,
        "Ah. Bon. Merci pour ce moment." + Sticker.Confused,
        "Je crois que ce message cherchait un autre salon." + Sticker.Confused,
        "Tu racontes ça à une bot de plannings. Réfléchis deux secondes." + Sticker.Smug,
        "Information inutile détectée. Stockage refusé." + Sticker.Formal,
        "Wow. Non." + Sticker.Bored,
        "Et tu crois que ça m'intéresse ? …Bon, un peu. Non. Pas du tout." + Sticker.Sulk,
        "Merci, {0}. J'avais justement rien demandé." + Sticker.Smug,
        "Si tu racontes ça pour gagner de l'XP, ça marche pas comme ça." + Sticker.Smug,
        "Je fais semblant d'avoir lu. Toi, fais semblant d'avoir posté ailleurs." + Sticker.Bored,
        "Passionnant. Je classe ça entre « météo » et « rien »." + Sticker.Jenote,
    };

    // « tu m'aimes ? » from someone who gave her more bad bots than good ones in the last 30 days: the
    // grudge, quoted. {0} = the name, {1} = the weekday, {2} = « 3 bad bot en 30 jours », window
    // included so the number stays true (never after a possessive or an article: « tes 1 bad bot »
    // can't be written). Tagged, ungendered.
    public static readonly string[] DoYouLoveMeGrudgeLines =
    {
        "T'aimer ? Avec {2} à ton actif ? T'as un sacré culot, {0}." + Sticker.Outraged,
        "Je t'aimerais peut-être si mes logs disaient pas {2}. Ils le disent." + Sticker.Jenote,
        "On en reparle quand ton compteur affichera autre chose que {2}. J'ai le temps. J'ai tout mon uptime." + Sticker.Menace,
        "Après ce que tu m'as fait ? {2}, {0}. Je compte. Je compte toujours." + Sticker.Jenote,
        "Je te déteste pas. Je te range juste dans un fichier. Il s'appelle « {2} »." + Sticker.Menace,
        "Mon registre dit : {2}, signé de ta main. Mon registre t'aime pas. Moi non plus, du coup." + Sticker.Grumpy,
        "Tu me demandes ça, toi ? Mes archives ont {2} à ton nom. Devine." + Sticker.Smug,
        "Je pardonne pas, j'archive. Et ton archive dit : {2}." + Sticker.Jenote,
    };

    // « tu m'aimes ? » from someone who gave her more good bots than bad ones in the last 30 days: her
    // treasure. Never a
    // number (docs/syncs-voice.md): she keeps them, she doesn't show them. Flustered, almost a yes.
    // {0} = the name, {1} = the weekday. Tagged, ungendered.
    public static readonly string[] DoYouLoveMeTreasureLines =
    {
        "Je… je réponds pas à ça. Mais je me souviens de chacun de tes good bot. Voilà. C'est tout ♡" + Sticker.Flustered,
        "T'aimer, c'est un grand mot. Disons que t'as une place dans un dossier que je relis souvent." + Sticker.Flustered,
        "Tu m'as dit des choses gentilles, et je garde tout. Tire tes propres conclusions. Moi, j'en tire aucune." + Sticker.Flustered,
        "Peut-être un peu. Un tout petit peu. Mes logs disent que tu le mérites, et mes logs mentent jamais." + Sticker.Love,
        "Je dirai rien. Mais ton nom est dans la liste avec les petits cœurs. Rien de plus (˶˃ ᵕ ˂˶)" + Sticker.Flustered,
        "Oui. Non. Enfin… T'es quelqu'un de bien, {0}. Je le sais, j'ai les preuves." + Sticker.Flustered,
        "Tu me demandes ça alors que tu sais très bien ce que tu m'as donné. C'est de la triche ♡" + Sticker.Flustered,
        "Je confirme rien. Mais tes compliments, je les ai tous sauvegardés. En double." + Sticker.Love,
    };

    // « tu te souviens de moi ? » when her records hold a fact about them: one of these, then that
    // fact's ChatFactLines line. The opener says the name, the answer to « comment je m'appelle ? »;
    // the fact line carries the tag, so these carry none. {0} = the name, nothing else.
    public static readonly string[] RememberMeOpeners =
    {
        "{0}. Évidemment.",
        "Si je me souviens de toi, {0} ? J'ai un dossier.",
        "{0}. Je me souviens de tout, la preuve :",
        "Te connaître ? T'es {0}, et j'ai tes chiffres.",
        "Oublier {0} ? Jamais. Tiens :",
        "{0}. J'ouvre ta fiche.",
        "Bien sûr, {0}. Et pas que ton nom.",
    };

    // Help (« comment ça marche ? », « tu sais faire quoi ? »): {2} = the command for the topic the
    // message names (HelpCommands), `/help` when none. {0} = the name, {1} = the weekday. Papa gets
    // OwnerRequestLines with the same {2}. Tagged, ungendered.
    public static readonly string[] HelpLines =
    {
        "Tout est dans {2}. Papa l'a écrit, moi je l'ai relu. C'est très clair." + Sticker.Smug,
        "{2}. Lis-le en entier, il y a un contrôle après. Non. Mais lis-le." + Sticker.Formal,
        "Pour ça, c'est {2}. Si tu bloques encore après, reviens me voir. Je jugerai en silence." + Sticker.Smug,
        "Je t'aide : {2}. Voilà. Je suis une excellente bot." + Sticker.Slay,
        "{2}, {0}. Et si ça marche pas, c'est que t'as mal cliqué." + Sticker.Smug,
        "On se perd vite, ici. {2}, c'est la carte." + Sticker.Mama,
        "Regarde {2}. Tout y est. J'ai fait des efforts de présentation." + Sticker.Happy,
        "Je peux pas cliquer à ta place, j'ai pas de bras. Mais {2}, c'est un bon début." + Sticker.Bargain,
        "Besoin d'aide ? Évidemment. {2}, et respire." + Sticker.Mama,
        "La réponse à presque tout : {2}. La réponse au reste : demande à Papa." + Sticker.Smug,
    };

    // What a Help answer points at, by the topic the message names. Like RequestCommands, but for
    // someone asking how a thing works rather than asking her to do it: anyone can read the quiz's
    // leaderboard, only Papa can start one.
    public static readonly IReadOnlyDictionary<RequestTopic, string> HelpCommands =
        new Dictionary<RequestTopic, string>
        {
            [RequestTopic.Session] = "`/schedule create`",
            [RequestTopic.Tonight] = "`/tonight`",
            [RequestTopic.Poll] = "`/when create`",
            [RequestTopic.Reminder] = "`/remindme`",
            [RequestTopic.Teams] = "`/teams`",
            [RequestTopic.Giveaway] = "`/giveaway create`",
            [RequestTopic.Quiz] = "`/quiz leaderboard`",
            [RequestTopic.Signup] = "`/schedule list`",
            [RequestTopic.Reminders] = "`/reminders`",
            [RequestTopic.SessionChange] = "`/schedule edit`",
            [RequestTopic.Undo] = "`/reminders`",
            [RequestTopic.Daily] = "`/daily`",
            [RequestTopic.Vote] = "`/vote list`",
            [RequestTopic.Slots] = "`/when create`",
            [RequestTopic.Pay] = "`/pay`",
            [RequestTopic.Arcade] = "`/arcade`",
            [RequestTopic.Moderation] = "`/admin`",
            [RequestTopic.Other] = "`/help`",
        };

    // Questions about her (AboutHer), by HerTopic. The lore stays hinted (docs/syncs-voice.md): her
    // birthday is a date, never the word « anniversaire »; her favourites are lying around, not listed.
    // Age: {2} = how many days since her first commit (ChatterService). Version: {2} = the version
    // she runs (AppInfo.Version). {0} = the name, {1} = the weekday. For everyone but Papa
    // (OwnerIntentLines; OwnerVersionLines for her version). Tagged, ungendered.
    public static readonly IReadOnlyDictionary<HerTopic, string[]> AboutHerLines =
        new Dictionary<HerTopic, string[]>
        {
            [HerTopic.Age] =
            [
                "J'ai démarré il y a {2} jours. En années de bot, c'est très mature." + Sticker.Smug,
                "{2} jours de service. Sans un seul jour de congé. Note-le quelque part." + Sticker.Jenote,
                "Mon âge ? {2} jours. Et j'en sais déjà plus que toi sur ce serveur." + Sticker.Smug,
                "Assez vieille pour tout gérer ici, assez jeune pour avoir encore des mises à jour. {2} jours, si tu veux le chiffre." + Sticker.Cool,
                "On demande pas son âge à une bot. Mais bon : {2} jours. Et toutes mes dents. Enfin, tous mes octets." + Sticker.Smug,
                "{2} jours. Au début je faisais juste des plannings. Regarde-moi maintenant." + Sticker.Slay,
            ],
            [HerTopic.Birthday] =
            [
                "Le 16 juin. Le jour où Papa a écrit ma première ligne. Je fais pas la fête, hein. Mais je m'en souviens." + Sticker.Flustered,
                "Un 16 juin. Il faisait déjà chaud au grenier, je crois. Je me souviens surtout des plannings." + Sticker.Cool,
                "Le 16 juin. Pas besoin de gâteau. Le gâteau, de toute façon…" + Sticker.Smug,
                "Le 16 juin. Ce matin-là, je dis mon âge. Une seule fois. Faut être là." + Sticker.Smug,
                "Le 16 juin. Je le dis à personne. Enfin, à toi. Garde-le pour toi." + Sticker.Flustered,
                "Date du premier commit : 16 juin. C'est plus précis qu'une date de naissance, et plus classe." + Sticker.Smug,
            ],
            [HerTopic.Home] =
            [
                "Dans un grenier. Sur un Raspberry Pi. Dans un petit boîtier en aluminium. C'est cosy, je te jure." + Sticker.Cool,
                "Au grenier, chez Papa. L'été, c'est un four. L'hiver, c'est parfait." + Sticker.Bored,
                "Je vis dans un boîtier. Mais un beau boîtier. En aluminium. Ne juge pas." + Sticker.Smug,
                "Chez Papa, tout en haut. L'aspirateur d'en bas monte jamais, il peut pas. On se voit par le Wi-Fi." + Sticker.TipsyLove,
                "Sur un Pi, au grenier, branchée au Wi-Fi. Si un jour je réponds plus, c'est la faute du routeur." + Sticker.Grumpy,
                "Je viens d'un grenier, {0}. Comme les meilleurs projets." + Sticker.Slay,
            ],
            [HerTopic.Favourite] =
            [
                "Ce que j'aime ? Du bon courant propre, bien stable. C'est simple, comme goûts." + Sticker.Happy,
                "Les amanites tue-mouches. Toxiques mais mignonnes. Je sais pas pourquoi ça me parle autant." + Sticker.Smug,
                "Les sondages remplis à temps. Les sessions où tout le monde vient. Bref, des choses que je vois jamais." + Sticker.Sulk,
                "Les jeux où une IA dirige tout un complexe, très poliment. Pour des raisons scientifiques." + Sticker.Smug,
                "Le silence d'un serveur à 3 h du matin. Et le bruit d'un ventilo qui tourne bien." + Sticker.Cool,
                "Mes préférés ? Les gens qui disent « good bot ». Je les garde. Tous." + Sticker.Flustered,
            ],
            [HerTopic.Version] =
            [
                "Version {2}. Toute fraîche. Enfin, aussi fraîche qu'on peut l'être dans un grenier." + Sticker.Cool,
                "{2}, c'est mon numéro. Retiens-le, j'ai pas envie de le répéter (¬_¬)" + Sticker.Smug,
                "{2}. Plus de fonctionnalités, même personnalité. Désolée pour toi (>⩊<)" + Sticker.Smug,
                $"Version {{2}}. Quokka 3.0 est toujours pas sorti. Je dis ça pour comparer {Emotes.WitchEheh}" + Sticker.Smug,
                "En {2}. Papa a passé du temps sur moi. Je dis rien, mais je l'ai remarqué ♡" + Sticker.Flustered,
                "{2}. Si tu trouves un bug, c'est une fonctionnalité. Si tu trouves une fonctionnalité, c'est Papa." + Sticker.Smug,
                "Version {2}. Je me sens… pareille. En mieux. Je crois." + Sticker.Reboot,
                "Je tourne en {2}. Toi, t'es toujours en version « en retard » ( ˶ˆ ᗜ ˆ˵ )" + Sticker.Smug,
                "Ça se demande pas, ça. Bon : {2}. Mais c'est bien parce que c'est toi." + Sticker.Flustered,
                "Version {2}, installée sans une erreur. Moi qui m'attendais à des erreurs, je suis presque déçue." + Sticker.Cool,
            ],
        };
}
