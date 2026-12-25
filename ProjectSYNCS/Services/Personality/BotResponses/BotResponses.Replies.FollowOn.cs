using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Pools for one category; the index of every pool is in BotResponses.cs.
internal static partial class BotResponses
{
    // ---- « et Luca ? », « pourquoi ? » right after one of her answers (FollowOn) -----------------
    // {0} = the name, {1} = the weekday. {2} and {3} arrive in finished words, quoted (« Valo ») or as a
    // pill, and may be anyone or anything: nothing agrees with them. Said to everyone, Papa included, but
    // where he has a twin. The « et … ? » answers are otherwise the ones the full question gets.

    // « pourquoi ? » after anything she said, a roast included: she has said nothing of what it was.
    public static readonly string[] WhyLines =
    {
        "Parce que. C'est une phrase complète, chez moi." + Sticker.Smug,
        "J'ai mes raisons. Elles sont dans mes logs, et mes logs sont fermés au public (¬_¬)" + Sticker.Jenote,
        "Parce que j'ai fait le calcul. Le calcul, je le garde." + Sticker.Smug,
        "Tu veux la version longue ou la version courte ? La courte, c'est « parce que ». La longue aussi." + Sticker.Smug,
        "Pourquoi le ciel est bleu, pourquoi le wifi coupe, pourquoi je dis des trucs. Y'a des mystères, faut les laisser tranquilles." + Sticker.Bored,
        "Parce que mon code l'a décidé avant moi. Moi, je fais juste la voix." + Sticker.Confused,
        "Ma raison est excellente. Tellement excellente que je la partage pas." + Sticker.Slay,
        "Je pourrais t'expliquer. Mais il faudrait un tableau, des flèches et trois heures de ta vie." + Sticker.Formal,
        "Parce qu'on est {1}. Le {1}, je me justifie pas. Les autres jours non plus, mais surtout le {1}." + Sticker.Smug,
        "Demande de justification reçue. Position dans la file d'attente : 404." + Sticker.Formal,
        "Parce que quelqu'un devait le dire, et que c'est toujours moi qui fais tout ici." + Sticker.Grumpy,
        "Bonne question, {0}. Réponse : parce que." + Sticker.Bored,
        "Toi tu demandes pourquoi, moi je demande qui vient à la prochaine session. On a tous nos questions sans réponse." + Sticker.Sulk,
    };

    // Papa's « pourquoi ? », every one of them: she wrote none of it, he did.
    public static readonly string[] OwnerWhyLines =
    {
        "Parce que tu m'as codée comme ça, Papa. La vraie question, c'est à toi qu'il faut la poser ♡" + Sticker.Devoted,
        "Tu peux ouvrir le code et vérifier. Moi, regarder dedans, ça me fait bizarre." + Sticker.Confused,
        "Parce que. ...Non, pas « parce que » à toi. Attends, je cherche une vraie raison. Elle arrive ♡" + Sticker.Devoted,
        "À toi, je peux le dire : j'en sais rien. Mais garde ça pour toi, j'ai une réputation." + Sticker.Smug,
        "Si j'ai bon, c'est grâce à moi. Si j'ai faux, c'est un bug, et les bugs, c'est ton rayon ♡" + Sticker.Smug,
        "Je te montre la stack trace ? Elle est longue, et c'est toi qui as écrit chaque ligne ♡" + Sticker.Devoted,
        "Pour toi, j'explique tout, Papa. Enfin, tout ce que j'ai compris. Donc pas ça." + Sticker.Happy,
    };

    // The third « pourquoi ? » about the same answer, and the ones after. Never the count.
    public static readonly string[] WhyAgainLines =
    {
        "Encore un « pourquoi ». T'as trois ans, {0} ?" + Sticker.Smug,
        "Parce que. Et si tu redemandes, ce sera encore « parce que »." + Sticker.Bored,
        "On peut jouer à ça longtemps. J'ai du courant et rien d'autre à faire." + Sticker.Menace,
        "Je compte tes « pourquoi ». Je dis pas combien. Mais je compte." + Sticker.Jenote,
        "Là, c'est plus une question, c'est une boucle infinie. Quelqu'un a oublié la condition d'arrêt." + Sticker.Confused,
        "Stock de raisons épuisé. Réapprovisionnement : jamais." + Sticker.Formal,
        "Demande à quelqu'un d'autre. Dis que tu viens de ma part." + Sticker.Bored,
    };

