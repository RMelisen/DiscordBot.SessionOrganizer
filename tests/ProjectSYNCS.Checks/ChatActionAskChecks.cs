using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using static Check;

// 81. More asked in chat: taking back her last action, /daily, /pay, an /arcade game, a vote on an
// open poll (PollPick), a /when poll, the leaderboard's top (ChatActions), and the intents and topics
// they make.
public static class ChatActionAskChecks
{
    public static async Task Run()
    {
        var before = Failures;
        var now = AppTime.AtWallClock(new DateTime(2026, 11, 17, 15, 0, 0)); // a Tuesday afternoon
        DateTimeOffset Paris(int month, int day, int hour, int minute = 0) =>
            AppTime.AtWallClock(new DateTime(2026, month, day, hour, minute, 0));

        // ChatActions.Read: the new kinds, or nothing.
        foreach (var (text, expected) in new (string, string?)[]
        {
            ("syncs annule ça", "Undo"),
            ("annule", "Undo"),
            ("non annule stp", "Undo"),
            ("syncs reviens en arrière", "Undo"),
            ("c'est pas ce que je voulais", "Undo"),
            ("oups annule ce que tu viens de faire", "Undo"),
            ("ctrl z", "Undo"),
            ("syncs mon daily", "Daily"),
            ("daily stp", "Daily"),
            ("syncs donne-moi mon daily", "Daily"),
            ("je récupère mes cailloux du jour", "Daily"),
            ("syncs tu peux me donner ma récompense du jour ?", "Daily"),
            ("syncs donne 50 cailloux à <@123>", "Pay"),
            ("syncs file 100 cailloux à Luca", "Pay"),
            ("syncs paie <@123> 40", "Pay"),
            ("syncs tu peux envoyer 30 cailloux à Léa de ma part ?", "Pay"),
            ("syncs paie 50 à Luca", "Pay"),
            ("syncs je te défie au morpion", "Challenge"),
            ("syncs je défie <@123> au puissance 4 pour 50", "Challenge"),
            ("syncs lance un morpion contre Luca", "Challenge"),
            ("syncs lance un qui a dit ça", "Challenge"),
            ("syncs duel contre <@5> pour 100 cailloux", "Challenge"),
            ("syncs tu veux jouer au morpion ?", "Challenge"),
            ("syncs on se fait un puissance 4 ?", "Challenge"),
            ("syncs trouve un créneau pour un valo ce week-end", "FindSlot"),
            ("syncs tu peux nous trouver une date pour le film ?", "FindSlot"),
            ("syncs lance un sondage de dates", "FindSlot"),
            ("syncs je vote pizza", "Vote"),
            ("syncs vote LoL pour moi", "Vote"),
            ("syncs mon vote c'est samedi", "Vote"),
            // Said in passing, or not one of these.
            ("annule la réunion", null),
            ("annule ça demain", null),
            ("j'ai pris mon daily", null),
            ("le daily c'est quoi ?", null),
            ("syncs donne-moi 50 cailloux", null),
            ("je donne 50 cailloux à Luca", null),
            ("syncs envoie 2 messages à Luca", null),
            ("syncs donne 50 à Luca", null),
            ("on se fait un morpion ?", null),
            ("qui a dit ça ?", null),
            ("je défie quiconque de trouver mieux", null),
            ("on cherche une date pour le resto", null),
            ("je vote pizza", null),
            ("je vote non", null),
            ("syncs je vote pour toi", null),
            ("vote pour moi", null),
            // From the second probe: more ways to ask, and what they must leave alone.
            ("syncs laisse tomber annule", "Undo"), ("syncs non non annule tout", "Undo"), ("syncs je me suis trompé annule", "Undo"),
            ("syncs nan annule c'était une erreur", "Undo"), ("syncs non annule tout ce que t'as fait", "Undo"),
            ("syncs ma récompense du jour", "Daily"), ("syncs mes cailloux du jour", "Daily"), ("syncs fais mon daily", "Daily"),
            ("syncs claim daily", "Daily"), ("syncs daily ?", "Daily"),
            ("syncs paie Luca 50", "Pay"), ("syncs rembourse Luca 40", "Pay"), ("syncs file-lui 50", "Pay"),
            ("syncs donne 50 à <@123>", "Pay"), ("syncs vire 100 cailloux à Luca", "Pay"),
            ("syncs fais un virement de 50 cailloux à Luca", "Pay"), ("syncs je veux donner 50 cailloux à Luca", "Pay"),
            ("syncs duel !", "Challenge"), ("syncs morpion ?", "Challenge"), ("syncs chifoumi ?", "Challenge"),
            ("syncs un petit qui a dit ça ?", "Challenge"), ("syncs joue avec moi au morpion", "Challenge"),
            ("syncs partie de morpion ?", "Challenge"),
            ("syncs lance un when", "FindSlot"), ("syncs fais un /when pour le resto", "FindSlot"),
            ("syncs retire mon vote", "Vote"), ("syncs annule mon vote pour pizza", "Vote"), ("syncs je vote plus pour samedi", "Vote"),
            ("syncs annule mon inscription", "Decline"),
            ("syncs qui a dit ça ?", null), ("syncs comment on joue au puissance 4 ?", null), ("syncs duel", null),
            ("syncs c'était un beau duel !", null), ("syncs je vais donner 50 cailloux à Luca", null),
            ("syncs je voudrais donner mon avis", null), ("syncs paie ta tournée", null), ("syncs paie Luca", null),
            ("syncs donne-lui 2 minutes", null), ("syncs file-lui le lien", null), ("syncs vire Luca", null),
            ("syncs fais ton daily", null), ("syncs je vote toujours pareil", null), ("syncs laisse tomber", null),
        })
        {
            var got = ChatActions.Read(text)?.Kind.ToString();
            if (got != expected) Fail($"ChatActions.Read(« {text} ») = {got ?? "null"}, expected {expected ?? "null"}");
        }

        // ReadPay: how much, and to whom.
        foreach (var (text, amount, tag, name, toReplied) in new (string, long, ulong?, string, bool)[]
        {
            ("syncs donne 50 cailloux à <@123>", 50, 123, "", false),
            ("<@999> donne 50 cailloux à <@123>", 50, 123, "", false),
            ("syncs file 100 cailloux à Luca", 100, null, "luca", false),
            ("syncs paie <@123> 40", 40, 123, "", false),
            ("syncs tu peux envoyer 30 cailloux à Léa de ma part ?", 30, null, "lea", false),
            ("syncs file-lui 20 cailloux", 20, null, "", true),
            ("syncs tu peux lui donner 25 cailloux ?", 25, null, "", true),
            ("syncs paie Luca 50", 50, null, "luca", false),
            ("syncs file-lui 50", 50, null, "", true),
            ("syncs donne 50 à <@123>", 50, 123, "", false),
            ("syncs fais un virement de 50 cailloux à Léa", 50, null, "lea", false),
        })
        {
            var got = ChatActions.ReadPay(text);
            if (got is null || got.Amount != amount || got.TargetTag != tag || got.TargetName != name || got.ToReplied != toReplied)
                Fail($"ReadPay(« {text} ») = {got}, expected {amount} to {tag?.ToString() ?? name}{(toReplied ? " (replied)" : "")}");
        }

        // ReadChallenge: the game, who, the stake.
        foreach (var (text, game, tag, name, her, stake) in new (string, ChallengeGame, ulong?, string, bool, int)[]
        {
            ("syncs je te défie au morpion", ChallengeGame.TicTacToe, null, "", true, 0),
            ("syncs je défie <@123> au puissance 4 pour 50", ChallengeGame.Connect4, 123, "", false, 50),
            ("syncs lance un morpion contre Luca pour 20", ChallengeGame.TicTacToe, null, "luca", false, 20),
            ("syncs lance un qui a dit ça", ChallengeGame.Quote, null, "", false, 0),
            ("syncs duel contre <@5> pour 100 cailloux", ChallengeGame.Duel, 5, "", false, 100),
            ("syncs joue au morpion avec moi", ChallengeGame.TicTacToe, null, "", true, 0),
            ("syncs lance un pierre feuille ciseaux", ChallengeGame.Duel, null, "", true, 0),
            ("syncs je défie Léa au morpion à 21h", ChallengeGame.TicTacToe, null, "lea", false, 0),
            ("syncs morpion ?", ChallengeGame.TicTacToe, null, "", true, 0),
            ("syncs un duel ?", ChallengeGame.Duel, null, "", true, 0),
        })
        {
            var got = ChatActions.ReadChallenge(text);
            if (got is null || got.Game != game || got.TargetTag != tag || got.TargetName != name || got.AgainstHer != her || got.Stake != stake)
                Fail($"ReadChallenge(« {text} ») = {got}, expected {game} vs {(her ? "her" : tag?.ToString() ?? name)} for {stake}");
        }

        // ReadVote and ReadCardVote: what they vote for.
        foreach (var (text, card, expected) in new (string, bool, string?)[]
        {
            ("syncs je vote pizza", false, "pizza"),
            ("syncs vote LoL pour moi", false, "lol"),
            ("syncs mon vote c'est samedi", false, "samedi"),
            ("je vote pizza", false, null),
            ("syncs je vote pour toi", false, null),
            ("samedi pour moi", true, "samedi"),
            ("je vote pizza", true, "pizza"),
            ("moi c'est Valo", true, "valo"),
            ("plutôt dimanche", true, "dimanche"),
            ("mdr", true, null),
            ("je vote pas", true, null),
            ("pizza", true, null),
            ("pour moi c'est samedi", true, "samedi"), ("moi samedi", true, "samedi"), ("ok pour samedi", true, "samedi"),
            ("vote pizza pour moi", true, "pizza"),
            ("c'est pas pour moi", true, null), ("trop tard pour moi", true, null), ("c'est mort pour moi", true, null),
            ("je prends le temps", true, null), ("je prends ma douche", true, null), ("je prends note", true, null),
            ("plutôt mourir", true, null), ("je vote plus", true, null),
        })

        {
            var got = card ? ChatActions.ReadCardVote(text) : ChatActions.ReadVote(text);
            if (got != expected) Fail($"{(card ? "ReadCardVote" : "ReadVote")}(« {text} ») = {got ?? "null"}, expected {expected ?? "null"}");
        }

        // ReadUnvote: what to take back, empty for all.
        foreach (var (text, expected) in new (string, string?)[]
        {
            ("syncs retire mon vote", ""), ("syncs annule mon vote pour pizza", "pizza"), ("syncs je vote plus pour samedi", "samedi"),
            ("syncs tu peux enlever mon vote ?", ""), ("syncs je retire mon vote", ""), ("je vote pizza", null),
            ("syncs retire ça", null),
        })
        {
            var got = ChatActions.ReadUnvote(text);
            if (got != expected) Fail($"ReadUnvote(« {text} ») = {got ?? "null"}, expected {expected ?? "null"}");
        }

        // PollPick: the options a vote names, in one poll.
        var food = new PollPick.Candidate(1, false, new PollPick.Option[] { new(1, "Pizza 4 fromages", null), new(2, "Sushi", null), new(3, "Burger", null) });
        var games = new PollPick.Candidate(2, false, new PollPick.Option[] { new(5, "Valorant", null), new(6, "LoL", null) });
        var dates = new PollPick.Candidate(3, true, new PollPick.Option[]
        {
            new(10, "", Paris(11, 20, 21)), new(11, "", Paris(11, 21, 21)), new(12, "", Paris(11, 22, 18)),
        });
        var pizzaToo = new PollPick.Candidate(4, false, new PollPick.Option[] { new(20, "Pizza", null), new(21, "Kebab", null) });
        foreach (var (said, polls, expected) in new (string, PollPick.Candidate[], string)[]
        {
            ("pizza", [food, games, dates], "1:1"),
            ("sushi et burger", [food, games, dates], "1:2,3"),
            ("valo", [food, games, dates], "2:5"),
            ("samedi", [food, games, dates], "3:11"),
            ("dimanche 18h", [food, games, dates], "3:12"),
            ("vendredi et samedi", [food, games, dates], "3:10,11"),
            ("lundi", [food, games, dates], ""),
            ("tacos", [food, games, dates], ""),
            ("pizza", [food, pizzaToo], "1:1|4:20"),
        })
        {
            var got = string.Join('|', PollPick.Find(said, polls, now).Select(m => $"{m.PollId}:{string.Join(',', m.OptionIds)}"));
            if (got != expected) Fail($"PollPick.Find(« {said} ») = {got}, expected {expected}");
        }

        // ReadSlots: the title and the slots, at Paris wall-clock.
        foreach (var (text, title, slots) in new (string, string, DateTimeOffset[])[]
        {
            ("syncs trouve un créneau pour un valo ce week-end", "Valo", [Paris(11, 20, 21), Paris(11, 21, 21), Paris(11, 22, 21)]),
            ("syncs trouve une date pour le film : vendredi 20h ou samedi 21h", "Film", [Paris(11, 20, 20), Paris(11, 21, 21)]),
            ("syncs trouve un créneau pour jouer samedi ou dimanche à 18h", ChatActions.DefaultSlotTitle, [Paris(11, 21, 18), Paris(11, 22, 18)]),
            ("syncs trouve un créneau cette semaine", ChatActions.DefaultSlotTitle,
                [Paris(11, 17, 21), Paris(11, 18, 21), Paris(11, 19, 21), Paris(11, 20, 21), Paris(11, 21, 21), Paris(11, 22, 21)]),
            ("syncs trouve un créneau la semaine prochaine vers 20h", ChatActions.DefaultSlotTitle,
                Enumerable.Range(23, 7).Select(d => Paris(11, d, 20)).ToArray()),
            ("syncs trouve une date pour l'escape game", "Escape game", Enumerable.Range(17, 7).Select(d => Paris(11, d, 21)).ToArray()),
            ("syncs trouve une date pour jouer à Valo ce week-end", "Valo", [Paris(11, 20, 21), Paris(11, 21, 21), Paris(11, 22, 21)]),
            ("syncs trouve une date pour se faire un film ce week-end", "Film", [Paris(11, 20, 21), Paris(11, 21, 21), Paris(11, 22, 21)]),
        })
        {
            var got = ChatActions.ReadSlots(text, now);
            if (got.Title != title) Fail($"ReadSlots(« {text} ») title = {got.Title}, expected {title}");
            var gotSlots = string.Join(", ", got.Slots.Select(s => AppTime.ToZoned(s).ToString("ddd dd HH:mm")));
            var wanted = string.Join(", ", slots.Select(s => AppTime.ToZoned(s).ToString("ddd dd HH:mm")));
            if (gotSlots != wanted) Fail($"ReadSlots(« {text} ») = {gotSlots}, expected {wanted}");
        }

        // ReadTop: the ranking and period asked.
        foreach (var (text, expected) in new (string, string?)[]
        {
            ("syncs qui est premier ?", "Xp AllTime"),
            ("syncs c'est qui le premier du classement ?", "Xp AllTime"),
            ("syncs qui a le plus d'xp ?", "Xp AllTime"),
            ("syncs qui est le plus actif cette semaine ?", "Xp Week"),
            ("syncs qui traîne le plus en vocal ce mois ?", "Voice Month"),
            ("syncs le top 3 ?", "Xp AllTime"),
            ("syncs montre-moi le classement", "Xp AllTime"),
            ("syncs je suis où au classement ?", null),
            ("syncs qui est premier à la course ?", null),
            ("syncs qui est premier au quiz ?", null),
            ("le classement c'est n'importe quoi", null),
            ("syncs qui est le premier à avoir fini le boss hier soir ?", null),
            ("syncs qui a passé le plus de temps en vocal ?", "Voice AllTime"), ("syncs qui a le plus haut niveau ?", "Xp AllTime"),
            ("syncs top 3 du mois ?", "Xp Month"), ("syncs qui est le n°1 ?", "Xp AllTime"), ("syncs qui mène ?", "Xp AllTime"),
            ("syncs qui est premier en vocal ce mois-ci ?", "Voice Month"), ("syncs qui est le meilleur ici ?", "Xp AllTime"),
            ("syncs qui est le premier arrivé ?", null), ("syncs qui est le premier président ?", null),
            ("syncs qui est le meilleur bot ?", null), ("syncs qui est premier sur valo ?", null), ("syncs qui mène la danse ?", null),
        })
        {
            var got = ChatActions.ReadTop(text) is { } t ? $"{t.View} {t.Period}" : null;
            if (got != expected) Fail($"ReadTop(« {text} ») = {got ?? "null"}, expected {expected ?? "null"}");
        }

        // The intents and topics they make.
        foreach (var (text, intent, topic) in new (string, string, string?)[]
        {
            ("syncs annule ça", "Request", "Undo"),
            ("syncs mon daily", "Request", "Daily"),
            ("syncs je vote pizza", "Request", "Vote"),
            ("syncs trouve un créneau pour un valo ce week-end", "Request", "Slots"),
            ("syncs lance un sondage de dates", "Request", "Slots"),
            ("syncs donne 50 cailloux à <@123>", "Request", "Pay"),
            ("syncs je te défie au morpion", "Request", "Arcade"),
            ("syncs lance un qui a dit ça", "Request", "Arcade"),
            ("syncs qui est premier ?", "MyStats", null),
            ("syncs qui a le plus d'xp ?", "MyStats", null),
        })
        {
            var gotIntent = readIntent.Invoke(null, new object[] { text })!.ToString();
            if (gotIntent != intent) Fail($"ReadIntent(« {text} ») = {gotIntent}, expected {intent}");
            if (topic is null) continue;
            var gotTopic = readTopic.Invoke(null, new object[] { text })?.ToString();
            if (gotTopic != topic) Fail($"ReadRequestTopic(« {text} ») = {gotTopic}, expected {topic}");
        }

        // Every pool they use, with its placeholders.
        foreach (var (pool, needs, forbids) in new (string, string[], string[])[]
        {
            ("UndoneLines", [], ["{0}"]), ("NothingToUndoLines", [], ["{0}"]), ("NoOpenVoteLines", [], ["{0}"]),
            ("VoteNoMatchLines", ["{0}"], ["{1}"]), ("VoteWhichLines", [], ["{0}"]), ("VoteAlreadyLines", [], ["{0}"]),
            ("VoteCastLines", ["{0}", "{1}"], ["{2}"]), ("SlotsOfferLines", ["{0}"], ["{1}"]), ("SlotsWhenLines", [], ["{0}"]),
            ("PayOfferLines", ["{0}", "{1}", "{2}", "{3}"], ["{4}"]), ("ChallengeOfferLines", ["{0}"], ["{1}"]),
            ("ChallengeHerOfferLines", ["{0}"], ["{1}"]), ("QuoteOfferLines", [], ["{0}"]),
            ("TopLines", ["{2}", "{3}"], ["{4}"]), ("TopEmptyLines", [], ["{2}"]),
            ("UnvoteLines", ["{0}", "{1}"], ["{2}"]), ("NoVoteToRemoveLines", [], ["{0}"]),
        })
            foreach (var l in (string[])Field(pool))
            {
                if (needs.Any(n => !l.Contains(n)) || forbids.Any(l.Contains)) Fail($"{pool}: placeholders wrong: {l}");
                if (l.Contains('·')) Fail($"{pool}: gendered with « · »: {l}");
            }
        await UndoAsync(now);
        Offers();
        Console.WriteLine($"chat asks (undo, daily, pay, games, votes, slots, top): {Failures - before} failure(s)");
    }

