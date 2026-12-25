using System.Reflection;
using ProjectSYNCS.Helpers;
using static Check;

// 95. The second probe of what is said to her: some 1,300 replies, tags and name calls written blind, then
// every message she plainly misread pinned here with its fix. The worst were sad news answered « et c'était
// comment ? Sur dix ? », « je rigole » answered with a roast, and words that only look like
// something else (« valo ou lol » a laugh, « heureusement que t'es là » a question).
public static class ChatMisreadChecks
{
    private static readonly MethodInfo isMean = cues.GetMethod("IsMean", BindingFlags.Public | BindingFlags.Static, new[] { typeof(string) })!;
    private static readonly MethodInfo isBarePraise = cues.GetMethod("IsBarePraise", BindingFlags.Public | BindingFlags.Static)!;

    // « tu aimes pas X ? » asks about X, not about « pas X ».
    private static readonly (string Said, string? Subject)[] opinions =
    {
        ("tu aimes pas la pizza ?", "pizza"), ("t'aimes pas Minecraft ?", "Minecraft"), ("pourquoi t'aimes pas Minecraft ?", "Minecraft"), ("tu aimes la pizza ?", "pizza"),
    };

    private static string Intent(string s) => readIntent.Invoke(null, new object[] { s })!.ToString()!;

