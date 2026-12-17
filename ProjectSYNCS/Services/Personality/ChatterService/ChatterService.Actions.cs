using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

internal sealed partial class ChatterService
{
    // ---- Acting on what exists: « inscris-moi samedi », « annule mon rappel », « décale la session » -
    // Read by ChatActions (Helpers/Personality), routed from ActOnRequestAsync by RequestTopic
    // (Signup, Reminders, SessionChange). Her own answer or the person's own reminders are done at
    // once; a session's time or its cancellation, a giveaway and a quiz question are offered behind a
    // button only the asker can press (the `chatreq:` handlers check the rights again at the click).
    // False sends the topic's pointer line.

    private static string SessionLabel(SessionEvent session) =>
        $"**{Discord.Format.Sanitize(session.Title)}** (<t:{session.ScheduledAt.ToUnixTimeSeconds()}:f>)";

    private static string SessionLink(SessionEvent session) =>
        session.MessageId == 0 ? string.Empty
            : $"https://discord.com/channels/{session.GuildId}/{session.ChannelId}/{session.MessageId}";

    // « Laquelle ? » and the sessions it could be, each with its card's link.
    private async Task<bool> AskWhichSessionAsync(SocketUserMessage message, ChatPath path, RequestTopic topic,
        IEnumerable<SessionEvent> sessions)
    {
        var lines = sessions.Take(5).Select(s => $"- {SessionLabel(s)} {SessionLink(s)}".TrimEnd());
        Count(message, path, AnswerKinds.Request(topic));
        await ReplyWithTypingAsync(message, _picker.Pick(BotResponses.SessionWhichLines) + "\n" + string.Join('\n', lines),
            "which session", RequestMentions);
        return true;
    }

    private async Task<bool> ReplyActionAsync(SocketUserMessage message, ChatPath path, RequestTopic topic, string line,
        string what)
    {
        await ReplyActionSentAsync(message, path, topic, line, what);
        return true;
    }

    // The same, returning her answer (null when the send failed): an action that can be taken back
    // records it (ChatUndo), so « annule » under it is about it.
    private async Task<IUserMessage?> ReplyActionSentAsync(SocketUserMessage message, ChatPath path, RequestTopic topic,
        string line, string what)
    {
        Count(message, path, AnswerKinds.Request(topic));
        return await ReplyWithTypingAsync(message, line, what, RequestMentions);
    }

    // Upcoming sessions of this server, not started: what an answer or a change can still touch.
    private static async Task<List<SessionEvent>> ComingSessionsAsync(IServiceProvider services, ulong guildId, DateTimeOffset now) =>
        (await services.GetRequiredService<EventService>().GetUpcomingOrRunningAsync(guildId))
        .Where(s => !s.IsCancelled && s.ScheduledAt > now).ToList();

    private static List<SessionPick.Candidate> Candidates(IEnumerable<SessionEvent> sessions) =>
        sessions.Select(s => new SessionPick.Candidate(s.Id, s.Title, s.ScheduledAt)).ToList();

    // ---- Signing up -------------------------------------------------------------------------------

    private async Task<bool> AnswerSessionAsync(SocketUserMessage message, ChatPath path, ChatActionAsk ask)
    {
        var guild = ((SocketGuildChannel)message.Channel).Guild;
        var now = DateTimeOffset.UtcNow;
        await using var scope = _services.CreateAsyncScope();
        var sessions = await ComingSessionsAsync(scope.ServiceProvider, guild.Id, now);
        if (sessions.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Signup, _picker.Pick(BotResponses.NoSessionComingLines),
                "signup with no session");

        var ids = SessionPick.Match(message.Content ?? string.Empty, Candidates(sessions), now, out var titled);
        // « ajoute-moi au valo »: named only by its title, so the title must be one.
        if (ids.Count == 0 || (ask.ByTitle && !titled)) return false;
        if (ids.Count > 1)
            return await AskWhichSessionAsync(message, path, RequestTopic.Signup, sessions.Where(s => ids.Contains(s.Id)));

        var status = ask.Kind switch
        {
            ChatActionKind.Join => ParticipantStatus.Joined,
            ChatActionKind.Maybe => ParticipantStatus.Maybe,
            _ => ParticipantStatus.Declined,
        };
        var answers = scope.ServiceProvider.GetRequiredService<SessionAnswers>();
        var cards = scope.ServiceProvider.GetRequiredService<CardUpdater>();
        var previous = sessions.First(s => s.Id == ids[0]).Participants.FirstOrDefault(p => p.UserId == message.Author.Id)?.Status;
        var result = await answers.AnswerAsync(guild.Id, ids[0], message.Author, status, s => cards.RedrawSessionAsync(guild, s));

        var session = result.Session ?? sessions.First(s => s.Id == ids[0]);
        var line = result.Refusal ?? string.Format(_picker.Pick(status switch
        {
            ParticipantStatus.Joined => BotResponses.SignupJoinLines,
            ParticipantStatus.Maybe => BotResponses.SignupMaybeLines,
            _ => BotResponses.SignupDeclineLines,
        }), SessionLabel(session));
        if (SessionLink(session) is { Length: > 0 } link) line += $"\n-# {link}";
        var sent = await ReplyActionSentAsync(message, path, RequestTopic.Signup, line, "a session answer from chat");
        if (result.Refusal is null)
            _undo.Record(message.Author.Id, new UndoSessionAnswer(DateTimeOffset.UtcNow, sent?.Id ?? 0, guild.Id, session.Id, previous,
                session.Title));
        await answers.AfterAsync(guild, result);
        return true;
    }

