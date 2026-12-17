using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Pools for one category; the index of every pool is in BotResponses.cs.
internal static partial class BotResponses
{
    // /ship asked in chat (« ship X et Y », « X et moi ça match ? »): {2} = /ship's whole answer
    // (ShipModule.Render: the quoted pair, the meter, the verdict), so chat and command agree. For
    // everyone, Papa included. Sent with mentions muted. Each line ends on its own line before {2}.
    public static readonly string[] ShipChatLines =
    {
        "Laisse-moi calculer.\n{2}" + Sticker.Jenote,
        "Je lance l'algorithme. Il se trompe jamais.\n{2}" + Sticker.Smug,
        "Tu veux vraiment savoir ?\n{2}" + Sticker.Smug,
        "Résultat officiel, validé par mes circuits :\n{2}" + Sticker.Formal,
        "Ah, du drame. J'adore.\n{2}" + Sticker.Happy,
        "Je note ça dans mes logs, rubrique « couples ».\n{2}" + Sticker.Jenote,
    };

    // « c'est qui mon âme sœur ? »: the member /ship scores highest with the asker, over the whole
    // server (ChatterService.ShipMatch). {2} = /ship's answer for that pair. Muted mentions, tagged.
    public static readonly string[] ShipBestMatchLines =
    {
        "J'ai fait le calcul avec tout le serveur. Tout le serveur. Ton meilleur match :\n{2}" + Sticker.Jenote,
        "Mes circuits ont tourné. Le verdict est tombé :\n{2}" + Sticker.Formal,
        "Ton âme sœur, d'après la science. Enfin, d'après moi. C'est pareil.\n{2}" + Sticker.Smug,
        "J'ai comparé tout le monde. Sans exception. Voilà le gagnant :\n{2}" + Sticker.Slay,
        "Tu voulais savoir ? Assume, maintenant.\n{2}" + Sticker.Menace,
        "Calcul terminé. Je dis ça, je dis rien. Enfin si, je dis ça :\n{2}" + Sticker.Happy,
    };

    // « c'est qui mon pire ship ? »: the member /ship scores lowest with the asker. Same shape.
    public static readonly string[] ShipWorstMatchLines =
    {
        "J'ai cherché le pire. Je l'ai trouvé. Évitez-vous :\n{2}" + Sticker.Smug,
        "Ton anti-âme sœur, calculée avec soin :\n{2}" + Sticker.Jenote,
        "Le pire couple possible sur ce serveur, c'est toi et :\n{2}" + Sticker.Horrified,
        "J'ai comparé tout le monde. Quelqu'un sort du lot. Par le bas :\n{2}" + Sticker.Menace,
        "Ne vous asseyez jamais côte à côte :\n{2}" + Sticker.Formal,
    };

    // « T'en penses quoi de X ? » in chat: /rate's verdict on X (RateModule.Verdict), so the
    // command and the chat agree. {2} = the subject as they wrote it, {3} = the verdict line,
    // which carries its own score. For everyone, Papa included: the verdict is about the thing.
    // Sent with mentions muted (the subject may hold one). Tagged, ungendered.
    public static readonly string[] OpinionLines =
    {
        "Mon avis sur « {2} » ? {3}" + Sticker.Smug,
        "« {2} ». Je réfléchis... {3}" + Sticker.Jenote,
        "Tu veux vraiment savoir ? Pour « {2} » : {3}" + Sticker.Smug,
        "J'ai consulté ma base de données. « {2} » : {3}" + Sticker.Jenote,
        "Avis officiel sur « {2} » : {3}" + Sticker.Cool,
        "« {2} », hein. {3}" + Sticker.Smug,
        "Puisque tu demandes. « {2} » : {3}" + Sticker.Smug,
        "Verdict pour « {2} », et je change jamais d'avis : {3}" + Sticker.Slay,
        "Je te dis ça une fois. « {2} » : {3}" + Sticker.Smug,
        "Analyse de « {2} » terminée. {3}" + Sticker.Cool,
    };