    // « Expected | a ; b ; c »: one reading, and what must be read so.
    private static readonly (string Intent, string[] Said)[] reads =
    {
        // ---- Sad news. Someone or an animal lost has its own lines: the Down ones speak of bad games and
        // of trees that look dead.
        ("Grief", new[]
        {
            "mon chat est mort", "mon chien est mort hier", "mon grand-père est décédé", "mon grand-père est mort", "ma mamie est morte cette nuit",
            "j'ai perdu ma grand-mère", "j'ai perdu mon père l'année dernière", "ma grand-mère vient de mourir", "mon hamster est mort ce matin",
            "mon pote est décédé", "je suis en deuil", "mon oncle nous a quittés", "on a enterré mon papy", "je vais à un enterrement demain",
            "mon plynling est mort", "le chat de ma sœur est mort",
        }),
        ("Down", new[]
        {
            "je me suis fait larguer", "ma copine m'a quitté", "mon copain m'a quittée", "elle m'a largué", "je me suis fait virer",
            "j'ai perdu mon boulot", "j'ai perdu mon job", "je suis à l'hôpital", "ma mère est à l'hôpital", "j'ai raté mon exam", "j'ai raté mon permis",
            "j'ai pas eu mon bac", "j'ai pas dormi de la nuit", "j'arrive pas à dormir", "j'ai mal à la tête", "j'ai la crève", "j'ai la grippe",
            "j'ai de la fièvre", "j'ai envie de rien", "je suis au bout de ma vie", "j'ai pleuré", "personne me parle", "tout le monde me déteste",
            "c'est pas la joie", "c'est dur en ce moment", "je vais pas bien du tout", "je suis pas bien du tout", "ça pourrait aller mieux",
            "je suis au fond du gouffre", "j'ai le moral dans les chaussettes", "j'ai le bourdon", "je me sens nul", "ça va pas trop non",
        }),

        // ---- Greetings and small talk.
        // No answer of their own (the owner's call): her usual lines.
        ("None", new[] { "joyeux noël", "joyeux noël syncs", "bonne année", "joyeuses fêtes", "joyeux anniversaire", "bon anniv syncs" }),
        ("Goodnight", new[] { "joyeux noël et bonne nuit" }),
        ("HowAreYou", new[]
        {
            "t'as passé une bonne nuit ?", "ta journée s'est bien passée ?", "bien merci et toi ?", "nickel et toi ?", "super et toi ?", "oui et toi ?",
            "bof et toi ?", "tranquille et toi", "bien et toi", "et toi ça va", "tu vas bien", "ça va toi", "ça dit quoi", "cmt tu vas", "cmt va ?",
            "sa roule ?", "ça farte ?", "tu te sens comment ?", "tu tiens le choc ?", "moi ça va et toi ?", "ça va et toi",
            "comment ça se passe la vie ?",
        }),
        ("Goodnight", new[]
        {
            "bn", "bn syncs", "douce nuit", "jvais pioncer", "je vais aller dormir", "je vais pas tarder à dormir", "je dois dormir",
            "je dois aller dormir", "faut que je dorme", "faut que j'aille dormir", "il est temps d'aller dormir", "je suis au lit",
        }),
        ("Goodbye", new[]
        {
            "bon we", "++", "a dem", "belle soirée", "belle journée à toi", "bonne fin de soirée", "bonnes vacances", "on se voit demain", "on se parle demain",
            "à la semaine pro", "à un de ces quatre", "allez tchô", "je pars", "bon je pars", "je m'éclipse", "a pluche",
        }),
        ("WhatAreYouDoing", new[]
        {
            "tu fesais quoi ?", "kestufé", "keske tu fais", "du nouveau ?", "des news ?", "quoi de neuf ?",
        }),
        ("AreYouThere", new[]
        {
            "t là ?", "toc toc", "t'es revenue ?", "t'es de retour ?", "te revoilà", "ah te voilà", "tu es debout ?", "encore debout ?", "tu dors déjà ?",
            "tu dors jamais ?", "pourquoi tu dis rien ?", "t'es muette ?", "tu dis plus rien ?", "tu parles plus ?", "t'as perdu ta langue ?",
        }),

        // ---- Making peace: a jab taken back, or her mood soothed (she denies having one).
        ("Apology", new[]
        {
            "je rigole", "mais je rigole", "t'inquiète je rigole", "jrigole", "je déconne", "je plaisante", "je blague", "je te taquine", "je te charrie",
            "c'est pour rigoler", "c'était pour rigoler", "c'était de l'ironie", "c'était ironique", "c'est du second degré", "c'est une blague",
            "excuse", "mille excuses", "c'était pas contre toi", "sans rancune", "sans rancune ?", "on fait la paix ?", "faisons la paix",
            "j'ai été méchant", "j'aurais pas dû",
        }),
        ("AreYouUpset", new[]
        {
            "boude pas", "fais pas la tête", "sois pas fâchée", "sois pas triste", "t'énerve pas", "te vexe pas", "le prends pas mal", "pleure pas",
            "fâchée ?", "jalouse ?", "jalouse", "t'es jalouse", "t'es jalouse avoue", "tu es susceptible", "mal lunée ?", "tu boudes",
        }),

        // ---- About her, about them.
        ("Love", new[]
        {
            "on t'aime", "on t'adore", "marry me", "tu veux être ma petite amie ?", "tu nous as manqué", "je tiens à toi",
        }),
        ("DoYouLoveMe", new[]
        {
            "dis je t'aime", "dis-moi je t'aime", "je t'ai manqué ?", "je te manque ?", "t'es mon amie ?", "on est toujours amis ?", "tu veux qu'on soit amis ?",
            "t'es contente de me voir ?",
        }),
        ("RememberMe", new[]
        {
            "tu te souviens ?", "tu te rappelles ?", "tu m'as reconnu ?", "tu sais quoi sur moi ?", "t'as oublié mon nom ?",
        }),
        ("AreYouABot", new[]
        {
            "es-tu un robot ?", "t'es vraiment une IA ?", "t'es un vrai bot ?", "c'est qui derrière syncs ?", "t'es pilotée par quelqu'un ?", "t'es pas humaine",
            "t'es un chatbot", "tu as une conscience ?",
        }),
        ("WhoAreYou", new[]
        {
            "c'est quoi ton rôle ?", "c'est quoi ton but ?", "t'as été créée par qui ?", "qui t'a fabriquée ?", "tu fais quoi comme bot ?",
        }),
        ("AboutHer", new[]
        {
            "t'es née où ?", "t'es née en quelle année ?",
        }),
        ("Crush", new[] { "t'es mariée ?", "tu sors avec qui ?", "c'est qui ton mec ?", "tu cherches l'amour ?" }),
        ("MyStats", new[] { "mon solde", "mon xp", "solde ?", "combien d'xp il me manque ?", "il me faut combien d'xp pour le prochain niveau ?" }),

        // ---- Agreeing, disagreeing, doubting, answering back.
        ("YouAreRight", new[]
        {
            "c'est ça", "c'est exactement ça", "voilà c'est ça", "tu m'as convaincu", "un point pour toi", "je suis de ton avis", "pareil", "moi aussi",
            "moi pareil", "moi non plus", "idem", "bien d'accord", "tu l'as dit", "je te le fais pas dire", "ça se tient", "based", "amen",
            "je suis d'accord avec toi", "je suis tout à fait d'accord",
        }),
        ("YouAreWrong", new[]
        {
            "pas d'accord avec toi", "je suis pas d'accord avec toi", "je suis pas trop d'accord", "pas du tout d'accord", "je suis pas tout à fait d'accord",
            "pas tout à fait", "t'as pas raison", "tu te goures", "tu te trompe", "raté", "perdu", "mauvaise réponse", "c'est absolument faux",
            "nimporte quoi", "aucun rapport", "non c'est l'inverse", "tu dis que des conneries", "tu dis que de la merde", "tu comprends rien",
            "tu comprends jamais rien",
        }),
        ("Disbelief", new[]
        {
            "tu rigoles ?", "tu rigoles", "tu plaisantes ?", "pour de vrai ?", "tu te moques de moi ?", "tu te moques de moi", "tu te fous de moi ?",
            "tu te fous de ma gueule ?", "tu te fiches de moi ?", "tu te payes ma tête ?", "c'est une blague ?", "j'ai du mal à te croire",
            "sérieux", "mdr c'est ça",
        }),
        ("Maybe", new[]
        {
            "j'en sais trop rien", "ça se discute", "je réfléchis", "laisse-moi réfléchir", "j'y réfléchis", "je vais y réfléchir", "plus ou moins",
            "couci-couça", "on sait pas",
        }),
        ("BackAtYou", new[]
        {
            "c'est toi", "non toi", "nan toi", "non c'est toi", "toi d'abord", "et toi alors", "tu peux parler", "tu peux parler toi", "miroir",
            "l'hôpital, la charité", "c'est réciproque", "même chose pour toi", "tu t'es vue ?", "tu t'es regardée ?",
        }),
        ("ShutUp", new[]
        {
            "silence bot", "on t'a pas demandé", "lâche-moi les baskets", "on s'en fiche de ton avis", "on s'en fout de ton avis", "j'ai pas demandé ton avis",
            "j'ai pas demandé", "qui t'a parlé ?",
        }),
        ("Thanks", new[] { "mersi", "gracias", "arigato", "danke", "tu me sauves la vie", "tu me sauves" }),
        ("Laughter", new[] { "tu m'as fait rire", "tu me fais trop rire", "t'es hilarante", "hilarante" }),

        // ---- Asked of her.
        ("Joke", new[] { "tu connais une bonne blague ?", "une petite blague ?", "une autre blague", "fais-nous marrer", "j'ai besoin de rire" }),
        ("FunFact", new[] { "raconte-moi une histoire", "raconte une histoire", "une petite anecdote ?", "un fait random", "instruis-moi" }),
        ("Bored", new[] { "jmennuie", "jm'ennuie", "je me fais iech", "c'est vide ici", "on fait quoi maintenant ?", "propose un truc", "tu proposes quoi ?" }),
        ("Help", new[]
        {
            "montre-moi les commandes", "je comprends pas", "comment on gagne des cailloux ?", "comment on gagne de l'xp ?",
            "comment avoir un plynling ?", "c'est quoi un plynling ?", "c'est quoi les cailloux ?", "ça sert à quoi les cailloux ?",
            "à quoi servent les cailloux ?",
        }),
        ("Question", new[]
        {
            "pourquoi", "pk", "comment ça", "wtf", "explique", "explique-toi", "développe", "de quoi tu parles", "tu racontes quoi",
            "qu'est-ce que tu racontes", "tu veux dire quoi", "t'en penses quoi", "comment tu sais ça",
        }),
        ("NextSession", new[]
        {
            "ya quoi ce soir ?", "y a quoi ce soir ?", "ya un truc de prévu ce week-end ?", "y a quoi au programme ?", "qui est là ce soir ?",
        }),
        ("ShouldI", new[]
        {
            "je dois y aller ?", "est-ce que je dois lui dire ?", "tu crois que je vais gagner ?", "valo ou lol", "valo ou lol ?", "pizza ou burger",
        }),
        ("Opinion", new[]
        {
            "note Luca", "note Luca sur 10", "note la pizza ananas", "donne une note à la raclette", "tu notes combien la raclette ?",
            "tu mets combien à la pizza ?", "tu donnes combien à Luca ?", "un avis sur Hades ?", "ton opinion sur Luca ?", "t'aime la pizza ?",
            "tu recommandes Hades ?", "que vaut Hades ?", "tu trouves Luca beau ?",
        }),
        ("Invite", new[] { "tu veux jouer ?", "viens boire un verre", "je t'offre un verre", "je te paye un café" }),
        ("Sharing", new[] { "c'est mon anniversaire", "aujourd'hui c'est mon anniv", "j'ai eu mon permis !", "je me suis levé tôt ce matin" }),
        ("LowEffort", new[]
        {
            "okok", "si tu le dis", "si tu veux", "admettons", "ma foi", "bah écoute", "ben dis donc", "oh mon dieu", "omg", "bruh", "uwu", "très bien",
            "pas de problème", "pas grave", "c'est pas grave", "laisse tomber", "nvm", "peu importe", "je sais", "oui je sais", "sans blague", "forcément",
            "mais oui", "ok boomer", "pas ouf", "bof bof", "tiens donc",
        }),
        // The second round of probing.
        ("Grief", new[]
        {
            "on a dû faire piquer mon chat", "mes poissons sont morts", "ma mamie est partie rejoindre les étoiles", "mon père est mort quand j'avais 10 ans",
            "c'est l'anniversaire de la mort de mon père", "mes grands-parents sont morts",
        }),
        ("Down", new[]
        {
            "j'ai loupé mon exam", "j'ai foiré mon entretien", "j'ai planté mon oral", "j'ai chopé la crève", "j'ai le cœur brisé", "on a rompu", "ma copine m'a trompé", "je suis en dépression", "je fais une dépression", "je suis en burn out", "je pète un câble",
            "rien va aujourd'hui", "plus rien ne va", "j'ai aucun ami", "j'ai pas d'amis", "j'ai personne à qui parler", "personne m'écoute", "ma vie est naze",
            "je suis pas en forme", "j'ai mal dormi", "je me suis cassé le bras", "je me suis pété la cheville", "je sors de l'hôpital",
        }),
        ("HowAreYou", new[] { "et toi comment ça va", "tu vas comment", "tu va bien ?", "tout va bien ?", "tout roule ?", "how are you" }),
        ("AreYouThere", new[] { "tu me lis ?" }),
        ("Question", new[] { "j'ai pas compris", "pas compris", "j'ai rien compris" }),
        ("WhoAreYou", new[] { "tu sers à quelque chose ?", "qui est ton maître ?", "c'est qui ton maître ?", "c'est quoi un syncs ?" }),
        ("AboutHer", new[] { "t'as été créée quand ?", "t'as un animal préféré ?" }),
        ("AreYouABot", new[] { "tu es une intelligence artificielle ?", "tu peux ressentir la douleur ?", "tu rêves ?" }),
        ("AreYouUpset", new[] { "je t'ai vexée ?", "je t'ai blessée ?", "arrête de faire la tête", "fais pas ta tête" }),
        ("Apology", new[] { "je le pensais pas", "je pensais pas ce que j'ai dit", "allez on se réconcilie" }),
        ("DoYouLoveMe", new[] { "c'est qui ton préféré ?", "t'as un préféré ?", "c'est moi ton préféré ?", "c'est moi le préféré ?" }),
        ("Love", new[] { "tu me plais", "t'es l'amour de ma vie", "t'es la femme de ma vie" }),
        ("ShouldI", new[]
        {
            "je prends quoi, valo ou lol ?", "on fait quoi, valo ou minecraft ?", "j'hésite entre pizza et burger", "ça vaut le coup ?",
            "est-ce que je vais réussir mon exam ?", "on va gagner ce soir ?",
        }),
        ("Joke", new[] { "raconte une histoire drôle", "t'as une vanne ?", "balance une vanne" }),
        ("FunFact", new[] { "étonne-moi", "surprends-moi" }),
        ("Bored", new[] { "c'est mort ce soir", "y a personne ici", "quelqu'un pour jouer ?" }),
        ("Help", new[] { "comment on monte de niveau ?", "c'est quoi un plynling", "comment j'adopte un plynling ?", "comment on adopte un plynling ?",
            "c'est quoi tes fonctions ?", "t'as quoi comme fonctionnalités ?", "y a quoi comme commandes ?" }),
        ("NextSession", new[] { "quelqu'un joue ce soir ?", "y a quelque chose ce soir ?" }),
        ("Roll", new[] { "lance le dé", "lance les dés" }),
        ("MyStats", new[] { "combien j'ai sur mon compte ?" }),
        ("ShutUp", new[] { "t'as pas fini de parler ?", "qui t'a demandé ton avis ?" }),
        ("YouAreRight", new[] { "+1", "100% d'accord" }),
        ("Disbelief", new[] { "ça sent le mytho" }),
        ("Maybe", new[] { "faut que je réfléchisse", "je vais voir" }),
        ("BackAtYou", new[] { "et toi donc", "c'est toi le bot", "dit la bot", "dit celle qui vit dans un grenier" }),
        ("Goodbye", new[] { "on se capte demain" }),
        ("LowEffort", new[] { "rien à dire", "sans commentaire", "au pire", "c'est la vie", "ah ok d'accord", "ok pas de soucis" }),
    };

