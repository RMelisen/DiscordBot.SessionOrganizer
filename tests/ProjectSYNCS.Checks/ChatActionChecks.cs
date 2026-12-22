using ProjectSYNCS.Helpers;
using static Check;

// 80. Acting on what exists, asked in chat: session answers, their reminders, a session they organise
// (ChatActions, SessionPick), a giveaway read, a snooze under her reminder (ReminderSnooze), a pick
// among several (ChoiceList), and the intents and topics they make.
public static class ChatActionChecks
{
    public static void Run()
    {
        var now = AppTime.AtWallClock(new DateTime(2026, 11, 17, 15, 0, 0)); // a Tuesday afternoon
        DateTimeOffset Paris(int month, int day, int hour, int minute = 0) => AppTime.AtWallClock(new DateTime(2026, month, day, hour, minute, 0));

        // ChatActions.Read: the kind, or nothing.
        foreach (var (text, expected) in new (string, string?)[]
        {
            ("syncs inscris-moi à la session de samedi", "Join"),
            ("inscris moi stp", "Join"),
            ("Syncs, compte sur moi pour samedi", "Join"),
            ("syncs je viens ce soir", "Join"),
            ("syncs je serai là samedi", "Join"),
            ("syncs ajoute-moi à la session de vendredi", "Join"),
            ("syncs je participe à la soirée valo", "Join"),
            ("syncs mets-moi en peut-être pour samedi", "Maybe"),
            ("syncs je viendrai peut-être samedi", "Maybe"),
            ("syncs je sais pas si je viens ce soir", "Maybe"),
            ("syncs désinscris-moi", "Decline"),
            ("syncs retire-moi de la session de samedi", "Decline"),
            ("syncs je viens pas ce soir", "Decline"),
            ("syncs je pourrai pas venir samedi", "Decline"),
            ("syncs je serai pas là samedi", "Decline"),
            ("compte pas sur moi ce soir syncs", "Decline"),
            ("syncs mes rappels ?", "ListReminders"),
            ("syncs montre-moi mes rappels", "ListReminders"),
            ("syncs c'est quoi mes rappels ?", "ListReminders"),
            ("syncs j'ai quoi comme rappels ?", "ListReminders"),
            ("syncs annule mon rappel", "CancelReminder"),
            ("syncs supprime mon dernier rappel", "CancelReminder"),
            ("syncs annule tous mes rappels", "CancelReminder"),
            ("syncs annule mon rappel pour le pain", "CancelReminder"),
            ("syncs décale mon rappel à 19h", "MoveReminder"),
            ("syncs repousse mon rappel de 10 min", "MoveReminder"),
            ("syncs décale la session de samedi à 22h", "MoveSession"),
            ("syncs repousse la soirée d'une heure", "MoveSession"),
            ("syncs annule la session de ce soir", "CancelSession"),
            ("syncs annule ma session", "CancelSession"),
            // Nothing to act on: statements with no session named, questions, other verbs.
            ("je viens", null),
            ("je viens de manger", null),
            ("je viens de finir ma partie ce soir", null),
            ("je viens samedi ou pas ?", null),
            ("tu viens ce soir ?", null),
            ("je suis pas là ce soir", null),
            ("je suis chaud", null),
            ("rappelle-moi de manger à 18h", null),
            ("annule la réunion", null),
            ("mes parents rappellent", null),
            // December 2026 refinements: more ways to ask.
            ("syncs tu peux m'inscrire à la session de samedi ?", "Join"),
            ("syncs je m'inscris pour samedi", "Join"),
            ("syncs je serai de la partie samedi", "Join"),
            ("syncs je suis dispo samedi", "Join"),
            ("syncs compte sur moi samedi", "Join"),
            ("syncs ajoute-moi au valo", "Join"),
            ("syncs je viens au valo", "Join"),
            ("syncs je viens pas au valo", "Decline"),
            ("syncs retire-moi du valo", "Decline"),
            ("syncs je peux pas ce soir", "Decline"),
            ("syncs je me désinscris", "Decline"),
            ("syncs tu peux me désinscrire ?", "Decline"),
            ("syncs je passe mon tour ce soir", "Decline"),
            ("syncs t'as des rappels pour moi ?", "ListReminders"),
            ("syncs quels rappels j'ai ?", "ListReminders"),
            ("syncs combien de rappels j'ai ?", "ListReminders"),
            ("syncs laisse tomber mon rappel", "CancelReminder"),
            ("syncs plus besoin du rappel", "CancelReminder"),
            ("syncs tu peux annuler mon rappel ?", "CancelReminder"),
            ("syncs change l'heure de mon rappel à 19h", "MoveReminder"),
            ("syncs décale le valo de samedi à 22h", "MoveSession"),
            ("syncs tu peux décaler la session à 22h ?", "MoveSession"),
            ("syncs, décaler la session de samedi à 22h stp", "MoveSession"),
            ("syncs annule le valo de ce soir", "CancelSession"),
            ("syncs quiz !", "Quiz"),
            ("syncs une question de quiz ?", "Quiz"),
            ("syncs on peut avoir un quiz ?", "Quiz"),
            ("syncs pose-nous une question de quiz", "Quiz"),
            ("syncs c'est l'heure du quiz", "Quiz"),
            // Not about a session, or not said to her: news, not an ask.
            ("si vous voulez on peut décaler la session à dimanche, moi ça me va", null),
            ("je vais annuler mon rappel", null),
            ("syncs repousse le sondage à demain", null),
            ("syncs annule le valo", null),
            ("syncs annule ma commande de samedi", null),
            ("syncs je viens pour toi", null),
            ("comment faire un quiz ?", null),
            ("le quiz de tout à l'heure était dur", null),
            ("sors-moi de là", null),
            ("compte sur moi pour le gâteau", null),
            ("je viens ce soir", null),
            ("je viens pas ce soir", null),
            ("ajoute-moi sur steam", null),
            ("mets-moi en peut-être", null),
            ("syncs mets-moi dans la session de samedi", "Join"),
            ("tu préfères quel jeu, Minecraft ou Fortnite ?", null),
        })
        {
            var got = ChatActions.Read(text)?.Kind.ToString();
            if (got != expected) Fail($"ChatActions.Read(« {text} ») = {got ?? "null"}, expected {expected ?? "null"}");
        }
        foreach (var (text, byTitle) in new (string, bool)[]
        {
            ("syncs ajoute-moi au valo", true), ("syncs je viens au valo", true), ("syncs décale le valo de samedi à 22h", true),
            ("syncs annule le valo de ce soir", true), ("syncs inscris-moi", false), ("syncs inscris-moi samedi", false),
            ("syncs je viens ce soir", false), ("syncs décale la session à 22h", false),
        })
            if (ChatActions.Read(text) is not { } read || read.ByTitle != byTitle)
                Fail($"ChatActions.Read(« {text} »).ByTitle = {ChatActions.Read(text)?.ByTitle}, expected {byTitle}");
        if (ChatActions.Read("syncs supprime mon dernier rappel") is not { Last: true })
            Fail("ChatActions.Read(« supprime mon dernier rappel »): Last not read");
        if (ChatActions.Read("syncs annule tous mes rappels") is not { All: true })
            Fail("ChatActions.Read(« annule tous mes rappels »): All not read");
        if (ChatActions.Read("syncs annule mon rappel") is not { All: false, Last: false })
            Fail("ChatActions.Read(« annule mon rappel »): read as all or last");

        // Which reminder.
        var created = now.AddHours(-5);
        var pending = new List<ChatActions.PendingReminder>
        {
            new(1, "acheter du pain", Paris(11, 17, 18), created),
            new(2, "sortir le chien", Paris(11, 17, 20), created.AddHours(1)),
            new(3, "appeler mamie", Paris(11, 18, 9), created.AddHours(2)),
        };
        foreach (var (text, last, expected) in new (string, bool, int?)[]
        {
            ("annule mon rappel pour le pain", false, 1),
            ("annule mon rappel du chien", false, 2),
            ("annule mon dernier rappel", true, 3),
            ("annule mon rappel", false, null),
            ("annule mon rappel pour la voiture", false, null),
            ("annule le rappel de 18h", false, 1),
            ("annule celui de demain", false, 3),
            ("décale le rappel de 20h", false, 2),
        })
        {
            var got = ChatActions.PickReminder(text, pending, last, now);
            if (got != expected) Fail($"PickReminder(« {text} ») = {got?.ToString() ?? "null"}, expected {expected?.ToString() ?? "null"}");
        }
        if (ChatActions.PickReminder("annule mon rappel", pending.Take(1).ToList(), false, now) != 1)
            Fail("PickReminder: the only reminder isn't picked");

        // SessionPick.Match: by day, by title word, the only one.
        var sessions = new List<SessionPick.Candidate>
        {
            new(10, "Valorant", Paris(11, 21, 21)),       // Saturday
            new(11, "Soirée Among Us", Paris(11, 17, 21)), // tonight
            new(12, "Lethal Company", Paris(11, 21, 15)),  // Saturday afternoon
        };
        foreach (var (text, expected) in new (string, int[])[]
        {
            ("inscris-moi à la session de ce soir", new[] { 11 }),
            ("inscris-moi au valo", new[] { 10 }),
            ("inscris-moi à la session de samedi", new[] { 10, 12 }),
            ("inscris-moi au lethal de samedi", new[] { 12 }),
            ("inscris-moi à among us", new[] { 11 }),
            ("inscris-moi à la session de dimanche", Array.Empty<int>()),
            ("inscris-moi", new[] { 10, 11, 12 }),
        })
        {
            var got = SessionPick.Match(text, sessions, now, out _).OrderBy(i => i).ToArray();
            if (!got.SequenceEqual(expected)) Fail($"SessionPick.Match(« {text} ») = [{string.Join(", ", got)}], expected [{string.Join(", ", expected)}]");
        }
        SessionPick.Match("ajoute-moi au valo", sessions, now, out var titled);
        if (!titled) Fail("SessionPick.Match(« au valo »): the title not reported as matched");
        SessionPick.Match("ajoute-moi au groupe de samedi", sessions, now, out titled);
        if (titled) Fail("SessionPick.Match(« au groupe de samedi »): a title reported as matched");
        if (SessionPick.Match("inscris-moi", sessions.Take(1).ToList(), now, out _) is not [10])
            Fail("SessionPick.Match: the only session isn't picked");

        // SessionPick.ReadMove: what names it, and where it goes from Saturday 21:00.
        var saturday = Paris(11, 21, 21);
        foreach (var (text, which, expected) in new (string, string?, DateTimeOffset?)[]
        {
            ("décale la session de samedi à 22h", "décale la session de samedi", Paris(11, 21, 22)),
            ("décale la session de samedi à 22h30 stp", "décale la session de samedi", Paris(11, 21, 22, 30)),
            ("décale la session de samedi à dimanche 20h", "décale la session de samedi", Paris(11, 22, 20)),
            ("repousse la session de 30 min", null, Paris(11, 21, 21, 30)),
            ("avance la session d'une heure", null, Paris(11, 21, 20)),
            ("décale la session de 21h à 23h", "décale la session de 21h", Paris(11, 21, 23)),
            ("décale la session", null, null),
        })
        {
            var got = SessionPick.ReadMove(text, now);
            var at = got?.NewTime(saturday);
            if (at != expected || (which is not null && got?.Which.Trim() != which))
                Fail($"ReadMove(« {text} ») = (« {got?.Which} », {at}), expected (« {which} », {expected})");
        }

        // A giveaway read.
        foreach (var (text, prize, minutes, winners) in new (string, string?, int, int)[]
        {
            ("syncs lance un giveaway : un jeu Steam, pendant 24h, 2 gagnants", "un jeu Steam", 1440, 2),
            ("syncs fais un giveaway pour une clé Steam", "une clé Steam", 60, 1),
            ("syncs lance un tirage au sort pour un Nitro sur une semaine", "un Nitro", 10080, 1),
            ("syncs giveaway de 500 cailloux 30 min 3 gagnants", "500 cailloux", 30, 3),
            ("syncs lance un giveaway avec 3 gagnants pour un jeu", "un jeu", 60, 3),
            ("syncs giveaway 2 jours : un jeu Steam", "un jeu Steam", 2880, 1),
            ("syncs fais un giveaway d'un jeu steam", "un jeu steam", 60, 1),
            ("syncs organise un tirage au sort pour gagner un nitro pendant 2 jours", "un nitro", 2880, 1),
            ("syncs lance un giveaway", null, 0, 0),
        })
        {
            var got = ChatActions.ReadGiveaway(text);
            if (got?.Prize != prize || (got is { } g && (g.Minutes != minutes || g.Winners != winners)))
                Fail($"ReadGiveaway(« {text} ») = {got}, expected ({prize}, {minutes}, {winners})");
        }

        // A snooze under her reminder.
        var reminder = "<@42> C'est l'heure !\n> acheter du pain\n> et du lait\n-# Demandé <t:1700000000:R>";
        if (!ReminderSnooze.IsReminder(reminder)) Fail("ReminderSnooze.IsReminder: her reminder not recognised");
        if (ReminderSnooze.IsReminder("C'est noté.\n> acheter du pain")) Fail("ReminderSnooze.IsReminder: a confirmation read as a reminder");
        if (ReminderSnooze.For(reminder) != 42) Fail($"ReminderSnooze.For = {ReminderSnooze.For(reminder)}, expected 42");
        if (ReminderSnooze.Quoted(reminder) != "acheter du pain\net du lait") Fail($"ReminderSnooze.Quoted = « {ReminderSnooze.Quoted(reminder)} »");
        foreach (var (text, expected) in new (string, DateTimeOffset?)[]
        {
            ("dans 10 min", now.AddMinutes(10)),
            ("ok dans 20 minutes stp", now.AddMinutes(20)),
            ("encore 5 minutes", now.AddMinutes(5)),
            ("demain 9h", Paris(11, 18, 9)),
            ("à 18h", Paris(11, 17, 18)),
            ("plus tard", now + ReminderSnooze.Default),
            ("rappelle-moi plus tard", now + ReminderSnooze.Default),
            ("snooze", now + ReminderSnooze.Default),
            ("dans une heure", now.AddHours(1)),
            ("dans une demi-heure", now.AddMinutes(30)),
            ("dans un quart d'heure", now.AddMinutes(15)),
            ("dans cinq minutes", now.AddMinutes(5)),
            ("laisse-moi 5 min", now.AddMinutes(5)),
            ("dans 5", now.AddMinutes(5)),
            ("re dans 20", now.AddMinutes(20)),
            ("merci !", null),
            ("c'est fait", null),
            ("je l'ai acheté hier soir", null),
            ("tu m'as rappelé trop tard, j'ai fermé à 18h", null),
        })
        {
            var got = ReminderSnooze.Read(text, now);
            if (got != expected) Fail($"ReminderSnooze.Read(« {text} ») = {got}, expected {expected}");
        }

        // A pick among several.
        foreach (var (text, expected) in new (string, string[]?)[]
        {
            ("syncs choisis entre Valo, LoL et CS", new[] { "Valo", "LoL", "CS" }),
            ("syncs, choisis entre pizza et sushi", new[] { "pizza", "sushi" }),
            ("tire au sort entre <@1>, <@2> et <@3>", new[] { "<@1>", "<@2>", "<@3>" }),
            ("syncs tu peux choisir pour nous entre Minecraft, Terraria ou Valheim ?", new[] { "Minecraft", "Terraria", "Valheim" }),
            ("Valo, LoL ou CS ?", new[] { "Valo", "LoL", "CS" }),
            ("pizza, sushi, burger ou tacos ?", new[] { "pizza", "sushi", "burger", "tacos" }),
            ("syncs choisis : Valo, LoL ou CS", new[] { "Valo", "LoL", "CS" }),
            ("on joue à quoi : Valo, LoL ou CS ?", new[] { "Valo", "LoL", "CS" }),
            ("syncs tu choisis quoi entre Valo et LoL ?", new[] { "Valo", "LoL" }),
            ("syncs choisis pour moi entre Valo ou LoL", new[] { "Valo", "LoL" }),
            ("syncs choisis un nombre entre 1 et 10", null),
            ("tire un nombre entre 1 et 100", null),
            ("fais un sondage : pizza, sushi ou kebab ?", null),
            ("le vote de ce soir : pizza ou sushi ?", null),
            ("Valo ou LoL ?", null),
            ("Valo, LoL ou CS", null),
            ("bon, on joue ou pas ?", null),
            ("je suis entre deux chaises", null),
            ("choisis entre Valo et Valo", null),
            ("tranche entre moi et Luca", null),
            ("tu préfères quel jeu, Minecraft ou Fortnite ?", null),
            ("on mange quoi, pizza, sushi ou tacos ?", null),
        })
        {
            var got = ChoiceList.Read(text);
            if (!(got?.SequenceEqual(expected ?? Array.Empty<string>()) ?? expected is null))
                Fail($"ChoiceList.Read(« {text} ») = [{string.Join(" | ", got ?? Array.Empty<string>())}], expected [{string.Join(" | ", expected ?? Array.Empty<string>())}]");
        }
        if (ChoiceList.Others(new[] { "A", "B", "C" }, 1) != "« A » et « C »") Fail($"ChoiceList.Others = {ChoiceList.Others(new[] { "A", "B", "C" }, 1)}");
        foreach (var l in (string[])Field("ChoiceManyLines"))
            if (!l.Contains("« {2} »") || l.Contains("« {3} »")) Fail($"ChoiceManyLines: {{2}} unquoted or {{3}} quoted twice: {l}");

        // The intents and topics they make.
        foreach (var (text, intent, topic) in new (string, string, string?)[]
        {
            ("syncs inscris-moi à la session de samedi", "Request", "Signup"),
            ("syncs je viens pas ce soir", "Request", "Signup"),
            ("syncs mes rappels ?", "Request", "Reminders"),
            ("syncs annule mon rappel", "Request", "Reminders"),
            ("syncs décale mon rappel à 19h", "Request", "Reminders"),
            ("syncs décale la session de samedi à 22h", "Request", "SessionChange"),
            ("syncs annule la session de ce soir", "Request", "SessionChange"),
            ("syncs choisis entre Valo, LoL et CS", "ShouldI", null),
            ("syncs tire au sort entre <@1> et <@2>", "ShouldI", null),
            ("syncs quiz !", "Request", "Quiz"),
            ("syncs on peut avoir un quiz ?", "Request", "Quiz"),
            ("syncs décale le valo de samedi à 22h", "Request", "SessionChange"),
            ("syncs je m'inscris pour samedi", "Request", "Signup"),
            ("syncs annule le rappel de 18h", "Request", "Reminders"),
            ("syncs choisis : Valo, LoL ou CS", "ShouldI", null),
        })
        {
            var gotIntent = readIntent.Invoke(null, new object[] { text })!.ToString();
            if (gotIntent != intent) Fail($"ReadIntent(« {text} ») = {gotIntent}, expected {intent}");
            if (topic is null) continue;
            var gotTopic = readTopic.Invoke(null, new object[] { text })?.ToString();
            if (gotTopic != topic) Fail($"ReadRequestTopic(« {text} ») = {gotTopic}, expected {topic}");
        }

        // Every pool the actions use, with its placeholders.
        foreach (var (pool, needs, forbids) in new (string, string[], string[])[]
        {
            ("SnoozeLines", [], ["{0}"]), ("SignupJoinLines", ["{0}"], ["{1}"]), ("SignupMaybeLines", ["{0}"], ["{1}"]),
            ("SignupDeclineLines", ["{0}"], ["{1}"]), ("SessionWhichLines", [], ["{0}"]), ("NoSessionComingLines", [], ["{0}"]),
            ("ReminderCancelledLines", [], ["{0}"]), ("RemindersAllCancelledLines", ["{0}"], ["{1}"]),
            ("ReminderMovedLines", [], ["{0}"]), ("RemindersSentLines", [], ["{0}"]), ("NoRemindersLines", [], ["{0}"]),
            ("ReminderWhichLines", [], ["{0}"]), ("ReminderMoveWhenLines", [], ["{0}"]),
            ("SessionMoveOfferLines", ["{0}", "{1}"], ["{2}"]), ("SessionCancelOfferLines", ["{0}"], ["{1}"]),
            ("SessionMoveWhenLines", ["{0}"], ["{1}"]), ("GiveawayOfferLines", ["{0}"], ["{1}"]),
            ("GiveawayWhatLines", [], ["{0}"]), ("QuizOfferLines", [], ["{0}"]),
        })
            foreach (var l in (string[])Field(pool))
            {
                if (needs.Any(n => !l.Contains(n)) || forbids.Any(l.Contains)) Fail($"{pool}: placeholders wrong: {l}");
                if (l.Contains('·')) Fail($"{pool}: gendered with « · »: {l}");
            }
    }
}