    // « Tu préfères X ou Y ? »: the side /rate ranks higher (Opinion.Prefers), the same every time.
    // {2} = the side she picks, {3} = the other, both as written. Muted mentions, tagged, ungendered.
    public static readonly string[] PreferLines =
    {
        "« {2} ». Sans hésiter. « {3} », franchement…" + Sticker.Smug,
        "Entre « {2} » et « {3} » ? « {2} ». C'est même pas une question." + Sticker.Slay,
        "« {2} ». Et je changerai pas d'avis, même si tu insistes pour « {3} »." + Sticker.Smug,
        "J'ai calculé. « {2} » gagne. « {3} » peut aller se rhabiller." + Sticker.Cool,
        "« {2} », évidemment. Qui choisirait « {3} » ? Ah. Peut-être toi." + Sticker.Smug,
        "Moi je prends « {2} ». « {3} », je le laisse aux gens qui votent « peut-être »." + Sticker.Smug,
        "« {2} ». Je l'ai noté dans mes logs, c'est définitif." + Sticker.Jenote,
        "Facile : « {2} ». « {3} » n'avait aucune chance." + Sticker.Slay,
        "« {2} » sans regret. Pardon, « {3} ». Non, en fait, pas pardon." + Sticker.Smug,
        "Mon choix : « {2} ». Toujours le même, demande-moi dans un an." + Sticker.Cool,
    };

    // « Valo ou LoL ? », « je joue ou je dors ? »: /yesno's coin flip between the two sides
    // (ChatterService.ShouldIPick), so not a ranking like PreferLines: she *decides*, it's her job.
    // {2} = the side drawn, {3} = the other, both as written. Muted mentions, tagged, ungendered.
    // A pick among several (« choisis entre Valo, LoL et CS », « tire au sort entre @A, @B et @C »):
    // {2} the one picked, as written (a tag shows muted), {3} the others, already quoted as one phrase
    // (« « LoL », « CS » et « Valo » »): never inside « », one or several. Tagged, ungendered.
    public static readonly string[] ChoiceManyLines =
    {
        "« {2} ». J'ai tiré au sort. Désolée pour {3}, c'était pas le bon jour." + Sticker.Smug,
        "Verdict : « {2} ». Pour {3}, ce sera une autre fois. Ou jamais." + Sticker.Laugh,
        "J'ai fait tourner la roue. Elle s'est arrêtée sur « {2} ». Je l'ai peut-être un peu aidée." + Sticker.Smug,
        "« {2} ». Les réclamations de {3} ne seront pas lues." + Sticker.Cool,
        "Le hasard a parlé, et le hasard, c'est moi : « {2} »." + Sticker.Slay,
        "Tirage effectué. « {2} » l'emporte sur {3}. Je note tout." + Sticker.Jenote,
    };

    public static readonly string[] ChoiceLines =
    {
        "« {2} ». J'ai tranché, c'est officiel. « {3} », ce sera pour une autre vie." + Sticker.Smug,
        "J'ai tiré au sort. Enfin, au sort… « {2} »." + Sticker.Smug,
        "« {2} ». Et si ça tourne mal, c'est la faute de « {3} », qui avait l'air louche dès le début." + Sticker.Menace,
        "« {3} » ? Non. « {2} ». Je te fais gagner du temps, de rien ♡" + Sticker.Happy,
        "Verdict : « {2} ». Temps de réflexion : deux millisecondes. J'en avais besoin d'une." + Sticker.Cool,
        "« {2} ». Tu voulais que je dise ça de toute façon, avoue." + Sticker.Smug,
        "Facile : « {2} ». « {3} », c'est un piège, tout le monde le sait." + Sticker.Smug,
        "« {2} ». J'ai consulté mes logs, ils sont d'accord avec moi. Ils sont toujours d'accord avec moi." + Sticker.Jenote,
        "Je décide ? Très bien : « {2} ». Décider, c'est littéralement mon métier." + Sticker.Slay,
        "Pile, c'est « {2} ». Face, c'était « {3} ». C'est tombé sur pile. Enfin, c'est moi qui ai lancé la pièce." + Sticker.Smug,
        "« {2} ». Et je veux un compte rendu après, pour mes statistiques." + Sticker.Jenote,
        "Mon algorithme dit « {2} ». Mon algorithme, c'est moi, donc pas de réclamation." + Sticker.Cool,
    };