    // What only looks like it. « Not | … »: read as anything but this.
    private static readonly (string Not, string[] Said)[] notReads =
    {
        ("Grief", new[]
        {
            "mon perso est mort", "mon pc est mort", "ma manette est morte", "mon frère est mort de rire", "je suis mort", "le boss est mort", "mon équipe est morte",
            "j'ai perdu mon chargeur", "j'ai perdu ma game", "ma mère est morte de rire", "mon chat est mort de fatigue", "le chat est mort ce soir, personne parle",
        }),
        ("Down", new[]
        {
            "j'ai raté le boss", "j'ai raté mon ult", "j'ai perdu mon stuff", "j'ai perdu mon pari", "je me suis fait virer du vocal", "j'ai peur du boss",
            "j'ai pleuré de rire", "il m'a quitté en pleine game", "je suis crevé", "je suis fatigué", "c'est dur ce boss", "j'ai mal joué",
            "j'arrive pas à dormir chez Luca à cause du chien qui ronfle toute la nuit, mais c'est marrant",
        }),
        ("Apology", new[]
        {
            "je rigole pas", "je plaisante pas", "je déconne pas", "c'est pas une blague", "c'est une blague ?", "je rigole trop avec Luca sur ce jeu",
            "c'est quoi ton excuse", "c'est une excuse",
        }),
        ("AreYouUpset", new[] { "Luca est jalouse de moi", "t'es triste", "il est jaloux" }),
        ("AreYouThere", new[] { "heureusement que t'es là", "contente que tu sois là", "tu dors jamais toi", "on est de retour" }),
        ("Goodbye", new[]
        {
            "quelle belle journée", "je pars en vacances demain", "tu m'en veux si je pars ?", "je dois y aller ?", "on se voit demain à la session ?", "+1",
        }),
        ("Goodnight", new[] { "t'as passé une bonne nuit ?", "je vais pas dormir", "je dois dormir chez Luca" }),
        ("YouAreRight", new[]
        {
            "pas d'accord avec toi", "c'est ça ?", "moi aussi j'ai faim", "pas tout à fait d'accord", "tu l'as dit à Luca ?", "c'est pareil sur Switch",
        }),
        ("YouAreWrong", new[] { "j'ai perdu", "on a perdu", "merci mais non merci", "raté le boss encore" }),
        ("Laughter", new[] { "valo ou lol", "on joue à lol", "une game de lol", "tu connais une bonne blague ?", "t'es sur lol", "lol ou valo" }),
        ("Joke", new[] { "mauvaise blague", "ta blague est nulle" }),
        ("Opinion", new[]
        {
            "on s'en fiche de ton avis", "j'ai pas demandé ton avis", "je suis de ton avis", "note bien l'heure", "note que je suis pas d'accord",
            "tu recommandes ou pas ?", "prends note de ça",
        }),
        ("BackAtYou", new[] { "c'est toi ?", "tu peux parler moins fort ?", "c'est toi qui organises ?", "le miroir est cassé" }),
        ("ShutUp", new[] { "j'ai pas demandé de session", "qui t'a demandé de remonter le sondage ?" }),
        ("ShouldI", new[] { "plus ou moins", "tôt ou tard", "lundi ou mardi", "8 ou 9", "petit sondage pizza ou burger ?" }),
        ("Request", new[] { "tu peux parler", "rappel : la session est à 21h", "sondage nul" }),
        ("Help", new[] { "tu comprends rien", "c'est quoi les sessions de Luca", "je comprends pas pourquoi il a fait ça" }),
        ("Sharing", new[] { "j'ai pas compris", "j'suis fan", "je m'incline", "je suis pas trop d'accord" }),
        ("Maybe", new[] { "on sait pas jouer", "je réfléchis à mon build" }),
        ("Thanks", new[] { "tu me sauves la game à chaque fois" }),
        ("MyStats", new[] { "mon plynling", "solde d'hiver" }),
        ("Bored", new[] { "tu proposes quoi comme jeu samedi ?", "propose un créneau pour samedi" }),
        ("Question", new[] { "explique-lui", "what a play" }),
        // The second round of probing.
        ("Grief", new[]
        {
            "mon chat est mort de faim", "j'ai perdu mon chat dans minecraft", "mon frère est mort au premier round", "ton chat est mort ?",
            "mon chien est mort dans red dead", "ma copine est morte de fatigue", "la mort de mon perso", "mon pote est mort quand le boss a tapé",
        }),
        ("Down", new[]
        {
            "il m'a trompé avec sa feinte", "rien va changer avec ce patch", "je me suis cassé la tête sur ce puzzle", "je me suis cassé le bras dans Skyrim",
            "j'ai raté le code du coffre", "personne me parle de ce film", "personne m'écoute en vocal", "j'ai pas d'amis en ligne ce soir",
        }),
        ("Maybe", new[] { "plus ou moins grand", "je vais voir mon pote" }),
        ("Opinion", new[] { "note : on joue à 21h", "que vaut mieux faire ?", "note la recette", "un avis sur la question ne fait pas de mal" }),
        ("YouAreRight", new[] { "+100", "on est +1 ce soir" }),
        ("BackAtYou", new[] { "c'est toi le bot ?", "et toi donc tu viens ?" }),
        ("Love", new[] { "tu me plais pas" }),
        ("Bored", new[] { "y a personne qui veut du pain" }),
        // Voice-chat checks, and the garden.
        ("AreYouThere", new[] { "tu m'entends ?", "tu me reçois ?", "t'as planté ?" }),
        ("Request", new[] { "Luca m'a dit rappelle moi demain", "rappelle moi ton nom", "rappelle-toi de la dernière fois", "réveille-toi, la session commence", "faut que tu me rappelles les règles" }),
    };

