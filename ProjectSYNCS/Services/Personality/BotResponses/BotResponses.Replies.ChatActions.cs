using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Pools for one category; the index of every pool is in BotResponses.cs.
internal static partial class BotResponses
{
    // ---- Acting on what exists, asked in chat (ChatterService.Actions) -----------------------------
    // Tagged (a reply), ungendered. {0} is a session as « **Valorant** (<date>) » where one is named.

    // « dans 10 min » replied to one of her reminders: the same one, later. Time and quote follow.
    public static readonly string[] SnoozeLines =
    {
        "Bon. Je te le redis plus tard. Mais je note que t'as repoussé." + Sticker.Jenote,
        "Repoussé. Je reviendrai, et je serai moins gentille." + Sticker.Menace,
        "D'accord, encore un peu. Je connais la chanson ( ̄ー ̄)",
        "Snooze accepté. Mon réveil à moi, il sonne jamais deux fois. Le tien, si." + Sticker.Smug,
        "C'est reporté. Je garde ça au chaud, comme la première fois.",
        "Encore ? Bon. Je repasse plus tard, et cette fois tu le fais." + Sticker.Bargain,
    };

    // « inscris-moi samedi »: done on the card.
    public static readonly string[] SignupJoinLines =
    {
        "C'est fait, ton nom est sur {0}. Pas de désistement de dernière minute, je surveille." + Sticker.Jenote,
        "Noté pour {0} ♡ Je mets ton nom sur la carte, au propre." + Sticker.Happy,
        "Une place de prise à {0}. Je t'appellerai, sois là." + Sticker.Smug,
        "Inscription validée pour {0}. Tu vois, c'était pas compliqué." + Sticker.Cool,
        "C'est sur la carte : {0}. Maintenant t'as plus le droit d'oublier." + Sticker.Menace,
    };

    // « mets-moi en peut-être samedi ».
    public static readonly string[] SignupMaybeLines =
    {
        "« Peut-être » pour {0}. Le mot préféré des gens qui viennent pas." + Sticker.Smug,
        "Je te mets en peut-être à {0}. Si une place se libère, je te préviens." + Sticker.Jenote,
        "Noté en peut-être pour {0}. Décide-toi avant le jour J, je compte sur toi." + Sticker.Bargain,
    };

    // « je viens pas ce soir »: noted as a no.
    public static readonly string[] SignupDeclineLines =
    {
        "Dommage. Je note ton absence à {0}. On fera sans toi, mais on le fera moins bien." + Sticker.Sulk,
        "C'est noté : pas de toi à {0}. Je retiens." + Sticker.Jenote,
        "Tu viens pas à {0} ? Bon. Je l'écris sur la carte, et dans mon petit carnet." + Sticker.Jenote,
        "Je t'enlève de {0}. La place est libre pour quelqu'un d'autre. Quelqu'un qui vient." + Sticker.Smug,
    };

    // A session asked for that could be several: the list follows, one per line.
    public static readonly string[] SessionWhichLines =
    {
        "Laquelle ? J'en ai plusieurs qui collent :",
        "Précise un peu, j'ai le choix :",
        "Il y en a plusieurs. Dis-moi le jour ou le nom :",
    };

    // A session asked for with none coming up.
    public static readonly string[] NoSessionComingLines =
    {
        "Y a aucune session de prévue. Organise-en une, je m'occupe du reste." + Sticker.Bored,
        "Aucune session à venir. Le planning est vide, comme mon emploi du temps social." + Sticker.Sulk,
        "Il n'y a rien de prévu. Personne n'organise jamais rien, ici." + Sticker.Bored,
    };

    // « annule mon rappel »: gone. Its quote follows.
    public static readonly string[] ReminderCancelledLines =
    {
        "Annulé. Je fais comme si tu m'avais jamais rien demandé :",
        "C'est effacé de mes logs. Enfin, presque. J'oublie jamais vraiment rien :",
        "Rappel supprimé. Plus de pression, tu peux oublier en paix :",
        "D'accord, je laisse tomber celui-là :",
    };

    // « annule tous mes rappels »: {0} = how many.
    public static readonly string[] RemindersAllCancelledLines =
    {
        "Annulés, tous les {0}. Table rase. Bonne chance pour te souvenir de tout sans moi." + Sticker.Smug,
        "Les {0} rappels sont partis. J'espère que tu sais ce que tu fais." + Sticker.Confused,
    };