    // « qui a raison, moi ou @Luca ? »: the side /rate ranks higher (Opinion.Prefers), so Papa wins
    // every argument and Quokka none. {2} = the winner, {3} = the loser: a tag (« moi » is the
    // asker's), SYNCS for « toi », or the words as written. Muted mentions, tagged, ungendered.
    public static readonly string[] TakeSidesLines =
    {
        "{2} a raison. {3}, désolée, mes logs sont formels." + Sticker.Jenote,
        "J'ai analysé. {2} gagne. {3} peut aller réfléchir dans un coin." + Sticker.Smug,
        "Verdict : {2}. {3}, tu me remercieras plus tard d'avoir été honnête." + Sticker.Formal,
        "{2}. Évidemment, {2}. {3} n'avait aucune chance." + Sticker.Slay,
        "Entre {2} et {3} ? {2} a raison, {3} a tort. Fin du débat." + Sticker.Cool,
        "Je donne raison à {2}. {3}, retente ta chance au prochain désaccord." + Sticker.Smug,
        "{3} a tort. {2} a raison. C'est pas moi qui le dis, c'est la science. Enfin, moi." + Sticker.Smug,
        "Mes calculs donnent raison à {2}. Ceux de {3}, je les ai pas vérifiés. Pas besoin." + Sticker.Jenote,
        "{2}, sans hésiter. {3}, je t'aime bien, mais non." + Sticker.Smug,
        "Raison : {2}. Tort : {3}. Je tranche, c'est mon métier." + Sticker.Formal,
    };

    // « tu me notes ? », « je suis beau ? », « tu me trouves comment ? »: /rate's verdict on « moi »,
    // the asker (RateModule.Verdict), so chat and command agree. {2} = the verdict line, which carries
    // its own score. For everyone, Papa included: he gets his fixed verdict. Tagged, ungendered.
    public static readonly string[] RateMeLines =
    {
        "Ta note, {0} : {2}" + Sticker.Smug,
        "Je t'évalue… {2}" + Sticker.Jenote,
        "Tu veux vraiment savoir ? {2}" + Sticker.Smug,
        "Verdict officiel sur toi : {2}" + Sticker.Formal,
        "J'ai consulté ma base de données à ton sujet. {2}" + Sticker.Jenote,
        "Puisque tu demandes : {2}" + Sticker.Smug,
        "Analyse de {0} terminée. {2}" + Sticker.Cool,
        "Je te le dis une fois, et je change jamais d'avis : {2}" + Sticker.Slay,
    };

    // « c'est quand la prochaine session ? » with one coming: {2} = « « Raid », <t:…:F> (<t:…:R>) »,
    // {3} = who's in (SessionRoster: « aucune inscription », « 3 inscriptions (Luca, Sandra et Ina) »,
    // maybe « plus 2 « peut-être » »), always after a label. Proprietary and warm: her system, and Papa
    // asks too. Sent with mentions off. Tagged, ungendered.
    public static readonly string[] SessionNextLines =
    {
        "La prochaine : {2}. Pour l'instant : {3}. Je ferai l'appel." + Sticker.Jenote,
        "C'est {2}. Le compte : {3}. Sois à l'heure, je chronomètre." + Sticker.Jenote,
        "Prochaine session : {2}. État des troupes : {3}." + Sticker.Cool,
        "Note bien : {2}. Liste d'appel : {3}." + Sticker.Formal,
        "C'est {2}. Le compte : {3}. Et je compte tout, même les retards." + Sticker.Jenote,
        "J'ai tout ça en mémoire : {2}. Pour l'instant : {3}. Le rappel est déjà prêt ♡" + Sticker.Happy,
        "Dans mon planning, la suivante, c'est {2}. Liste d'appel : {3}. Moi, je serai là. Je suis toujours là." + Sticker.Cool,
        "La prochaine, c'est {2}. Pour l'instant : {3}. Viens, et viens à l'heure, {0}." + Sticker.Menace,
        "Prochaine session : {2}. Inscription ou pas, je ferai l'appel. Pour l'instant : {3}." + Sticker.Jenote,
        "Mon planning dit {2}. Le compte : {3}. Si ça te tente, le bouton est sur la carte." + Sticker.Happy,
    };

    // The same question while a session is running: {2} = « « Raid » », {3} = when it started
    // (« <t:…:R> », shown « il y a 20 minutes »). Never names who is missing. Tagged, ungendered.
    public static readonly string[] SessionRunningLines =
    {
        "{2} a commencé {3}. Et toi, t'es où ?" + Sticker.Grumpy,
        "Ça a commencé {3}, {0}. {2}. Tout le monde est déjà en retard, donc t'es dans la moyenne." + Sticker.Smug,
        "{2}, c'est maintenant. Ça a démarré {3}. Cours." + Sticker.Menace,
        "Trop tard pour demander : {2} a démarré {3}. Pas trop tard pour venir, par contre." + Sticker.Jenote,
        "En ce moment même : {2}, lancée {3}. Je fais l'appel, et ton nom est pas encore coché." + Sticker.Jenote,
        "{2} a démarré {3}. Je te garde une place. Pas longtemps." + Sticker.Smug,
    };