    // Requests, by what they ask for.
    private static readonly (string Topic, string[] Said)[] asks =
    {
        ("Reminder", new[]
        {
            "rappel moi dans 10min de sortir le chien", "met moi un rappel à 20h pour la pizza", "reveille moi a 7h", "réveille-moi demain à 7h",
            "tu me rappelles dans 2h ?", "n'oublie pas de me rappeler demain de voter",
            "dans 20 minutes rappelle moi la pizza", "demain à 9h rappelle-moi d'appeler le dentiste", "faut que tu me rappelles un truc demain",
        }),
        ("Session", new[] { "prévois une session dimanche" }),
        ("Teams", new[] { "sépare-nous en équipes", "répartis-nous en deux équipes" }),
        ("Poll", new[] { "petit sondage pizza ou burger ?", "sondage : pizza ou sushi ?", "un vote : samedi ou dimanche ?", "on vote ? valo ou lol" }),
    };

    public static void Run()
    {
        foreach (var (said, subject) in opinions)
            if (Opinion.Read(said)?.Subject is var got && got != subject) Fail($"Opinion.Read(\"{said}\") is about « {got} », expected « {subject} »");

        foreach (var (expected, said) in reads)
            foreach (var text in said)
                if (Intent(text) is var got && got != expected) Fail($"ReadIntent(\"{text}\") = {got}, expected {expected}");

        foreach (var (not, said) in notReads)
            foreach (var text in said)
                if (Intent(text) == not) Fail($"ReadIntent(\"{text}\") = {not}, should not be");

        foreach (var (topic, said) in asks)
            foreach (var text in said)
            {
                if (Intent(text) is var got && got != "Request") Fail($"ReadIntent(\"{text}\") = {got}, expected Request");
                if (readTopic.Invoke(null, new object[] { text })?.ToString() is var t && t != topic) Fail($"ReadRequestTopic(\"{text}\") = {t}, expected {topic}");
            }

        // What the reminder and the vote hold, once asked that way.
        var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        foreach (var (text, expected) in new[]
        {
            ("rappel moi dans 10min de sortir le chien", "Sortir le chien"), ("met moi un rappel à 20h pour la pizza", "La pizza"),
            ("n'oublie pas de me rappeler demain de voter", "Voter"), ("tu me rappelles dans 2h de manger ?", "Manger"),
            ("dans 20 minutes rappelle moi la pizza", "La pizza"), ("faut que tu me rappelles demain de voter", "Voter"),
        })
        {
            var ask = ChatRequest.ReadReminder(text, now);
            if (!string.Equals(ask.Text.TrimEnd('?', ' '), expected, StringComparison.OrdinalIgnoreCase) || ask.Due is null)
                Fail($"ReadReminder(\"{text}\") = \"{ask.Text}\" at {ask.Due}, expected \"{expected}\"");
        }
        foreach (var text in new[] { "petit sondage pizza ou burger ?", "sondage : pizza ou sushi ?" })
            if (ChatRequest.ReadVote(text).Options.Count != 2) Fail($"ReadVote(\"{text}\") has {ChatRequest.ReadVote(text).Options.Count} options, expected 2");

        // The choice, the note and the time said first run on whatever anyone sends, on the gateway task.
        var spaces = new string(' ', 1900);
        foreach (var hostile in new[]
        {
            "je prends quoi" + spaces + "x", "on fait quoi" + spaces + "valo" + spaces + "x", "j'hésite entre" + spaces + "x" + spaces, "note" + spaces + "x" + spaces + ".",
            "tu trouves" + spaces + "x" + spaces + "?", string.Concat(Enumerable.Repeat("un avis sur ", 160)), string.Concat(Enumerable.Repeat("tu trouves a ", 150)) + "?",
            string.Concat(Enumerable.Repeat("dans 2 ", 280)) + "rappelle moi", new string('+', 1900) + "x", string.Concat(Enumerable.Repeat("mon chat ", 220)) + "est mort de",
        })
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Intent(hostile);
            if (watch.ElapsedMilliseconds > 500) Fail($"ReadIntent took {watch.ElapsedMilliseconds} ms on \"{hostile[..14]}…\" ({hostile.Length} chars)");
        }

