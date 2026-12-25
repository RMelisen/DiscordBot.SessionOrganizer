using System.Reflection;
using ProjectSYNCS.Helpers;
using static Check;

// 96. « et Luca ? » and « pourquoi ? » right after one of her answers (FollowOn): what counts as one, what it
// becomes given what she had just answered, how long she remembers, and whom she hears without her name.
public static class ChatFollowOnChecks
{
    private const ulong Self = 999, Asker = 1, Luca = 2, Sandra = 3;
    // A Friday noon in Paris.
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 11, 0, 0, TimeSpan.Zero);

    private static readonly MethodInfo readFollowOn = cues.GetMethod("ReadFollowOn", BindingFlags.Public | BindingFlags.Static)!;
    private static FollowOnAsk? Heard(string text) => (FollowOnAsk?)readFollowOn.Invoke(null, new object[] { text, Self, Now });

    // The server's members as the plan sees them: Luca and Sandra, tagged or typed.
    private static ulong? Member(string side) => TypedText.Normalize(side) switch
    {
        "luca" or "2" => Luca,
        "sandra" or "3" => Sandra,
        "1" => Asker,
        _ => null,
    };

    private static FollowOnPlan? Next(string text, AnswerTopic topic, ulong asker = Asker) =>
        Heard(text) is { } ask ? FollowOn.Plan(ask, topic, asker, Member) : null;

    public static void Run()
    {
        Reads();
        Plans();
        Listens();
        Sessions();
        Words();
    }

    private static void Reads()
    {
        // « et X ? »: X, as /rate would be typed.
        foreach (var (text, subject) in new[]
        {
            ("et Luca ?", "Luca"), ("et Luca", "Luca"), ("Et Luca ?!", "Luca"), ("et la pizza ?", "pizza"), ("et la pizza ananas ?", "pizza ananas"),
            ("et moi ?", "moi"), ("et toi ?", "toi"), ("et <@2> ?", "<@2>"), ("et <@2>", "<@2>"), ("<@999> et Luca ?", "Luca"), ("et Luca <@999> ?", "Luca"),
            ("et <@999> ?", "toi"), ("syncs et Luca ?", "Luca"), ("syncs, et Luca ?", "Luca"), ("et Luca syncs ?", "Luca"), ("et Luca ? 😏", "Luca"),
            ("mais et Luca ?", "Luca"), ("ok et Luca ?", "Luca"), ("mdr et Luca ?", "Luca"), ("ah ok, et Luca ?", "Luca"), ("et du coup Luca ?", "Luca"),
            ("et sinon Luca ?", "Luca"), ("et Luca alors ?", "Luca"), ("et Luca du coup ?", "Luca"), ("et avec Luca ?", "Luca"), ("et pour Luca ?", "Luca"),
            ("et LoL ?", "LoL"), ("et Quokka ?", "Quokka"), ("et Papa ?", "Papa"), ("et le jeu de Luca ?", "jeu de Luca"), ("et cette pizza ?", "cette pizza"),
            ("et Luca aussi ?", "Luca"), ("et contre Sandra ?", "Sandra"), ("et Baldur's Gate 3 ?", "Baldur's Gate 3"),
            ("et niveau raclette ?", "raclette"), ("et question raclette ?", "raclette"), ("et côté bouffe ?", "bouffe"), ("et face à CS ?", "CS"), ("et sur Luca ?", "Luca"),
            ("et <@999> et Luca ?", "toi et Luca"), ("et entre moi et Sandra ?", "moi et Sandra"),
        })
            if (Heard(text) is not { Kind: FollowOnKind.And, When: false } ask || ask.Subject != subject)
                Fail($"ReadFollowOn(\"{text}\") = {Heard(text)}, expected « et {subject} »");

        // A day or « la suivante » is a when, never a thing to rate.
        foreach (var text in new[]
        {
            "et demain ?", "et samedi ?", "et ce soir ?", "et après-demain ?", "et dimanche soir ?", "et la suivante ?", "et après ?", "et celle d'après ?",
            "et ensuite ?", "et ce week-end ?", "et la prochaine ?",
            "et la semaine prochaine ?", "et la prochaine fois ?", "et la d'après ?", "et la fois d'après ?",
        })
            if (Heard(text) is not { Kind: FollowOnKind.And, When: true }) Fail($"ReadFollowOn(\"{text}\") = {Heard(text)}, expected a when");

        foreach (var text in new[]
        {
            "pourquoi ?", "pourquoi", "Pourquoi ??", "pk ?", "pk", "pq ?", "pkoi", "mais pourquoi ?", "et pourquoi ?", "ah bon pourquoi ?", "nan mais pourquoi ?",
            "pourquoi ça ?", "pourquoi donc ?", "pourquoi tu dis ça ?", "pourquoi tu penses ça ?", "pour quelle raison ?", "c'est quoi la raison ?",
            "pourquoi cette note ?", "pourquoi si peu ?", "pourquoi 3/10 ?", "pourquoi non ?", "pourquoi oui ?", "justifie", "justifie-toi", "argumente",
            "développe", "explique", "explique-toi", "tu peux expliquer ?", "comment ça ?", "en quoi ?", "parce que ?", "syncs pourquoi ?", "pourquoi syncs ?",
            "<@999> pourquoi ?", "t'as des arguments ?", "pourquoi ce choix ?", "mdr pourquoi", "why ?", "qu'est-ce qui te fait dire ça ?",
            "pourquoiiii", "pourquoooi ?", "pourqoui ?", "porquoi ?", "pourquoi 8 sur 10 ?", "pourquoi 12% ?", "pourquoi pas 10 ?", "pourquoi pas plus ?", "pourquoi tant ?",
            "pourquoi cette note là ?", "pourquoi une note pareille ?", "comment ça 8 ?", "dis pourquoi", "dis-moi pourquoi", "tes raisons ?", "donne tes raisons",
            "donne-moi une raison", "développe un peu", "tu peux préciser ?", "précise", "t'as une raison ?", "sur quelle base ?", "basé sur quoi ?",
            "selon quels critères ?", "c'est-à-dire ?", "pourquoi tu l'aimes pas ?", "pourquoi c'est lui ?", "pourquoi encore lui ?", "pourquoi tant de haine ?",
        })
            if (Heard(text) is not { Kind: FollowOnKind.Why, Subject: "", Not: false }) Fail($"ReadFollowOn(\"{text}\") = {Heard(text)}, expected a bare why");

        foreach (var (text, subject, not) in new[]
        {
            ("pourquoi Luca ?", "Luca", false), ("pourquoi <@2> ?", "<@2>", false), ("pourquoi moi ?", "moi", false), ("pourquoi pas LoL ?", "LoL", true),
            ("pourquoi pas Luca ?", "Luca", true), ("mais pourquoi Luca ?", "Luca", false), ("pourquoi pas moi ?", "moi", true),
            ("pourquoi toujours Luca ?", "Luca", false), ("pourquoi c'est Luca ?", "Luca", false), ("pourquoi t'aimes pas Minecraft ?", "Minecraft", false),
            ("pourquoi tu aimes Minecraft ?", "Minecraft", false), ("pourquoi tu préfères Valo ?", "Valo", false), ("pourquoi tu détestes la pluie ?", "pluie", false),
        })
            if (Heard(text) is not { Kind: FollowOnKind.Why } ask || ask.Subject != subject || ask.Not != not)
                Fail($"ReadFollowOn(\"{text}\") = {Heard(text)}, expected why {(not ? "not " : "")}{subject}");

        // Everything else that opens on « et » or « pourquoi », and what has an answer of its own already.
        foreach (var text in new[]
        {
            "et alors ?", "et donc ?", "et voilà", "et puis quoi encore ?", "et c'est tout ?", "et quoi ?", "et qui ?", "et si on jouait ?", "et tu fais quoi ?",
            "et Luca il fait quoi ?", "et Luca a dit quoi ?", "et on joue à quoi ?", "et là ?", "et maintenant tu dis quoi ?", "et les autres ?",
            "et tout le monde ?", "et lui ?", "et elle ?", "et ta sœur ?", "et ta mère ?", "et merde", "et bam", "et bonne nuit", "et merci", "et merci pour tout",
            "et bon appétit", "et comment ?", "et ?", "et", "Luca ?", "et toi ça va ?", "et toi, ça va ?", "et mes cailloux ?", "et ton avis sur Luca ?",
            "et tu penses quoi de Luca ?", "et rebelote", "et vive la Belgique", "et ta version ?", "et lance un dé", "et un, et deux, et trois zéro",
            "et en plus il pleut", "et hop", "et surtout pas Luca", "et pas toi", "et moi je dis que c'est faux", "et ta gueule ?",
            "je sais pas pourquoi", "pourquoi pas ?", "pourquoi pas", "pourquoi tu m'ignores ?", "pourquoi le ciel est bleu ?", "pourquoi Luca vient pas ?",
            "pourquoi t'es nulle ?", "pourquoi faire ?", "explique-moi les sondages", "je t'explique", "t'es sûre ?", "source ?", "merci", "ok", "la raison du plus fort",
            "pourquoi tu réponds pas ?", "et les deux ?", "et 30 autres", "et bah", "et ben", "et beh", "et ouais", "et oui", "et nan", "et si", "et ouep", "pourquoi tu m'aimes pas ?", "pourquoi t'es comme ça ?", "précise l'heure", "dis pourquoi pas",
            "et le jeu que Luca aime bien et qu'on a testé hier soir ?", "source de vie", "et 1h de retard, une !",
        })
            if (Heard(text) is { } ask) Fail($"ReadFollowOn(\"{text}\") = {ask}, expected none");

        // Asked, or only said: without her name, only the asked one is heard.
        if (Heard("et Luca") is not { Asked: false } || Heard("et Luca ?") is not { Asked: true }) Fail("FollowOnAsk.Asked doesn't follow the « ? »");

        // Whether someone comes: only a session has an answer to that.
        foreach (var (text, who) in new[]
        {
            ("et Luca il vient ?", "Luca"), ("et Luca vient ?", "Luca"), ("et Luca, il est là ?", "Luca"), ("et moi je suis inscrit ?", "moi"), ("et <@2> elle vient ?", "<@2>"),
            ("et Sandra elle est inscrite ?", "Sandra"), ("et Luca il sera là ?", "Luca"),
        })
            if (Heard(text) is not { Kind: FollowOnKind.And, Comes: true } ask || ask.Subject != who) Fail($"ReadFollowOn(\"{text}\") = {Heard(text)}, expected whether {who} comes");

        // A crafted message gives up quickly.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        foreach (var hostile in new[]
        {
            "et " + new string(' ', 1900) + "x", string.Concat(Enumerable.Repeat("et du coup ", 180)), string.Concat(Enumerable.Repeat("pourquoi pas ", 150)),
            "mdr " + string.Concat(Enumerable.Repeat("ok ", 600)) + "et Luca", "et " + string.Concat(Enumerable.Repeat("<@999> ", 250)),
        })
            Heard(hostile);
        if (clock.ElapsedMilliseconds > 2500) Fail($"ReadFollowOn took {clock.ElapsedMilliseconds} ms on crafted messages");
    }

    private static void Plans()
    {
        var opinion = new AnswerTopic(AnswerTopicKind.Opinion, "Luca");
        var prefer = new AnswerTopic(AnswerTopicKind.Prefer, "Valo", "LoL");
        var sides = new AnswerTopic(AnswerTopicKind.Sides, "<@1>", "<@2>");
        var choice = new AnswerTopic(AnswerTopicKind.Choice, "pizza", "burger");
        var yes = new AnswerTopic(AnswerTopicKind.YesNo);
        var ship = new AnswerTopic(AnswerTopicKind.Ship, "<@1>", "<@2>");
        var others = new AnswerTopic(AnswerTopicKind.Ship, "Luca", "Sandra");
        var blame = new AnswerTopic(AnswerTopicKind.Blame, "<@2>");
        var stats = new AnswerTopic(AnswerTopicKind.Stats) { Stats = MyStatsTopic.Level };
        var session = new AnswerTopic(AnswerTopicKind.Session) { SessionId = 7 };
        var love = new AnswerTopic(AnswerTopicKind.Love);

        void Is(string text, AnswerTopic topic, FollowOnAnswer answer, string a = "", string b = "")
        {
            var expected = new FollowOnPlan(answer, a, b);
            if (Next(text, topic) is var got && got != expected) Fail($"after {topic.Kind}, « {text} » plans {got}, expected {expected}");
        }
        void No(string text, AnswerTopic topic)
        {
            if (Next(text, topic) is { } got) Fail($"after {topic.Kind}, « {text} » plans {got}, expected nothing");
        }

        // The same question, about the new one.
        Is("et Sandra ?", opinion, FollowOnAnswer.Opinion, "Sandra");
        Is("et toi ?", opinion, FollowOnAnswer.Opinion, "toi");
        Is("et moi ?", opinion, FollowOnAnswer.RateMe);
        Is("et <@1> ?", opinion, FollowOnAnswer.RateMe);
        No("et demain ?", opinion);
        Is("et Sandra ?", love, FollowOnAnswer.Opinion, "Sandra");
        No("et moi ?", love);
        // The one she chose, against the new one.
        Is("et CS ?", prefer, FollowOnAnswer.Prefer, "Valo", "CS");
        Is("et Sandra ?", sides, FollowOnAnswer.Sides, "<@1>", "Sandra");
        Is("et des sushis ?", choice, FollowOnAnswer.Choice, "pizza", "sushis");
        // Two of them named: the same question, both sides new.
        Is("et entre moi et Sandra ?", sides, FollowOnAnswer.Sides, "<@1>", "Sandra");
        Is("et entre CS et Fortnite ?", prefer, FollowOnAnswer.Prefer, "CS", "Fortnite");
        // Already in it: she stands by what she said.
        Is("et LoL ?", prefer, FollowOnAnswer.Why);
        Is("et Luca ?", sides, FollowOnAnswer.Why);
        Is("et le burger ?", choice, FollowOnAnswer.Why);
        // « et samedi ? » after « je devrais y aller ? »: a day fits there.
        Is("et samedi ?", yes, FollowOnAnswer.YesNo);
        Is("et Luca ?", yes, FollowOnAnswer.YesNo);
        // The asker stays in the ship; two named are a ship of their own; the asker alone wants a match.
        Is("et avec Sandra ?", ship, FollowOnAnswer.Ship, "<@1>", "Sandra");
        Is("et toi ?", ship, FollowOnAnswer.Ship, "<@1>", "toi");
        Is("et Papa ?", others, FollowOnAnswer.Ship, "Luca", "Papa");
        Is("et Papa et Tata ?", others, FollowOnAnswer.Ship, "Papa", "Tata");
        Is("et moi ?", others, FollowOnAnswer.BestMatch);
        Is("et Sandra ?", others, FollowOnAnswer.Why);
        No("et Papa et Tata ?", opinion);
        No("et demain ?", ship);
        Is("et Sandra ?", blame, FollowOnAnswer.BlameAlso, "Sandra");
        Is("et moi ?", blame, FollowOnAnswer.BlameAlso, "<@1>");
        Is("et Luca ?", blame, FollowOnAnswer.Why);
        No("et toi ?", blame);
        // Their numbers and the sessions need someone she knows, or a day.
        Is("et Luca ?", stats, FollowOnAnswer.Stats, "Luca");
        Is("et moi ?", stats, FollowOnAnswer.Stats, "<@1>");
        No("et toi ?", stats);
        // « le Plynling de Luca »: Luca's, and that number rather than the one before.
        foreach (var (text, about) in new (string, MyStatsTopic?)[]
        {
            ("et celui de Luca ?", null), ("et ceux de Luca ?", null), ("et le niveau de Luca ?", MyStatsTopic.Level), ("et les cailloux de Luca ?", MyStatsTopic.Balance),
            ("et le Plynling de Luca ?", MyStatsTopic.Plynling), ("et les stats de Luca ?", MyStatsTopic.All), ("et le solde d'Alex ?", MyStatsTopic.Balance),
        })
            if (Next(text, stats) is var got && got != new FollowOnPlan(FollowOnAnswer.Stats, text.Contains("Alex") ? "Alex" : "Luca") { Stats = about })
                Fail($"after Stats, « {text} » plans {got}, expected {about} of theirs");
        No("et samedi ?", stats);
        Is("et samedi ?", session, FollowOnAnswer.Session, "", "samedi");
        Is("et la suivante ?", session, FollowOnAnswer.Session, "", "la suivante");
        Is("et Luca ?", session, FollowOnAnswer.Session, "Luca");
        Is("et moi ?", session, FollowOnAnswer.Session, "<@1>");
        No("et toi ?", session);
        Is("et Luca il vient ?", session, FollowOnAnswer.Session, "Luca");
        Is("et moi je suis inscrit ?", session, FollowOnAnswer.Session, "<@1>");
        No("et Luca il vient ?", opinion);
        // After a roast there is no « et ».
        No("et Luca ?", AnswerTopic.Other);

        // « pourquoi ? » fits any answer; the third gets on her nerves.
        foreach (var topic in new[] { opinion, prefer, sides, choice, yes, ship, blame, stats, session, love, AnswerTopic.Other })
        {
            Is("pourquoi ?", topic, FollowOnAnswer.Why);
            Is("pourquoi ?", topic with { Whys = 1 }, FollowOnAnswer.Why);
            Is("pourquoi ?", topic with { Whys = 2 }, FollowOnAnswer.WhyAgain);
        }
        // Named, it has to be about someone in that answer.
        Is("pourquoi Luca ?", opinion, FollowOnAnswer.Why);
        Is("pourquoi Luca ?", blame, FollowOnAnswer.Why);
        Is("pourquoi <@2> ?", blame, FollowOnAnswer.Why);
        Is("pourquoi moi ?", new AnswerTopic(AnswerTopicKind.Blame, "<@1>"), FollowOnAnswer.Why);
        Is("pourquoi pas LoL ?", prefer, FollowOnAnswer.Why);
        Is("pourquoi pas Luca ?", sides, FollowOnAnswer.Why);
        No("pourquoi Sandra ?", blame);
        No("pourquoi pas Valo ?", prefer);
        No("pourquoi Luca ?", AnswerTopic.Other);

        // « moi » is kept as its asker: someone else's « et moi ? » is not the same person.
        if (AnswerTopic.Side("moi", Asker) != "<@1>" || AnswerTopic.Side("Moi-même", Asker) != "<@1>" || AnswerTopic.Side("Luca", Asker) != "Luca"
            || AnswerTopic.Side("toi", Asker) != "toi") Fail("AnswerTopic.Side doesn't pin « moi » to the asker");
        if (Next("et moi ?", new AnswerTopic(AnswerTopicKind.Sides, "<@1>", "<@2>"), asker: Sandra) is not { Answer: FollowOnAnswer.Sides, B: "<@3>" })
            Fail("« et moi ? » from someone else isn't them");
    }

    private static void Listens()
    {
        var listen = new ChatListening();
        var topic = new AnswerTopic(AnswerTopicKind.Opinion, "Luca");
        if (listen.About(1, 2, Now) != (null, false)) Fail("a topic for someone she never answered");
        listen.Answered(1, 2, Now, topic);
        if (listen.About(1, 2, Now.AddSeconds(30)) != (topic, true)) Fail("the topic is lost within the window");
        if (listen.About(1, 3, Now).Topic is not null || listen.About(4, 2, Now).Topic is not null) Fail("the topic leaks to another person or channel");
        if (listen.About(1, 2, Now + ChatListening.Window + TimeSpan.FromSeconds(1)).Topic is not null) Fail("the topic outlives the window");
        // Their own next message changes nothing; someone else's makes « pourquoi ? » ambiguous.
        listen.Heard(1, 2);
        if (!listen.About(1, 2, Now).Alone) Fail("their own message counts as someone else's");
        listen.Heard(5, 3);
        if (!listen.About(1, 2, Now).Alone) Fail("a message in another channel comes between them");
        listen.Heard(1, 3);
        if (listen.About(1, 2, Now) != (topic, false)) Fail("someone else spoke and she still thinks they are alone");
        // Answered again: alone again, and an answer about nothing forgets the topic.
        listen.Answered(1, 2, Now);
        if (listen.About(1, 2, Now) != (null, true)) Fail("an answer about nothing keeps the old topic");
        // « @SYNCS et moi ? » from someone she hasn't answered: her last answer there. Someone she has: theirs, even none.
        var other = new AnswerTopic(AnswerTopicKind.YesNo);
        if (listen.Nearest(1, 9, Now) is not null) Fail("a topic where her last answer had none");
        listen.Answered(1, 3, Now.AddSeconds(5), topic);
        listen.Answered(1, 4, Now.AddSeconds(10), other);
        if (listen.Nearest(1, 9, Now.AddSeconds(20)) != other) Fail("a newcomer doesn't get her last answer's topic");
        if (listen.Nearest(1, 3, Now.AddSeconds(20)) != topic) Fail("their own topic loses to a newer one of someone else's");
        if (listen.Nearest(1, 2, Now.AddSeconds(20)) is not null) Fail("an answer about nothing, to them, gives way to someone else's");
        if (listen.Nearest(6, 9, Now.AddSeconds(20)) is not null) Fail("a topic from another channel");
        if (listen.Nearest(1, 9, Now.AddSeconds(90)) is not null) Fail("a newcomer gets a topic past the window");
        // Tagging someone without naming her: about them, or said to them?
        foreach (var (text, aboutThem) in new[]
        {
            ("et <@2> ?", true), ("et <@!2> ?", true), ("pourquoi <@2> ?", true), ("et <@2> alors ?", true), ("et <@2> il vient ?", true),
            ("et toi <@2> ?", false), ("et la pizza <@2> ?", false), ("et moi <@2> ?", false), ("et samedi <@2> ?", false), ("pourquoi <@2> et <@3> ?", true),
        })
            if (Heard(text) is not { } ask || ask.Names(text.Contains("<@3>") ? [2UL, 3UL] : [2UL]) != aboutThem) Fail($"« {text} » is {(aboutThem ? "about" : "said to")} the one tagged: {Heard(text)}");
        // Listening itself is unchanged.
        if (listen.Take(1, 2, Now) != (false, true)) Fail("the topic changed how she listens");
    }

    private static void Sessions()
    {
        // Friday 25 December: tonight, Saturday, Saturday of the week after.
        DateTimeOffset At(int day, int hour) => new(2026, 12, day, hour, 0, 0, TimeSpan.Zero);
        var sessions = new[] { (Id: 7, At: At(25, 20)), (Id: 8, At: At(26, 20)), (Id: 9, At: new DateTimeOffset(2027, 1, 2, 20, 0, 0, TimeSpan.Zero)) };
        foreach (var (when, from, expected) in new (string, int, int?)[]
        {
            ("samedi", 7, 8), ("demain", 7, 8), ("ce soir", 8, 7), ("dimanche", 7, null), ("la suivante", 7, 8), ("la suivante", 8, 9), ("la suivante", 9, null),
            ("celle d'après", 7, 8), ("après", 7, 8), ("ensuite", 8, 9), ("ce week-end", 7, 8), ("le 2 janvier", 7, 9), ("la prochaine", 7, 8),
            ("la semaine prochaine", 7, 9), ("la d'après", 7, 8), ("la prochaine fois", 7, 8),
        })
            if (FollowOn.SessionAt(sessions, from, when, Now) is var got && got != expected)
                Fail($"SessionAt(« {when} » from {from}) = {got}, expected {expected}");
        // The one she spoke of is over or gone: the first one left is the next.
        if (FollowOn.SessionAt(sessions, 3, "la suivante", Now) != 7) Fail("a session gone since leaves nothing after it");
        if (FollowOn.SessionAt([], 7, "samedi", Now) is not null) Fail("a session found in an empty schedule");
    }

    private static void Words()
    {
        // Why she likes it or not follows /rate's own verdict.
        foreach (var (subject, expected) in new[]
        {
            ("toi", RateFeeling.Herself), ("syncs", RateFeeling.Herself), ("Papa", RateFeeling.Liked), ("Quokka", RateFeeling.Disliked), ("diable", RateFeeling.Disliked),
            ("Minecraft", RateFeeling.Liked), ("orage", RateFeeling.Solemn), ("coupure de courant", RateFeeling.Solemn), ("reboot", RateFeeling.Solemn),
            ("retard", RateFeeling.Disliked), ("wall-e", RateFeeling.Liked), ("mitraillette", RateFeeling.Disliked),
        })
            if (Verdicts.Feeling(subject, Asker, Self) is var got && got != expected) Fail($"Verdicts.Feeling(\"{subject}\") = {got}, expected {expected}");
        // An ordinary thing by its score, the bands her lines use.
        for (var i = 0; i < 300; i++)
        {
            var subject = $"chose {i}";
            var score = Rating.Rate(subject, Asker, Self, 10, 11).Score;
            var expected = score <= 4 ? RateFeeling.Disliked : score <= 6 ? RateFeeling.Meh : RateFeeling.Liked;
            if (Verdicts.Feeling(subject, Asker, Self) != expected) { Fail($"Verdicts.Feeling(\"{subject}\") doesn't follow its {score}/10"); break; }
        }

        // Someone else's numbers, in one piece.
        RecapStats Stats(int? rank = 4, string? plyn = "Pixel", long xp = 500) =>
            new(StatsPeriod.AllTime, xp, 12, rank, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, plyn, TimeSpan.FromDays(12), 0, 1250);
        if (MyStats.Said(Stats(), MyStatsTopic.Level) != "niveau 12, n° 4 du classement") Fail("MyStats.Said level: " + MyStats.Said(Stats(), MyStatsTopic.Level));
        if (MyStats.Said(Stats(), MyStatsTopic.Plynling) != "Pixel (12 jours)") Fail("MyStats.Said Plynling: " + MyStats.Said(Stats(), MyStatsTopic.Plynling));
        if (MyStats.Said(Stats(plyn: null), MyStatsTopic.Plynling) is not null || MyStats.Said(Stats(xp: 0), MyStatsTopic.Level) is not null)
            Fail("MyStats.Said says something when there is nothing to say");

        // Every pool: formats, tagged but the solemn one, no hole left, and nothing that genders anyone.
        foreach (var field in new[]
        {
            "WhyLines", "OwnerWhyLines", "WhyAgainLines", "WhyOpinionLines", "WhyChosenLines", "WhyShipLines", "WhyYesNoLines", "WhyBlameLines", "BlameAlsoLines",
            "TheirStatsLines", "TheirStatsEmptyLines", "SessionOtherLines", "SessionNoOtherLines", "SessionRosterLines", "SessionRosterYouLines", "FollowOnWhoLines",
        })
        foreach (var (name, lines) in Pools(field))
        {
            if (lines.Length < 3 || lines.Distinct().Count() != lines.Length) Fail($"{name}: too few or duplicate lines");
            foreach (var line in lines)
            {
                var said = string.Format(line, "Nom", "lundi", "« X »", "« Y »");
                var tagged = Sticker.Strip(said) != said;
                if (tagged == name.EndsWith("[Solemn]")) Fail($"{name}: {(tagged ? "tagged" : "untagged")}: {line}");
                if (said.Contains('{') || said.Contains("« «") || said.Contains('✨')) Fail($"{name}: {said}");
            }
        }
        // The lines that must name what they are about, and the ones whose pick gives them nothing to name.
        foreach (var field in new[] { "WhyChosenLines", "BlameAlsoLines", "TheirStatsLines", "TheirStatsEmptyLines", "SessionOtherLines", "SessionRosterLines" })
        foreach (var (name, lines) in Pools(field))
            foreach (var line in lines)
                if (!line.Contains("{2}")) Fail($"{name}: never says who or what: {line}");
        foreach (var field in new[] { "WhyLines", "OwnerWhyLines", "WhyAgainLines", "WhyYesNoLines", "WhyShipLines", "SessionNoOtherLines" })
        foreach (var (name, lines) in Pools(field))
            foreach (var line in lines)
                if (line.Contains("{2}") || line.Contains("{3}")) Fail($"{name}: a hole nothing fills: {line}");
        Covers("WhyOpinionLines", typeof(RateFeeling));
        Covers("TheirStatsLines", typeof(MyStatsTopic));
        Covers("SessionRosterLines", typeof(RollCall));
        Covers("SessionRosterYouLines", typeof(RollCall));
    }
}