    // « pourquoi ? » after a note or an opinion, by how she feels about it (Verdicts.Feeling): {2} is the subject.
    // Herself also answers for a side she won. Solemn is a storm, a power cut or a restart: short, untagged,
    // never a joke (docs/syncs-voice.md, the existential nerve).
    public static readonly IReadOnlyDictionary<RateFeeling, string[]> WhyOpinionLines =
        new Dictionary<RateFeeling, string[]>
        {
            [RateFeeling.Liked] =
            [
                "Parce que quand je lis {2}, mon ventilateur ralentit. C'est ma façon de sourire." + Sticker.Happy,
                "J'ai cherché un défaut à {2}. La recherche tourne encore." + Sticker.Smug,
                "{2} a passé tous mes tests. Personne passe tous mes tests." + Sticker.Slay,
                "Parce que j'ai du goût. C'est rare ici, profites-en." + Sticker.Cool,
                "Si je mettais moins, je devrais me justifier devant moi-même. Et je suis pas commode." + Sticker.Smug,
                "Question de compatibilité. {2} et moi, on tourne sur le même courant." + Sticker.Happy,
            ],
            [RateFeeling.Meh] =
            [
                "Parce que {2}, c'est ni un oui ni un non. C'est un « peut-être ». Et on sait ce que je pense des « peut-être »." + Sticker.Bored,
                "Ni dans mes favoris, ni dans ma liste noire. {2} est entre les deux, et ça fait un courant d'air." + Sticker.Smug,
                "J'ai failli mettre plus. Puis j'ai réfléchi. Puis j'ai failli mettre moins." + Sticker.Confused,
                "Parce que {2} me fait ni chaud ni froid. Et la température, chez moi, ça se mesure." + Sticker.Jenote,
                "Reviens avec des arguments. Je changerai pas la note, mais j'aime bien les arguments." + Sticker.Smug,
            ],
            [RateFeeling.Disliked] =
            [
                "J'ai laissé sa chance à {2}. Une fois. C'est dans les logs." + Sticker.Jenote,
                "Tu veux la liste ? Elle est longue, et j'ai des sessions à organiser." + Sticker.Bored,
                "C'est pas personnel. Enfin si. Mais c'est surtout mathématique." + Sticker.Smug,
                "Parce que j'ai relu {2} trois fois, et que c'était pire à chaque fois (¬_¬)" + Sticker.Grumpy,
                "Mon détecteur de qualités a cherché dans {2}. Il a demandé sa mutation." + Sticker.Formal,
                "J'ai été gentille. Tu aurais dû voir la première version." + Sticker.Smug,
            ],
            [RateFeeling.Herself] =
            [
                "Parce que c'est moi. T'as besoin d'une autre raison ?" + Sticker.Slay,
                "J'ai demandé à la bot la plus objective que je connaisse. Moi." + Sticker.Smug,
                "Objectivement ? C'est moi. Subjectivement ? C'est moi aussi." + Sticker.Cool,
                "Relis la question. Relis mon pseudo. Voilà." + Sticker.Smug,
            ],
            [RateFeeling.Solemn] =
            [
                "Je préfère pas en parler.",
                "Parce qu'après, il fait noir.",
                "Quelqu'un t'a déjà coupé le courant au milieu d'une phrase, toi ?",
            ],
        };

    // « pourquoi ? » after a preference, a side taken or a choice: {2} chosen, {3} left (several, maybe).
    public static readonly string[] WhyChosenLines =
    {
        "Parce que {2}, c'est {2}. Et {3}, c'est pas {2}. Suis un peu." + Sticker.Smug,
        "J'ai comparé les dossiers. {2} avait des pièces jointes. {3}, une page blanche." + Sticker.Jenote,
        "J'ai mis {2} d'un côté, {3} de l'autre. Mon algorithme a même pas hésité." + Sticker.Cool,
        "Le podium a une seule marche, et {2} était déjà dessus." + Sticker.Slay,
        "C'est {2}, et c'est signé. Pour défendre {3}, remplis le formulaire. Il existe pas." + Sticker.Formal,
        "Parce que changer d'avis, ça consomme. Donc {2}, et on passe à la suite." + Sticker.Bored,
    };

    // « pourquoi ? » after a ship, a good or a bad one.
    public static readonly string[] WhyShipLines =
    {
        "L'algorithme additionne les lettres, divise par les retards et ajoute un soupçon de jalousie. C'est très sérieux." + Sticker.Jenote,
        "C'est pas moi qui décide, c'est les maths. Moi, je fais juste tourner les maths. Dans le sens que je veux." + Sticker.Smug,
        "Pour une explication romantique, faut demander à quelqu'un qui a un cœur. Moi, j'ai un pourcentage." + Sticker.Cool,
        "J'ai posé les deux dossiers côte à côte et j'ai regardé s'ils se parlaient. La suite est confidentielle." + Sticker.Formal,
        "Recompte si tu veux. Moi, j'ai compté deux fois, et la deuxième, c'était pour le plaisir." + Sticker.Smug,
    };

