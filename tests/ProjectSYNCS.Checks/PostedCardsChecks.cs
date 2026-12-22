using System.Net;
using Discord;
using Discord.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using static Check;
using Poll = ProjectSYNCS.Models.Poll;

// 85. Where her cards live (PostedCards): posted with their row, redrawn in place, brought back down,
// taken away; and what is left when Discord refuses. The four kinds go through the same scenario, on a real
// in-memory SQLite and a pretend server.
public static class PostedCardsChecks
{
    private const ulong Here = 10, There = 11, Luca = 1;

    public static async Task Run()
    {
        foreach (var kind in Enum.GetValues<CardKind>())
        {
            await PublishedAsync(kind);
            await RefusedAsync(kind);
            await RepostedAsync(kind);
            await RedrawnAsync(kind);
            await ClickedAsync(kind);
        }
        await RemovedAsync();
        await UnsavedAsync();
        await SignedUpAsync();
    }

    private static async Task PublishedAsync(CardKind kind)
    {
        using var s = new Server();
        var row = await s.CreateAsync(kind);
        var said = await s.Cards.PublishAsync(s.Guild, s.Channel(There), row);
        var stored = await s.StoredAsync(kind, row.Id);
        if (said is not null || s.Messages.GetValueOrDefault(row.MessageId) != There || row.ChannelId != There)
            Fail($"cards: {kind} published, but {said ?? $"its message {row.MessageId} isn't there"}");
        if (stored?.MessageId != row.MessageId || stored.ChannelId != There) Fail($"cards: {kind}'s row doesn't know its card");
    }

    // A channel she can't post in: nothing is left that nobody can see, and they hear why.
    private static async Task RefusedAsync(CardKind kind)
    {
        using var s = new Server { Refuses = { Here } };
        var row = await s.CreateAsync(kind);
        var said = await s.Cards.PublishAsync(s.Guild, s.Channel(Here), row);
        if (said?.Contains("rien n'a été créé") != true) Fail($"cards: {kind} refused, said « {said} »");
        var stored = await s.StoredAsync(kind, row.Id);
        // A /tonight stays as a closed call: one open and unseen would block the next until midnight.
        if (kind == CardKind.Tonight ? stored is not TonightCall { Closed: true } : stored is not null) Fail($"cards: {kind} refused, its row stays");
    }

    private static async Task RepostedAsync(CardKind kind)
    {
        using var s = new Server();
        var row = await s.CreateAsync(kind);
        await s.Cards.PublishAsync(s.Guild, s.Channel(Here), row);
        var (first, card) = (row.MessageId, new CardRef(kind, row.Id));

        if (await s.Cards.RepostAsync(s.Guild, s.Channel(There), card) != RepostResult.Reposted) Fail($"cards: {kind} not brought back");
        var stored = await s.StoredAsync(kind, row.Id);
        if (s.Messages.ContainsKey(first) || s.Messages.Count != 1 || stored is null || !s.Messages.ContainsKey(stored.MessageId) || stored.ChannelId != There)
            Fail($"cards: {kind} brought back, {s.Messages.Count} cards, row at {stored?.ChannelId}/{stored?.MessageId}");

        // Refused there: the card they had stays where it was, and so does its row.
        s.Refuses.Add(Here);
        var before = stored?.MessageId ?? 0;
        try { await s.Cards.RepostAsync(s.Guild, s.Channel(Here), card); Fail($"cards: {kind} refused, and nobody hears of it"); }
        catch (HttpException) { }
        if (!s.Messages.ContainsKey(before) || (await s.StoredAsync(kind, row.Id))?.MessageId != before) Fail($"cards: {kind} lost its card to a refused repost");
        s.Refuses.Clear();

        if (await s.Cards.RepostAsync(s.Elsewhere, s.Channel(There), card) != RepostResult.NotFound
            || await s.Cards.RepostAsync(s.Guild, s.Channel(There), card with { Id = 99 }) != RepostResult.NotFound) Fail($"cards: {kind} found from elsewhere");
        await s.CloseAsync(kind, row.Id);
        if (await s.Cards.RepostAsync(s.Guild, s.Channel(There), card) != RepostResult.Closed || s.Messages.Count != 1) Fail($"cards: {kind} over, and brought back");
    }

    private static async Task RedrawnAsync(CardKind kind)
    {
        using var s = new Server();
        var row = await s.CreateAsync(kind);
        await s.Cards.RedrawAsync(s.Guild, row);       // not posted yet: nothing to draw
        await s.Cards.PublishAsync(s.Guild, s.Channel(Here), row);
        var first = row.MessageId;
        await s.Cards.RedrawAsync(s.Guild, row);
        if (!s.Edited.SequenceEqual(new[] { first })) Fail($"cards: {kind} redrawn, edits: {string.Join(", ", s.Edited)}");

        // Discord down: the change is saved, the card is only a step behind.
        s.EditError = HttpStatusCode.InternalServerError;
        await s.Cards.RedrawAsync(s.Guild, row);
        if (!s.Messages.ContainsKey(first) || s.Messages.Count != 1) Fail($"cards: {kind} moved when Discord was down");

        // A card from before the V2 ones may refuse to become one: a new one replaces it.
        if (kind is not (CardKind.Session or CardKind.Poll)) return;
        s.EditError = HttpStatusCode.BadRequest;
        await s.Cards.RedrawAsync(s.Guild, row);
        var stored = await s.StoredAsync(kind, row.Id);
        if (s.Messages.ContainsKey(first) || s.Messages.Count != 1 || stored?.MessageId == first) Fail($"cards: {kind} can't be converted, and stays old");
        // Over, there is nothing left to answer: the old one stays.
        await s.CloseAsync(kind, row.Id);
        var over = (await s.StoredAsync(kind, row.Id))!;
        await s.Cards.RedrawAsync(s.Guild, over);
        if (!s.Messages.ContainsKey(over.MessageId)) Fail($"cards: {kind} over, and reposted");
    }

    // A click on the card redraws it through the click; refused there, where the card lives.
    private static async Task ClickedAsync(CardKind kind)
    {
        using var s = new Server();
        var row = await s.CreateAsync(kind);
        await s.Cards.PublishAsync(s.Guild, s.Channel(Here), row);
        await s.Cards.RedrawClickedAsync(s.Guild, row, s.Click);
        if (s.Clicked != 1 || s.Edited.Count != 0) Fail($"cards: {kind} clicked, drawn {s.Clicked} time(s) there and {s.Edited.Count} in the channel");
        s.ClickError = HttpStatusCode.NotFound;
        await s.Cards.RedrawClickedAsync(s.Guild, row, s.Click);
        if (!s.Edited.SequenceEqual(new[] { row.MessageId })) Fail($"cards: {kind}'s click refused, the card isn't redrawn");
    }

    private static async Task RemovedAsync()
    {
        foreach (var kind in new[] { CardKind.Poll, CardKind.Giveaway })
        {
            using var s = new Server();
            var row = await s.CreateAsync(kind);
            await s.Cards.PublishAsync(s.Guild, s.Channel(Here), row);
            await s.Cards.RemoveAsync(s.Guild, row);
            if (s.Messages.Count != 0 || await s.StoredAsync(kind, row.Id) is not null) Fail($"cards: {kind} deleted, something stays");
        }
    }

    // The card goes out and the database gives way before the row knows where it is: nobody could answer it, so
    // it doesn't stay.
    private static async Task UnsavedAsync()
    {
        using var s = new Server { LosesTheDatabase = true };
        var row = await s.CreateAsync(CardKind.Poll);
        try { await s.Cards.PublishAsync(s.Guild, s.Channel(Here), row); }
        catch (Microsoft.Data.Sqlite.SqliteException) { }
        if (s.Posted != 1 || s.Messages.Count != 0) Fail($"cards: {s.Posted} posted, {s.Messages.Count} left, the row unsaved");
    }

    // A session made from a /tonight call or a poll's evening: whoever answered there is on it from the start.
    private static async Task SignedUpAsync()
    {
        using var s = new Server();
        var at = DateTimeOffset.UtcNow.AddDays(2);
        var poll = new Poll { Kind = PollKind.DateSlots, Options = { new PollOption { ScheduledAt = at, Votes = { new PollVote { UserId = 5, Username = "lea" } } } } };
        var session = await s.Events.CreateEventAsync(1, Here, Luca, "Valo", SessionCategory.Game, at, 0, participants: PollRules.VotersAt(poll, at));
        var stored = await s.StoredAsync(CardKind.Session, session.Id) as SessionEvent;
        if (stored?.Participants is not [{ UserId: 5, Username: "lea", Status: ParticipantStatus.Maybe }]) Fail($"cards: {stored?.Participants.Count} people on the session, not the one who voted");
    }

    /// <summary>A server with two channels: what is posted there, and the errors Discord answers with.</summary>
    private sealed class Server : TestDb
    {
        private ulong _nextMessage = 100;

        /// <summary>Every message still there, and its channel.</summary>
        public Dictionary<ulong, ulong> Messages { get; } = new();
        public List<ulong> Edited { get; } = new();
        /// <summary>The channels where she may not post.</summary>
        public HashSet<ulong> Refuses { get; } = new();
        public HttpStatusCode? EditError { get; set; }
        public HttpStatusCode? ClickError { get; set; }
        /// <summary>How many times a click drew the card it was on.</summary>
        public int Clicked { get; private set; }
        /// <summary>The database is gone right after a card is posted.</summary>
        public bool LosesTheDatabase { get; init; }
        public int Posted { get; private set; }

        // A new one for each click, each service with its own context: what the container gives.
        public PostedCards Cards => new(new PollService(New()), new EventService(New()), new GiveawayService(New()), new TonightService(New()),
            NullLogger<PostedCards>.Instance);
        public IGuild Guild { get; }
        public IGuild Elsewhere { get; } = Fake.Of<IGuild>(("get_Id", _ => 2UL));

        public Server()
        {
            Guild = Fake.Of<IGuild>(("get_Id", _ => 1UL), ("GetTextChannelAsync", a => Task.FromResult(Channel((ulong)a[0]!))));
        }

        public EventService Events => new(New());

        /// <summary>A click on a card, already deferred.</summary>
        public IDiscordInteraction Click => Fake.Of<IDiscordInteraction>(("ModifyOriginalResponseAsync", a =>
        {
            if (ClickError is { } error) return Task.FromException<IUserMessage>(new HttpException(error, null!));
            ((Action<MessageProperties>)a[0]!)(new MessageProperties());
            Clicked++;
            return Task.FromResult(Fake.Of<IUserMessage>());
        }));

        public ITextChannel Channel(ulong id) => Fake.Of<ITextChannel>(
            ("get_Id", _ => id),
            ("SendMessageAsync", _ =>
            {
                if (Refuses.Contains(id)) return Task.FromException<IUserMessage>(new HttpException(HttpStatusCode.Forbidden, null!));
                Messages[++_nextMessage] = id;
                Posted++;
                if (LosesTheDatabase) Connection.Close();
                return Task.FromResult(Fake.Of<IUserMessage>(("get_Id", Id(_nextMessage))));
            }),
            ("ModifyMessageAsync", a =>
            {
                var message = (ulong)a[0]!;
                if (EditError is { } error) return Task.FromException<IUserMessage>(new HttpException(error, null!));
                if (Messages.GetValueOrDefault(message) != id) return Task.FromException<IUserMessage>(new HttpException(HttpStatusCode.NotFound, null!));
                ((Action<MessageProperties>)a[1]!)(new MessageProperties());
                Edited.Add(message);
                return Task.FromResult(Fake.Of<IUserMessage>(("get_Id", Id(message))));
            }),
            ("DeleteMessageAsync", a => { Messages.Remove((ulong)a[0]!); return Task.CompletedTask; }));

        private static Func<object?[], object?> Id(ulong id) => _ => id;

        public async Task<ICardRow> CreateAsync(CardKind kind)
        {
            var soon = DateTimeOffset.UtcNow.AddHours(3);
            return kind switch
            {
                CardKind.Poll => await new PollService(New()).CreateTextPollAsync(1, Here, Luca, "Quel jeu ?", new[] { "Valo", "Among" }),
                CardKind.Session => await Events.CreateEventAsync(1, Here, Luca, "Valo", SessionCategory.Game, soon, 5),
                CardKind.Giveaway => await new GiveawayService(New()).CreateAsync(1, Here, Luca, "Une clé", "", 1, soon),
                _ => await new TonightService(New()).CreateAsync(1, Here, Luca, "Valo", soon, 4, soon),
            };
        }

        /// <summary>The row as the next click reads it.</summary>
        public async Task<ICardRow?> StoredAsync(CardKind kind, int id) => kind switch
        {
            CardKind.Poll => await new PollService(New()).GetPollWithVotesAsync(id),
            CardKind.Session => await Events.GetEventWithParticipantsAsync(id),
            CardKind.Giveaway => await new GiveawayService(New()).GetAsync(id),
            _ => await new TonightService(New()).GetAsync(id),
        };

        public async Task CloseAsync(CardKind kind, int id)
        {
            switch (kind)
            {
                case CardKind.Poll: await new PollService(New()).ClosePollAsync(id); break;
                case CardKind.Session: await Events.CancelEventAsync(id); break;
                case CardKind.Giveaway: await new GiveawayService(New()).TryDrawAsync(id); break;
                default: await new TonightService(New()).ClaimCloseAsync(id); break;
            }
        }

    }
}