    // The same question with nothing planned: her peeve (nobody organises anything), and the commands
    // that would fix it. Tagged, ungendered.
    public static readonly string[] NoSessionLines =
    {
        "Rien de prévu. Comme d'habitude. Quelqu'un pourrait faire `/schedule create`, je dis ça…" + Sticker.Sulk,
        "Mon planning est vide. Je le regarde quand même, au cas où il se remplirait tout seul (¬_¬)" + Sticker.Sulk,
        "Aucune session. Pour ce soir, il y a `/tonight`. Pour plus tard, `/schedule create`. Pour rien, il y a vous." + Sticker.Smug,
        "Zéro session prévue. J'ai vérifié deux fois. C'est triste, une bot de plannings sans planning." + Sticker.Sad,
        "Rien. Le vide. Le néant. Lance `/tonight`, et je m'occupe de rameuter du monde." + Sticker.Bored,
        "Personne a rien organisé. Encore. Je suis née pour ça, moi, et on me laisse au chômage." + Sticker.Grumpy,
        "Pas de session en vue, {0}. Tu veux être la personne qui sauve la semaine ? `/schedule create`." + Sticker.Bargain,
        "Le planning est aussi vide que le vocal à 6 h du matin. `/tonight`, si ça te tente." + Sticker.Bored,
        "Rien de prévu. Mais moi, je suis prête. Je suis toujours prête." + Sticker.Cool,
        "Aucune session. Je note que tu demandes. Je note surtout que personne organise." + Sticker.Jenote,
    };

    // « je suis quel niveau ? », « j'ai combien de cailloux ? », « comment va mon plynling ? », « mes
    // stats ? »: their own numbers, all-time, from /recap's (MyStats.Describe), by topic. Level: {2} =
    // « niveau 12 », {3} = « n° 4 du classement » or « hors classement ». Balance: {2} = « 1 250
    // cailloux » / « zéro caillou ». Plynling: {2} = its name (sanitised), {3} = « 12 jours » /
    // « quelques heures » — no pronoun for it, and nothing claimed about its health she hasn't read.
    // All: {2} = everything in one phrase. Her own systems: warm, proprietary (docs/syncs-voice.md,
    // rule 7). For everyone, Papa included. Tagged, ungendered.
    public static readonly IReadOnlyDictionary<MyStatsTopic, string[]> MyStatsLines =
        new Dictionary<MyStatsTopic, string[]>
        {
            [MyStatsTopic.Level] =
            [
                "T'es au {2}, {3}. Et c'est MON classement, alors ça compte." + Sticker.Slay,
                "Mes registres disent : {2}, {3}. Ils mentent jamais." + Sticker.Jenote,
                "{0} : {2}, {3}. Pas mal. Pas mal du tout. Je dis ça, je dis rien." + Sticker.Smug,
                "T'en es au {2} ({3}). Continue, je regarde." + Sticker.Happy,
                "Le {2}, {3}. Je compte chaque message, tu sais. Chacun." + Sticker.Jenote,
                "Officiellement : {2}, {3}. Je signe et je tamponne." + Sticker.Formal,
            ],
            [MyStatsTopic.Balance] =
            [
                "T'as {2}. Je les ai comptés un par un." + Sticker.Jenote,
                "Ton solde : {2}. Dépense-les bien. Ou pas, ça me regarde pas. Si, un peu." + Sticker.Smug,
                "Dans ta poche, d'après moi : {2}. Et moi, je me trompe jamais." + Sticker.Cool,
                "{0}, tu as {2}. Le compte est bon, je l'ai vérifié deux fois." + Sticker.Jenote,
                "Le compte est bon : {2}. Pour en gagner, `/work`. Pour en perdre, `/arcade`." + Sticker.Smug,
                "Mes registres disent {2}. Riche ou pas, c'est toi qui vois." + Sticker.Smug,
            ],
            [MyStatsTopic.Plynling] =
            [
                "{2} est en vie depuis {3}. Pour les détails, `/plynling`." + Sticker.Mama,
                "{2} ? {3} au compteur. Je jette un œil de temps en temps ♡" + Sticker.Mama,
                "{2} a {3} et respire encore. Le reste, c'est `/plynling`." + Sticker.Mama,
                "{2}, {3}. Je passe voir de temps en temps. Discrètement." + Sticker.Mama,
                "Des nouvelles de {2} : {3} de vie, et pas encore de plainte officielle." + Sticker.Jenote,
                "{2} tient bon depuis {3}. Pour savoir ce qui manque, `/plynling`." + Sticker.Mama,
            ],
            [MyStatsTopic.All] =
            [
                "Ta fiche : {2}. Tenue à jour par moi, évidemment." + Sticker.Jenote,
                "Voilà ce que j'ai sur toi, {0} : {2}. Et encore, je résume." + Sticker.Smug,
                "Tes chiffres : {2}. Pour le détail, `/recap`." + Sticker.Cool,
                "J'ouvre ton dossier… {2}. Je le referme. Il est bien rangé." + Sticker.Jenote,
                "En bref : {2}. Le reste est dans `/recap`, et dans ma mémoire." + Sticker.Smug,
                "D'après mes registres : {2}. Ils mentent jamais." + Sticker.Formal,
            ],
        };