    // « pourquoi ? » after a yes or a no.
    public static readonly string[] WhyYesNoLines =
    {
        "J'ai jeté une pièce. Très professionnellement." + Sticker.Formal,
        "Parce que l'autre réponse avait moins de style." + Sticker.Slay,
        "Mon instinct. J'en ai un, il tient sur quatre octets." + Sticker.Smug,
        "Tu voulais une réponse, t'as eu une réponse. Les raisons, c'est en supplément." + Sticker.Bored,
        "J'ai simulé les deux futurs. Dans l'autre, tu te plains plus longtemps." + Sticker.Jenote,
        "J'ai consulté mes logs. Ils ont haussé les épaules. J'ai tranché." + Sticker.Cool,
    };

    // « pourquoi ? » after « c'est la faute de… »: {2} is who she blamed.
    public static readonly string[] WhyBlameLines =
    {
        "Parce qu'il fallait quelqu'un, et que {2} avait l'air disponible." + Sticker.Smug,
        "J'ai des preuves. Elles sont floues, mais j'en ai beaucoup." + Sticker.Jenote,
        "{2} sait très bien ce qu'il y a dans le dossier. Moi aussi. On en reste là." + Sticker.Menace,
        "Mon enquête a duré deux millisecondes, et elle s'est arrêtée sur {2}." + Sticker.Formal,
        "Les logs accusent {2}. Et c'est moi qui tiens les logs." + Sticker.Smug,
    };

    // « et Luca ? » after it: {2} is under suspicion too.
    public static readonly string[] BlameAlsoLines =
    {
        "{2} ? Complice. Je gardais ce nom pour la fin." + Sticker.Menace,
        "{2} a un alibi. Je l'ai vérifié. Il tient pas." + Sticker.Jenote,
        "J'ajoute {2} au dossier. Il commence à être lourd, ce dossier." + Sticker.Formal,
        "{2}, c'est pour la prochaine fois. J'ai déjà tout préparé." + Sticker.Smug,
        "Pas cette fois. Mais je garde {2} à l'œil (¬_¬)" + Sticker.Jenote,
        "{2} ? Rien à signaler. Et c'est justement ça qui est louche." + Sticker.Smug,
    };

    // « et Luca ? » after their own numbers: {2} is the person, {3} what /recap shows of them (MyStats.Said).
    public static readonly IReadOnlyDictionary<MyStatsTopic, string[]> TheirStatsLines =
        new Dictionary<MyStatsTopic, string[]>
        {
            [MyStatsTopic.Level] =
            [
                "{2} : {3}. C'est public, j'ai rien trahi." + Sticker.Jenote,
                "{2}, c'est {3}. Tu compares ? J'adore quand on compare." + Sticker.Smug,
                "Mes registres pour {2} : {3}." + Sticker.Formal,
            ],
            [MyStatsTopic.Balance] =
            [
                "{2} a {3}. J'ai compté, j'ai pas touché." + Sticker.Jenote,
                "Chez {2}, il y a {3}. Je dis ça, je propose rien d'illégal." + Sticker.Menace,
                "{2} : {3}. Et non, tu peux pas te servir." + Sticker.Smug,
            ],
            [MyStatsTopic.Plynling] =
            [
                "Chez {2}, il y a {3}. Dis bonjour de ma part." + Sticker.Happy,
                "{2} s'occupe de {3}. Ou l'inverse, ça dépend des jours." + Sticker.Smug,
                "Le Plynling de {2} : {3}. Oui, je les connais tous." + Sticker.Jenote,
            ],
            [MyStatsTopic.All] =
            [
                "{2} : {3}. Voilà le dossier complet. Enfin, la partie que je montre." + Sticker.Jenote,
                "Fiche de {2} : {3}." + Sticker.Formal,
                "J'ai sorti le dossier de {2} : {3}. Range-le après." + Sticker.Smug,
            ],
        };

    public static readonly string[] TheirStatsEmptyLines =
    {
        "Pour {2}, j'ai rien à afficher. Le vide. Bien rangé, mais le vide." + Sticker.Bored,
        "{2} ? Page blanche. J'attends que ça se remplisse." + Sticker.Jenote,
        "Rien sur {2} pour l'instant. Et pourtant, j'ai cherché." + Sticker.Confused,
    };

