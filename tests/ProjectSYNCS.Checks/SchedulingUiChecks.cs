using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using static Check;
using Poll = ProjectSYNCS.Models.Poll;

// 84. Around the cards of /schedule, /when, /vote, /giveaway and /tonight: who may change a session, the
// « Republier » menu, the words of the two kinds of polls, tonight's hour.
public static class SchedulingUiChecks
{
    private const ulong Guild = 10, Luca = 1, Lea = 2;

    public static void Run()
    {
        Refusals();
        Republished();
        PollWords();
        Tonight();
    }

    private static void Refusals()
    {
        // No role, so no staff.
        IUser luca = Fake.Of<IUser>(("get_Id", _ => Luca)), lea = Fake.Of<IUser>(("get_Id", _ => Lea));
        foreach (var (what, refusal) in new (string, Func<SessionEvent?, IUser, string?>)[]
        {
            ("modifier", (s, who) => SessionManage.CanEdit(s, Guild, who, out var said) ? null : said),
            ("annuler", (s, who) => SessionManage.CanCancel(s, Guild, who, out var said) ? null : said),
        })
        {
            var session = new SessionEvent { Id = 5, GuildId = Guild, OrganizerId = Luca };
            if (refusal(session, luca) is { } said) Fail($"session, {what}: its organiser hears « {said} »");
            if (refusal(session, lea)?.Contains(what) != true) Fail($"session, {what}: anyone can");
            session.IsCancelled = true;
            if (refusal(session, luca)?.Contains("annulée") != true) Fail($"session, {what}: a cancelled one");
            session.GuildId = Guild + 1;
            if (refusal(session, luca)?.Contains("introuvable") != true || refusal(null, luca)?.Contains("introuvable") != true)
                Fail($"session, {what}: one from elsewhere, or gone");
        }
    }

    private static void Republished()
    {
        // Discord's caps: 25 choices, 100 characters each.
        var menu = RepublishMenu.Build(CardKind.Giveaway, "un tirage", Enumerable.Range(1, 40).Select(i => (i, new string('x', 200))))
            .Components.OfType<ActionRowComponent>().SelectMany(r => r.Components).OfType<SelectMenuComponent>().SingleOrDefault();
        if (menu is not { Options.Count: 25 } || menu.Options.Any(o => o.Label.Length > 100) || menu.Options.First().Value != "1"
            || menu.CustomId != "card:republish:Giveaway" || !menu.Placeholder.Contains("un tirage"))
            Fail($"republish menu: {menu?.CustomId}, {menu?.Options.Count} choices, « {menu?.Placeholder} »");
        // The list isn't a card: a reply to it finds none.
        if (menu is not null && CardRefs.Read(new[] { menu.CustomId + ":5" }) is not null) Fail("republish menu: read as a card");
    }

    private static void PollWords()
    {
        foreach (var (kind, noun, one, two, minimum) in new[]
        {
            (PollKind.DateSlots, "sondage", "1 créneau", "2 créneaux", 1), (PollKind.Text, "vote", "1 option", "2 options", 2),
        })
        {
            var poll = new Poll { Kind = kind, Options = { new PollOption() } };
            if (PollRules.Noun(kind) != noun || PollRules.MinOptions(kind) != minimum || PollRules.OptionCount(poll) != one) Fail($"poll words: {kind}");
            poll.Options.Add(new PollOption());
            if (PollRules.OptionCount(poll) != two) Fail($"poll words: two for {kind}");
        }
    }

    private static void Tonight()
    {
        static string Paris(DateTimeOffset at) => AppTime.ToZoned(at).ToString("dd HH:mm");
        // 22 December, 20:00 in Paris. A small hour is the coming night's, any other today's, gone by or not.
        var now = AppTime.AtWallClock(new DateTime(2026, 12, 22, 20, 0, 0));
        foreach (var (text, expected) in new[] { ("21h", "22 21:00"), ("20h30", "22 20:30"), ("21:15", "22 21:15"), (" 9 h ", "22 09:00"), ("1h", "23 01:00") })
            if (!TonightRules.TryParseHour(text, now, out var at) || Paris(at) != expected) Fail($"tonight: « {text} » is {Paris(at)}, expected {expected}");
        foreach (var text in new[] { "25h", "21h75", "ce soir", "" })
            if (TonightRules.TryParseHour(text, now, out _)) Fail($"tonight: « {text} » is an hour");
        // Open until midnight; a late one, an hour after it starts.
        foreach (var (start, expected) in new[] { ("21h", "23 00:00"), ("23h30", "23 00:30"), ("1h", "23 02:00") })
            if (TonightRules.TryParseHour(start, now, out var at) && Paris(TonightRules.ExpiryFor(at, now)) is var closes && closes != expected)
                Fail($"tonight: a call for {start} closes {closes}, expected {expected}");
    }
}