        // The mood. Kind words that were roasted or read as a question, digs that thanked her.
        foreach (var (expected, said) in new[]
        {
            ("Nice", new[]
            {
                "heureusement que t'es là", "contente que tu sois là", "content de te voir", "ça fait plaisir de te voir", "t'es plutôt cool",
                "quelle reine", "t'as du répondant", "t'as de la répartie", "c'est la meilleure réponse", "meilleur bot du monde", "t'assures",
                "j'adore ta réponse", "c'est toi la meilleure",
            }),
            ("Mean", new[]
            {
                "tu te crois drôle ?", "tu te crois drôle", "mee6 est meilleur", "mee6 est mieux que toi", "l'autre bot est mieux", "ftg", "vtff", "ferme ta grande gueule",
                "va niquer ta mère", "ta mère la pute", "sac à merde", "grosse merde", "sale pute", "pétasse", "pauvre tache", "espèce de tarée", "t'es qu'une conne",
                "tu casses les couilles", "tu casses les pieds", "tu nous saoules", "tu saoules", "tu fais chier", "tu m'emmerdes", "tu me dégoûtes",
                "t'es bonne à rien", "t'es à chier", "t'aurais jamais dû exister", "t'es pas une lumière", "t'es malaisante", "t'es aigrie", "t'es hautaine",
                "t'es pas maline", "tu te la racontes", "c'est quoi cette réponse de merde", "réponse éclatée", "t'as pas de cerveau", "je te déteste", "t'es chiant", "t'es chiante",
                "je déteste ta voix", "je déteste ce bot", "on déteste tous ce bot",
            }),
            // Pleas and orders are not compliments, and ordinary chat stays out of the reactions and /shame.
            ("None", new[]
            {
                "sois gentille", "sois sympa", "un peu de respect", "tout doux", "soyez gentils avec lui", "j'ai envie de rien", "c'est malaisant",
                "il casse les couilles ce boss", "j'ai pas mal joué", "t'es pas mal en retard", "content de voir du monde", "c'est pas une lumière qu'il faut ici",
                "bonne à rien faire d'autre", "je me la raconte pas", "il a une meilleure manette", "c'est quoi ta race dans Skyrim", "une espèce de gros boss",
                // Disliking a thing is no insult, to her or in /shame.
                "je déteste ce jeu", "je déteste le lundi", "je déteste noël", "je hais les araignées", "il déteste le poisson", "c'est chiant ce niveau",
                "la meilleure stratégie c'est de camper", "je veux un bisou de ma copine", "tu m'énerves pas du tout",
            }),
        })
            foreach (var text in said)
                if (Mood(text) is var got && got != expected) Fail($"Analyze(\"{text}\") = {got}, expected {expected}");