    // ---- Their reminders --------------------------------------------------------------------------

    private async Task<bool> ManageRemindersAsync(SocketUserMessage message, ChatPath path, ChatActionAsk ask)
    {
        var content = message.Content ?? string.Empty;
        var now = DateTimeOffset.UtcNow;
        await using var scope = _services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<PersonalReminderStore>();
        var pending = await store.GetPendingAsync(message.Author.Id);
        if (pending.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Reminders, _picker.Pick(BotResponses.NoRemindersLines),
                "no reminders");

        if (ask.Kind == ChatActionKind.ListReminders)
            return await SendReminderListAsync(message, path, store, BotResponses.RemindersSentLines);

        if (ask.Kind == ChatActionKind.CancelReminder && ask.All)
        {
            var cancelled = new List<PersonalReminder>();
            foreach (var r in pending)
                if (await store.CancelAsync(r.Id, message.Author.Id)) cancelled.Add(r);
            var sentAll = await ReplyActionSentAsync(message, path, RequestTopic.Reminders,
                string.Format(_picker.Pick(BotResponses.RemindersAllCancelledLines), cancelled.Count), "all reminders cancelled");
            if (cancelled.Count > 0)
                _undo.Record(message.Author.Id, new UndoRemindersCancelled(DateTimeOffset.UtcNow, sentAll?.Id ?? 0, cancelled));
            return true;
        }

        var choices = pending.Select(r => new ChatActions.PendingReminder(r.Id, r.Text, r.DueAt, r.CreatedAt)).ToList();
        // A move names its reminder before the new time (« décale le rappel de 18h à 19h »).
        var move = ask.Kind == ChatActionKind.MoveReminder ? SessionPick.ReadMove(content, now) : null;
        if (ChatActions.PickReminder(move?.Which ?? content, choices, ask.Last, now) is not { } id)
            return await SendReminderListAsync(message, path, store, BotResponses.ReminderWhichLines);
        var reminder = pending.First(r => r.Id == id);
        var quote = MessageFormat.Quote(reminder.Text, InputCaps.Reminder);

        if (ask.Kind == ChatActionKind.CancelReminder)
        {
            if (!await store.CancelAsync(id, message.Author.Id)) return false;
            var sentOne = await ReplyActionSentAsync(message, path, RequestTopic.Reminders,
                _picker.Pick(BotResponses.ReminderCancelledLines) + "\n" + quote, "a reminder cancelled from chat");
            _undo.Record(message.Author.Id, new UndoRemindersCancelled(DateTimeOffset.UtcNow, sentOne?.Id ?? 0, new[] { reminder }));
            return true;
        }

        // A move: « à 19h » keeps its day, « de 10 min » shifts it, « à demain 9h » sets it.
        var due = move?.NewTime(reminder.DueAt) ?? ChatRequest.ReadReminder(content, now).Due;
        if (due is not { } at || at - now < ReminderTime.Min || at - now > ReminderTime.Max || at == reminder.DueAt)
            return await ReplyActionAsync(message, path, RequestTopic.Reminders, _picker.Pick(BotResponses.ReminderMoveWhenLines),
                "a reminder move with no time");
        if (!await store.MoveAsync(id, message.Author.Id, at)) return false;
        var unix = at.ToUnixTimeSeconds();
        var sentMove = await ReplyActionSentAsync(message, path, RequestTopic.Reminders,
            $"{_picker.Pick(BotResponses.ReminderMovedLines)}\n<t:{unix}:F> (<t:{unix}:R>)\n{quote}", "a reminder moved from chat");
        _undo.Record(message.Author.Id, new UndoReminderMoved(DateTimeOffset.UtcNow, sentMove?.Id ?? 0, id, reminder.DueAt));
        return true;
    }