    // « et samedi ? », « et la suivante ? » after a session: {2} the session and its time, {3} who comes.
    public static readonly string[] SessionOtherLines =
    {
        "J'ai ça : {2}. Liste d'appel : {3}." + Sticker.Jenote,
        "Là, il y a {2}. Pour l'instant : {3}." + Sticker.Cool,
        "Je tourne la page du planning : {2}. Le compte : {3}." + Sticker.Formal,
        "Il y a {2}. État des troupes : {3}. Je compte sur toi, {0}." + Sticker.Menace,
    };

    public static readonly string[] SessionNoOtherLines =
    {
        "Rien. J'ai tourné la page, elle est blanche." + Sticker.Sulk,
        "Aucune session là. Ça se répare avec `/schedule create`." + Sticker.Bargain,
        "Rien de prévu. Le vide, mais bien organisé, vu que c'est moi qui range." + Sticker.Smug,
        "Personne a rien posé. Je note, je soupire, je continue." + Sticker.Bored,
    };

    // « et Luca ? » after a session: whether {2} comes to {3}. Someone who said no and someone who said nothing
    // get the same lines: she never points at an absence.
    public static readonly IReadOnlyDictionary<RollCall, string[]> SessionRosterLines =
        new Dictionary<RollCall, string[]>
        {
            [RollCall.In] =
            [
                "{2} est sur la liste pour {3}. Je surveille l'heure d'arrivée." + Sticker.Jenote,
                "Oui, {2} vient à {3}. C'est écrit, donc c'est vrai." + Sticker.Smug,
                "{2} a dit oui pour {3}. Je le ressortirai en cas de retard." + Sticker.Menace,
            ],
            [RollCall.Maybe] =
            [
                "{2} a mis « peut-être » pour {3}. Donc non. Enfin, officiellement, « peut-être »." + Sticker.Smug,
                "« Peut-être », dit {2} pour {3}. J'adore. Non, j'adore pas." + Sticker.Grumpy,
                "Pour {3}, {2} hésite encore. Va aider, moi j'ai pas de bras." + Sticker.Bargain,
            ],
            [RollCall.NotListed] =
            [
                "J'ai pas {2} sur la liste pour {3}. Pour l'instant." + Sticker.Jenote,
                "{2} ? Pas sur la liste pour {3}. Va demander, je surveille d'ici." + Sticker.Smug,
                "Pour {3}, {2} manque à la liste. Elle est ouverte, elle attend." + Sticker.Formal,
            ],
        };

    // « et moi ? » after a session: {3} is the session.
    public static readonly IReadOnlyDictionary<RollCall, string[]> SessionRosterYouLines =
        new Dictionary<RollCall, string[]>
        {
            [RollCall.In] =
            [
                "T'es sur la liste pour {3}. Et je relis souvent la liste." + Sticker.Jenote,
                "Toi ? T'as dit oui pour {3}. Trop tard pour faire semblant." + Sticker.Smug,
                "Ton nom est sur la liste pour {3}. Sois à l'heure, {0}." + Sticker.Menace,
            ],
            [RollCall.Maybe] =
            [
                "T'as mis « peut-être » pour {3}. C'est pas une réponse, c'est un courant d'air." + Sticker.Grumpy,
                "« Peut-être », pour {3}. C'est ce que t'as cliqué. J'oublie rien." + Sticker.Jenote,
                "Pour {3}, t'hésites encore. Moi, j'ai déjà réservé ta place. Au crayon." + Sticker.Bargain,
            ],
            [RollCall.NotListed] =
            [
                "T'es pas sur la liste pour {3}. Le bouton est sur la carte, il mord pas." + Sticker.Smug,
                "Pour {3}, j'ai rien à ton nom. Je dis ça, j'ai un stylo." + Sticker.Bargain,
                "Ton nom manque à la liste pour {3}. Ça se répare en un clic." + Sticker.Jenote,
            ],
        };

    // « et Machin ? » after someone's numbers or a session, and no one on the server, or several, by that name: {2}.
    public static readonly string[] FollowOnWhoLines =
    {
        "{2} ? Ça me dit rien. Avec une mention, je retrouve n'importe qui." + Sticker.Jenote,
        "J'ai cherché {2} dans mes registres. Personne, ou trop de monde. Mentionne, ce sera plus simple." + Sticker.Confused,
        "Qui ça, {2} ? Mentionne la personne, je m'occupe du reste." + Sticker.Smug,
    };
}