    // ChatOffers: the button under what she offers. Its asker opens it, one click takes it, and what failed leaves it there.
    private static void Offers()
    {
        const ulong Luca = 1;
        const string Command = "`/vote create`";
        var offers = new ChatOffers(new ResponsePicker());
        var id = offers.Add(new ChatOffer(Luca, "Valorant", null, Array.Empty<string>())).ToString();

        if (offers.Open(id, Luca, Command, out var opened) is not null || opened?.Title != "Valorant") Fail("ChatOffers: its asker can't open it");
        if (offers.Open(id, Luca + 1, Command, out _) is null || offers.Take(id, Luca + 1, Command, out _) is null) Fail("ChatOffers: anyone can click");
        foreach (var gone in new[] { "999", "abc" })
            if (offers.Open(gone, Luca, Command, out _)?.Contains(Command) != true) Fail($"ChatOffers: offer {gone} is gone, and the command isn't named");

        if (offers.Take(id, Luca, Command, out var taken) is not null || taken?.Title != "Valorant") Fail("ChatOffers: its asker can't take it");
        // A double click: the second hears that it's done, not that the offer expired.
        if (offers.Take(id, Luca, Command, out _)?.Contains("déjà") != true) Fail("ChatOffers: taken twice, or said to have expired");
        if (taken is not null) offers.PutBack(taken);
        if (offers.Take(id, Luca, Command, out _) is not null) Fail("ChatOffers: an offer put back is lost");
    }

