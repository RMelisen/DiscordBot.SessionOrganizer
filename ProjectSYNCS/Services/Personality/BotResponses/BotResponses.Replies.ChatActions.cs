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

    // ---- More asked in chat: undo, cailloux, polls, games (ChatterService.Undo, .Cailloux, .Polls, .Games)

    // « annule ça »: her last action taken back. What was undone follows on its own line.
    public static readonly string[] UndoneLines =
    {
        "C'est défait. Comme si de rien n'était. Sauf dans mes logs." + Sticker.Jenote,
        "Ctrl+Z appliqué. Je suis une bot très compréhensive (˶ᵔ ᵕ ᵔ˶)",
        "Retour en arrière. Je fais semblant de n'avoir rien vu." + Sticker.Smug,
        "Annulé. Tu changes d'avis plus vite que mon ventilo change de vitesse.",
        "D'accord, on oublie. Moi j'oublie jamais, mais on fait comme si." + Sticker.Bargain,
    };

    // « annule ça » with nothing of hers to take back (none in ten minutes, or under another message).
    public static readonly string[] NothingToUndoLines =
    {
        "Annuler quoi ? J'ai rien fait pour toi ces dix dernières minutes. Rien que je puisse défaire, en tout cas." + Sticker.Confused,
        "Je ne vois rien à défaire. Mes logs sont propres. Pour une fois." + Sticker.Bored,
        "Rien à annuler de mon côté. Si c'est un rappel ou une session, dis-moi lequel." + Sticker.Confused,
    };

    // « je vote pizza » with no vote open.
    public static readonly string[] NoOpenVoteLines =
    {
        "Il n'y a aucun vote en cours. Tu votes pour quoi, exactement ? Le vide ?" + Sticker.Smug,
        "Aucun vote ouvert. Lance-en un, je compterai les voix.",
        "Y a rien à voter en ce moment. Ton enthousiasme est noté quand même." + Sticker.Jenote,
    };

    // « je vote X » where X is no open vote's option. {0} = what they said, quoted.
    public static readonly string[] VoteNoMatchLines =
    {
        "Je trouve pas {0} dans les votes en cours. Vérifie l'orthographe, ou clique sur la carte.",
        "{0} ? C'est dans aucun vote ouvert. J'invente pas d'options, même quand j'en ai envie." + Sticker.Bargain,
        "Aucune option {0} dans les votes ouverts. Les choix sont sur les cartes." + Sticker.Confused,
    };

    // A vote that fits several open ones: the list follows, one per line.
    public static readonly string[] VoteWhichLines =
    {
        "Ça colle à plusieurs votes. Lequel ?",
        "Plusieurs votes ont cette option. Précise, ou réponds sous la bonne carte :",
    };

    // « retire mon vote » with no vote of theirs on an open poll.
    public static readonly string[] NoVoteToRemoveLines =
    {
        "Tu n'as voté nulle part. Retirer un vote qui n'existe pas, même moi je sais pas faire." + Sticker.Confused,
        "Aucun vote à ton nom dans les sondages ouverts. Rien à retirer." + Sticker.Bored,
    };

    // A vote taken back from chat. {0} = the option(s), {1} = the vote's title.
    public static readonly string[] UnvoteLines =
    {
        "Retiré : {0} sur {1}. Tu changes d'avis, je note." + Sticker.Jenote,
        "Ton vote pour {0} n'est plus sur {1}. La carte est à jour.",
        "{0} sur {1} ? Effacé. Personne n'en saura rien. Sauf mes logs (˶ᵔ ᵕ ᵔ˶)",
    };

    // « je vote pizza » when that's already their vote.
    public static readonly string[] VoteAlreadyLines =
    {
        "C'est déjà ton vote. Je compte pas deux fois, même pour toi." + Sticker.Smug,
        "Déjà noté. Voter deux fois, c'est de la triche, et je surveille." + Sticker.Jenote,
    };

    // A vote cast from chat. {0} = the option(s), {1} = the vote's title.
    public static readonly string[] VoteCastLines =
    {
        "Vote compté : {0} pour {1}. Je le dirai à personne. Sauf si on me demande." + Sticker.Smug,
        "C'est noté, {0} sur {1}. La carte est à jour.",
        "{0} pour {1}, enregistré. Démocratie : fonctionnelle (ᵕ • ᴗ •)",
        "Une voix de plus pour {0} dans {1}. J'ai tout mis sur la carte." + Sticker.Happy,
    };

    // « trouve un créneau… »: the /when she prepared, its slots follow one per line. {0} = its title.
    public static readonly string[] SlotsOfferLines =
    {
        "Sondage {0}, prêt à partir. Les créneaux :",
        "Voilà ce que je propose pour {0}. Un clic, et tout le monde vote :",
        "Un sondage {0}, version express. Moi au moins, j'organise :",
    };

    // « trouve un créneau » with no days she can use.
    public static readonly string[] SlotsWhenLines =
    {
        "Je veux bien chercher un créneau, mais dis-moi quand : « ce week-end », « vendredi ou samedi à 21h »…" + Sticker.Confused,
        "Quels jours ? Donne-moi au moins deux créneaux, ou une période, et je fais le sondage.",
    };

    // « donne 50 cailloux à @Luca », before the click. {0} = the amount, {1} = who (a pill),
    // {2} = the tax, {3} = the total.
    public static readonly string[] PayOfferLines =
    {
        "{0} pour {1} ? Avec la taxe ({2}), ça te coûte {3}. Tu confirmes ?" + Sticker.Jenote,
        "Tu donnes {0} à {1}. Taxe : {2}, total {3}. Clique, et c'est parti.",
        "Quelle générosité. {0} pour {1}, plus {2} de taxe : {3} en tout. La taxe, c'est pas moi qui l'ai inventée." + Sticker.Smug,
    };

    // A game against someone, before the click. {0} = « **Morpion** contre @Luca, 50 cailloux en jeu ».
    public static readonly string[] ChallengeOfferLines =
    {
        "{0}. Je prépare le plateau, t'as plus qu'à cliquer.",
        "Un défi : {0}. Je serai l'arbitre. Une arbitre impartiale. Presque." + Sticker.Smug,
        "{0} ? Ça me plaît. Clique, et je lance la partie." + Sticker.Happy,
    };

    // A game against her, before the click. {0} = « **Morpion** contre moi ».
    public static readonly string[] ChallengeHerOfferLines =
    {
        "{0} ? Tu oses. Clique, et on verra qui rigole (˶ᵔ ᵕ ᵔ˶)",
        "Tu me défies ? {0}. J'ai déjà calculé tous les coups. Enfin, presque tous." + Sticker.Menace,
        "{0}. J'accepte. J'accepte toujours. Et je gagne souvent." + Sticker.Smug,
    };

    // « lance un qui a dit ça », before the click.
    public static readonly string[] QuoteOfferLines =
    {
        "Un « Qui a dit ça ? » ? Je fouille les archives. Clique quand c'est bon." + Sticker.Jenote,
        "Je vais déterrer un vieux message. Quelqu'un va avoir honte (ᵕ • ᴗ •)",
        "Les archives du serveur, c'est ma spécialité. Un clic et je ressors un dossier." + Sticker.Smug,
    };

    // « qui est premier ? »: the top three follow. {0} = the name, {1} = the weekday, {2} = the
    // list (one per line), {3} = the period (« depuis toujours », « sur 7 jours »). Untagged: the
    // list ends the message.
    public static readonly string[] TopLines =
    {
        "Le podium, {3} :\n{2}",
        "Les trois premiers {3}. J'ai les chiffres, je les ai toujours :\n{2}",
        "Classement {3}, et je triche jamais :\n{2}",
    };

    // The same with nobody ranked. {0} = the name, {1} = the weekday.
    public static readonly string[] TopEmptyLines =
    {
        "Personne au classement pour l'instant. Un podium vide, c'est triste." + Sticker.Sulk,
        "Rien à classer sur cette période. Vous parlez jamais, ou quoi ?" + Sticker.Bored,
    };
}