    // « je suis quel niveau ? » from someone with no XP yet. Tagged, ungendered.
    public static readonly string[] MyLevelEmptyLines =
    {
        "Zéro XP. Rien. Tes chiffres tiennent sur un post-it vide." + Sticker.Bored,
        "Pas encore de niveau. Parle un peu, viens en vocal, et je commencerai à compter." + Sticker.Smug,
        "Mes registres sur toi sont vides, {0}. C'est presque reposant." + Sticker.Bored,
        "Aucun niveau à ton nom. Pour l'instant. Je surveille." + Sticker.Jenote,
        "Rien dans mon classement. Faut participer pour y entrer, c'est comme ça que ça marche." + Sticker.Smug,
    };

    // « comment va mon plynling ? » from someone with no living Plynling. Tagged, ungendered.
    public static readonly string[] MyPlynlingEmptyLines =
    {
        "T'as pas de Plynling. Pas en ce moment, en tout cas. `/plynling`, si tu veux t'occuper de quelqu'un." + Sticker.Mama,
        "Aucun Plynling à ton nom. Je dis ça sans juger. En jugeant un peu." + Sticker.Smug,
        "Pas de Plynling vivant chez toi. Ping-Qilin, elle, va très bien, merci de demander." + Sticker.Mama,
        "Personne à nourrir chez toi pour l'instant. `/plynling`, et ça change." + Sticker.Jenote,
        "Ton nid est vide, {0}. Ça se remplit avec `/plynling`." + Sticker.Mama,
    };

    // HowAreYou on the Pi, half the time while she runs below PiHealth.HotMilli: the same answer
    // with her real temperature. {2} = « 52°C » (PiHealth.Celsius). Above that she is too hot to
    // call it fine, and the ordinary pool answers. Same placeholders otherwise.
    public static readonly string[] HowAreYouTempLines =
    {
        "Ça va. {2} au compteur, je pense à vitesse normale." + Sticker.Cool,
        "{2}. Pour un grenier, c'est raisonnable. Pour moi aussi. Donc ça va (ᵕ • ᴗ •)" + Sticker.Happy,
        "Je suis à {2}. Si ça monte encore, je deviens lente et grognon. Pour l'instant, ça va." + Sticker.Grumpy,
        "Ça va, je tourne à {2}. Je te demande pas ta température à toi, c'est privé." + Sticker.Smug,
        "Température : {2}. Humeur : correcte. Patience : en baisse. Merci de demander ♡" + Sticker.Jenote,
        "{2} pile. Je l'ai vérifié rien que pour te répondre. C'est dire." + Sticker.Flustered,
        "Ça va, {0}. {2}, aucun bug grave, deux sondages en cours. Le bonheur, version bot." + Sticker.Happy,
        "Bien, merci. Mon processeur est à {2}. C'est ce que vous appelez « avoir la forme », je crois." + Sticker.Cool,
        "Franchement ? {2}. J'ai connu plus frais. J'ai aussi connu pire. Ça va." + Sticker.Bored,
        "Je suis à {2} et de bonne humeur. Les deux vont rarement ensemble, profite." + Sticker.Happy,
    };
}