    // Their list, by DM (it's theirs), with /reminders' menu to cancel one. Asked in a DM, it comes there.
    private async Task<bool> SendReminderListAsync(SocketUserMessage message, ChatPath path, PersonalReminderStore store,
        string[] pool)
    {
        var (embed, components) = await RemindModule.BuildListAsync(store, message.Author.Id);
        if (message.Channel is IDMChannel dmHere)
        {
            Count(message, path, AnswerKinds.Request(RequestTopic.Reminders));
            await dmHere.SendMessageAsync(embed: embed, components: components);
            return true;
        }
        try
        {
            var dm = await message.Author.CreateDMChannelAsync();
            await dm.SendMessageAsync(embed: embed, components: components);
        }
        catch (HttpException ex) when (ex.DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
        {
            return await ReplyActionAsync(message, path, RequestTopic.Reminders,
                "Tes DM sont fermés. Ta liste est dans `/reminders`, rien que pour toi.", "reminder list, DMs closed");
        }
        return await ReplyActionAsync(message, path, RequestTopic.Reminders, _picker.Pick(pool), "reminder list sent by DM");
    }

    // ---- A session they organise ------------------------------------------------------------------

    private async Task<bool> ChangeSessionAsync(SocketUserMessage message, ChatPath path, ChatActionAsk ask)
    {
        if (message.Author is not SocketGuildUser author) return false;
        var guild = author.Guild;
        var content = message.Content ?? string.Empty;
        var now = DateTimeOffset.UtcNow;
        await using var scope = _services.CreateAsyncScope();
        var mine = (await ComingSessionsAsync(scope.ServiceProvider, guild.Id, now))
            .Where(s => SessionPermissions.CanManage(author, s)).ToList();
        if (mine.Count == 0) return false;

        var move = ask.Kind == ChatActionKind.MoveSession ? SessionPick.ReadMove(content, now) : null;
        var ids = SessionPick.Match(move?.Which ?? content, Candidates(mine), now, out var titled);
        if (ids.Count == 0 || (ask.ByTitle && !titled)) return false;
        if (ids.Count > 1)
            return await AskWhichSessionAsync(message, path, RequestTopic.SessionChange, mine.Where(s => ids.Contains(s.Id)));
        var session = mine.First(s => s.Id == ids[0]);

        if (ask.Kind == ChatActionKind.CancelSession)
        {
            var cancelLine = string.Format(_picker.Pick(BotResponses.SessionCancelOfferLines), SessionLabel(session));
            var cancel = new ComponentBuilder()
                .WithButton("Annuler la session", $"chatreq:scancel:{session.Id}:{author.Id}", ButtonStyle.Danger).Build();
            return await SendActionAsync(message, path, RequestTopic.SessionChange, cancelLine, cancel);
        }

        if (move?.NewTime(session.ScheduledAt) is not { } at || at <= now || at == session.ScheduledAt)
            return await ReplyActionAsync(message, path, RequestTopic.SessionChange,
                string.Format(_picker.Pick(BotResponses.SessionMoveWhenLines), SessionLabel(session)), "a session move with no time");

        var offer = _offers.Add(new ChatOffer(author.Id, session.Title, at, Array.Empty<string>(), SessionId: session.Id));
        var line = string.Format(_picker.Pick(BotResponses.SessionMoveOfferLines), SessionLabel(session),
            $"<t:{at.ToUnixTimeSeconds()}:F>");
        var components = new ComponentBuilder()
            .WithButton("Décaler la session", $"chatreq:smove:{offer}", ButtonStyle.Primary).Build();
        return await SendActionAsync(message, path, RequestTopic.SessionChange, line, components);
    }

    // ---- A giveaway, a quiz question ---------------------------------------------------------------

    // Staff only, like /giveaway create: anyone else gets the pointer line.
    private async Task<bool> OfferGiveawayAsync(SocketUserMessage message, ChatPath path)
    {
        if (message.Author is not SocketGuildUser author || !SessionPermissions.IsStaff(author)) return false;
        if (ChatActions.ReadGiveaway(message.Content ?? string.Empty) is not { } ask)
            return await ReplyActionAsync(message, path, RequestTopic.Giveaway, _picker.Pick(BotResponses.GiveawayWhatLines),
                "a giveaway with no prize");

        var summary = $"**{Discord.Format.Sanitize(ask.Prize)}**, {ask.Winners} gagnant{(ask.Winners > 1 ? "s" : "")}, "
                      + $"pendant {SessionTime.DurationLabel(ask.Minutes)}";
        var id = _offers.Add(new ChatOffer(author.Id, ask.Prize, null, Array.Empty<string>(), Minutes: ask.Minutes,
            Winners: ask.Winners));
        var line = string.Format(_picker.Pick(BotResponses.GiveawayOfferLines), summary);
        var components = new ComponentBuilder()
            .WithButton("Lancer le giveaway", $"chatreq:giveaway:{id}", ButtonStyle.Success).Build();
        return await SendActionAsync(message, path, RequestTopic.Giveaway, line, components);
    }

    // Anyone, within her own limits (QuizMasterService.PostOnRequestAsync): what stops it is said now.
    private async Task<bool> OfferQuizAsync(SocketUserMessage message, ChatPath path)
    {
        var guild = ((SocketGuildChannel)message.Channel).Guild;
        var quiz = _services.GetRequiredService<QuizMasterService>();
        if (await quiz.PostOnRequestAsync(guild.Id, checkOnly: true) is { } refusal)
            return await ReplyActionAsync(message, path, RequestTopic.Quiz, refusal, "a quiz asked, refused");
        var components = new ComponentBuilder()
            .WithButton("Poser une question", $"chatreq:quiz:{message.Author.Id}", ButtonStyle.Primary).Build();
        return await SendActionAsync(message, path, RequestTopic.Quiz, _picker.Pick(BotResponses.QuizOfferLines), components);
    }

    // ---- Snoozing one of her reminders -------------------------------------------------------------

    // « dans 10 min », « demain », « plus tard » replied to her reminder, by the person it reminded:
    // the same text again, as their own reminder (ReminderSnooze). Works in DMs, where most come.
    private bool TrySnooze(SocketUserMessage message)
    {
        if (message.ReferencedMessage is not { Content: { } her } || !ReminderSnooze.IsReminder(her)) return false;
        var forId = ReminderSnooze.For(her);
        if (message.Channel is SocketGuildChannel ? forId != message.Author.Id : forId is { } id && id != message.Author.Id)
            return false;
        var now = DateTimeOffset.UtcNow;
        if (ReminderSnooze.Read(message.Content ?? string.Empty, now) is not { } due) return false;
        var text = ReminderSnooze.Quoted(her);
        if (text.Length == 0) return false;
        _ = Task.Run(() => SnoozeAsync(message, text, due, now));
        return true;
    }

    private async Task SnoozeAsync(SocketUserMessage message, string text, DateTimeOffset due, DateTimeOffset now)
    {
        try
        {
            var kind = AnswerKinds.Request(RequestTopic.Reminder);
            if (due - now < ReminderTime.Min || due - now > ReminderTime.Max)
            {
                Count(message, ChatPath.Reply, kind);
                await ReplyWithTypingAsync(message, "Entre une minute et 60 jours, s'il te plaît. J'ai des limites, moi.",
                    "a snooze out of range", RequestMentions);
                return;
            }
            await using var scope = _services.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<PersonalReminderStore>();
            if (await store.CountPendingAsync(message.Author.Id) >= PersonalReminderStore.MaxPending)
            {
                Count(message, ChatPath.Reply, kind);
                await ReplyWithTypingAsync(message,
                    $"Tu as déjà {PersonalReminderStore.MaxPending} rappels en attente. Annule-en un avec `/reminders`.",
                    "a snooze past the cap", RequestMentions);
                return;
            }
            var guildId = (message.Channel as SocketGuildChannel)?.Guild.Id ?? 0;
            var reminder = await store.AddAsync(guildId, message.Channel.Id, message.Author.Id, text, due);
            var unix = due.ToUnixTimeSeconds();
            var line = $"{_picker.Pick(BotResponses.SnoozeLines)}\n<t:{unix}:F> (<t:{unix}:R>)\n"
                       + MessageFormat.Quote(text, InputCaps.Reminder);
            var components = new ComponentBuilder()
                .WithButton("Annuler", $"chatreq:remundo:{reminder.Id}:{message.Author.Id}", ButtonStyle.Danger).Build();
            var sent = await SendActionSentAsync(message, ChatPath.Reply, RequestTopic.Reminder, line, components);
            _undo.Record(message.Author.Id, new UndoRemindersSet(DateTimeOffset.UtcNow, sent?.Id ?? 0, new[] { reminder.Id }));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not snooze a reminder for {UserId}.", message.Author.Id);
        }
    }
}