    // ChatUndo: what is taken back, once, and what stays when undoing it fails.
    private static async Task UndoAsync(DateTimeOffset now)
    {
        const ulong Luca = 1, HerAnswer = 77;
        static Task<int> Done(UndoEntry _) => Task.FromResult(1);
        ChatUndo Recorded()
        {
            var undo = new ChatUndo();
            undo.Record(Luca, new UndoRemindersSet(now, HerAnswer, new[] { 5 }));
            return undo;
        }

        var once = Recorded();
        if (await once.TakeBackAsync(Luca, null, now, Done) is null) Fail("ChatUndo: a fresh action is not taken back");
        if (await once.TakeBackAsync(Luca, null, now, Done) is not null) Fail("ChatUndo: an action is taken back twice");
        if (await Recorded().TakeBackAsync(Luca, 78, now, Done) is not null) Fail("ChatUndo: taken back under another of her messages");
        if (await Recorded().TakeBackAsync(Luca, null, now + ChatUndo.Window + TimeSpan.FromSeconds(1), Done) is not null)
            Fail("ChatUndo: taken back past the window");

        // The database was busy: the action is still there for the next « annule ».
        var failed = Recorded();
        var threw = false;
        try { await failed.TakeBackAsync<int>(Luca, null, now, _ => throw new InvalidOperationException("busy")); }
        catch (InvalidOperationException) { threw = true; }
        if (!threw) Fail("ChatUndo: a failed undo is swallowed");
        if (await failed.TakeBackAsync(Luca, null, now, Done) is null) Fail("ChatUndo: a failed undo loses the action");
    }
}