        // Sad news that swears at nobody is comforted, not roasted; a taunt that doubts stays an insult.
        foreach (var (text, expected) in new[]
        {
            ("tout le monde me déteste", false), ("mon chat est mort, journée de merde", false), ("j'ai raté mon permis, je suis nul", false),
            ("tu te fous de ma gueule ?", false), ("sale pute", true), ("espèce de tarée", true),
        })
            if ((bool)isMean.Invoke(null, new object[] { text })! != expected)
                Fail($"IsMean(\"{text}\") = {!expected}, expected {expected}");

        // Praise that is the whole message, said to her.
        foreach (var (text, expected) in new[]
        {
            ("pas bête", true), ("c'est pas bête", true), ("pas con", true), ("pas con ça", true), ("malin", true), ("bien envoyé", true), ("bien balancé", true),
            ("ça c'est envoyé", true), ("je m'incline", true), ("t'es pas mal", true), ("t'es pas si mal", true), ("t'as du style", true), ("jolie robe", true),
            ("trop bon", true), ("c'est beau", true), ("que c'est beau", true), ("aww", true), ("10/10", true), ("20/20", true), ("quel talent", true),
            ("j'suis fan", true), ("je suis fan", true), ("trop aimable", true), ("bisou", true), ("la meilleure", true),
            ("pas con le boss", false), ("malin et demi", false), ("je suis fan de ce jeu", false), ("t'es pas mal en retard", false), ("trop bon ce kebab", false),
        })
            if ((bool)isBarePraise.Invoke(null, new object[] { text })! != expected)
                Fail($"MessageCues.IsBarePraise(\"{text}\") = {!expected}, expected {expected}");
    }
}