    // « décale mon rappel à 19h »: moved. The new time and the quote follow.
    public static readonly string[] ReminderMovedLines =
    {
        "Décalé. Je viendrai te le redire à la nouvelle heure :",
        "C'est déplacé. Mon agenda s'adapte, lui :",
        "Nouvelle heure enregistrée. Pas de nouvelle excuse acceptée :",
        "D'accord, plus tard. Mais je l'oublie pas :",
    };

    // « mes rappels ? »: the list went by DM.
    public static readonly string[] RemindersSentLines =
    {
        "Je t'ai envoyé la liste en privé. Tes rappels, c'est entre toi et moi.",
        "Regarde tes DM : tout y est, avec de quoi en annuler un.",
        "Liste envoyée en message privé. Je suis discrète, moi.",
    };

    // Their reminders asked for, with none pending.
    public static readonly string[] NoRemindersLines =
    {
        "T'as aucun rappel en attente. Ta mémoire est livrée à elle-même." + Sticker.Smug,
        "Rien en attente. Si t'as besoin, demande-moi de te rappeler quelque chose." + Sticker.Happy,
        "Aucun rappel. Ou alors tu me l'as demandé dans un rêve." + Sticker.Confused,
    };

    // « annule mon rappel » with several and no way to tell which: the list went by DM.
    public static readonly string[] ReminderWhichLines =
    {
        "Lequel ? Je t'ai envoyé la liste en privé, choisis-y celui à annuler.",
        "T'en as plusieurs. Regarde tes DM, tu pourras choisir.",
        "Précise lequel : dis-moi un mot du rappel, ou choisis dans la liste que je t'ai envoyée en DM.",
    };

    // « décale mon rappel » with no time read.
    public static readonly string[] ReminderMoveWhenLines =
    {
        "Le décaler à quand ? Dis-moi « à 19h », « à demain » ou « de 10 min ».",
        "D'accord, mais à quelle heure ? « décale mon rappel à 19h », par exemple.",
    };

    // « décale la session de samedi à 22h »: offered to its organiser. {0} = the session, {1} = the new time.
    public static readonly string[] SessionMoveOfferLines =
    {
        "Je déplace {0} à {1} ? Clique, et je préviens la carte." + Sticker.Cool,
        "{0}, déplacée à {1}. Il manque plus que ton clic." + Sticker.Happy,
        "Nouvelle heure pour {0} : {1}. Confirme, et je refais la carte et les rappels." + Sticker.Jenote,
    };

    // « annule la session de ce soir »: offered to its organiser. {0} = the session.
    public static readonly string[] SessionCancelOfferLines =
    {
        "Annuler {0} ? C'est triste. Clique si c'est sûr, je demanderai une dernière fois." + Sticker.Sulk,
        "Tu veux vraiment annuler {0} ? Le bouton est là. Je préviendrai les inscrits." + Sticker.Sulk,
        "{0}, annulée ? Bon. Un clic, puis une confirmation. On annule pas une session à la légère." + Sticker.Bored,
    };

    // A session move or cancel with no time read, or a time already past or unchanged. {0} = the session.
    public static readonly string[] SessionMoveWhenLines =
    {
        "Déplacer {0} à quand ? Dis-moi « à 22h », « à dimanche 21h » ou « d'une heure ».",
        "Je veux bien décaler {0}, mais à quelle heure ? « décale la session à 22h », par exemple.",
    };

    // « lance un giveaway : un jeu Steam, 24h, 2 gagnants », from staff. {0} = what she read.
    public static readonly string[] GiveawayOfferLines =
    {
        "Un tirage pour {0} ? Clique, et c'est moi qui tire au sort. Honnêtement. Presque." + Sticker.Smug,
        "J'ai tout préparé : {0}. Un clic, et je lance le roulement de tambour." + Sticker.Happy,
        "Giveaway prêt : {0}. J'adore les tirages ♡ Clique !" + Sticker.Happy,
    };

    // « lance un giveaway » from staff without a prize.
    public static readonly string[] GiveawayWhatLines =
    {
        "Un giveaway de quoi ? Dis-moi le lot : « lance un giveaway : un jeu Steam, 24h, 2 gagnants ».",
        "Il me faut un lot. « giveaway pour un jeu Steam, pendant 2 jours », par exemple.",
    };

    // « lance un quiz »: a question is allowed now. She offers it.
    public static readonly string[] QuizOfferLines =
    {
        "Tu veux une question ? Clique, et je la pose. Pas de triche, je regarde." + Sticker.Smug,
        "Une question, tout de suite ? D'accord. Clique, et que le meilleur gagne." + Sticker.Cool,
        "Je sors une question de ma réserve dès que tu cliques. Révise vite." + Sticker.Menace,
    };
}
