using Discord;
using Discord.WebSocket;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Poll = ProjectSYNCS.Models.Poll;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

public class ReminderService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly DiscordSocketClient _client;
    private readonly ResponsePicker _picker;
    private readonly SilenceService _silence;
    private readonly ILogger<ReminderService> _logger;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

    public ReminderService(
        IServiceProvider services,
        DiscordSocketClient client,
        ResponsePicker picker,
        SilenceService silence,
        ILogger<ReminderService> logger)
    {
        _silence = silence;
        _services = services;
        _client = client;
        _picker = picker;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Loop.EveryAsync(_client, _logger, CheckInterval, PassAsync, stoppingToken);

    // Independent jobs: one whose rows can't be read doesn't cost the others their turn.
    private async Task PassAsync()
    {
        await SweepAsync("find the sessions to remind of", s => s.GetRequiredService<EventService>().GetEventsNeedingReminderAsync(),
            e => $"remind the players of session {e.Id}", RemindAsync);
        await SweepAsync("find the « peut-être » to nudge", s => s.GetRequiredService<EventService>().GetEventsNeedingMaybeNudgeAsync(DateTimeOffset.UtcNow),
            e => $"nudge the « peut-être » of session {e.Id}", NudgeAsync);
        await SweepAsync("find the sessions moving on", s => s.GetRequiredService<EventService>().GetEventsNeedingLifecycleUpdateAsync(),
            e => $"move the card of session {e.Id} on", MoveOnAsync);
        await SweepAsync("find the polls that are over", s => s.GetRequiredService<PollService>().GetPollsToAutoCloseAsync(DateTimeOffset.UtcNow),
            p => $"close poll {p.Id}", ClosePollAsync);
        await SweepAsync("find the /tonight calls that are over", s => s.GetRequiredService<TonightService>().GetExpiredOpenAsync(),
            c => $"close tonight call {c.Id}", CloseTonightAsync);
        await SweepAsync("find the weekly series", s => s.GetRequiredService<EventService>().GetActiveSeriesAsync(),
            r => $"post the next session of weekly series {r.Id}", PostOccurrenceAsync);
    }

    private Task SweepAsync<T>(string find, Func<IServiceProvider, Task<List<T>>> due, Func<T, string> what, Func<IServiceProvider, T, Task> work) =>
        Loop.TryAsync(_logger, find, () => Loop.SweepAsync(_services, _logger, due, what, work));

    // The 30-minute DM, to everyone Joined and to the organiser even if they never clicked
    // « Rejoindre » (it's their session). Each DM links to the card. A reminder missed while she
    // was down goes out late (the window reaches down to five minutes), which the line handles
    // through <t:R>.
    private async Task RemindAsync(IServiceProvider services, SessionEvent session)
    {
        // Claimed before the DMs (root CLAUDE.md, reliability): a crash mid-send costs a reminder,
        // never a second round of them.
        await services.GetRequiredService<EventService>().MarkReminderSentAsync(session.Id);

        var recipients = session.Participants.Where(p => p.Status == ParticipantStatus.Joined).Select(p => p.UserId)
            .Append(session.OrganizerId).Where(id => id != _client.CurrentUser.Id).Distinct().ToList();
        _logger.LogInformation("Sending reminders for session {EventId} ({Title}) to {Count} people.", session.Id, session.Title, recipients.Count);

        var ts = session.ScheduledAt.ToUnixTimeSeconds();
        var link = session.MessageId != 0 ? $"\n{MessageFormat.Link(session)}" : string.Empty;
        var where = session.VoiceChannelId != 0 ? $" dans <#{session.VoiceChannelId}>" : string.Empty;
        foreach (var userId in recipients)
            await BotChat.DmAsync(_client, userId,
                $"Kilou kilou <@{userId}>! {Emotes.HiCat}{Emotes.HiCat}{Emotes.HiCat} (˶>⩊<˶)\n" +
                $"Rappel: {SessionCategories.Emoji(session.Category)} **{Format.Sanitize(session.Title)}** va commencer " +
                $"<t:{ts}:R> (<t:{ts}:t>){where}. Tiens toi prêt ! UwU{link}", _logger, $"reminder of session {session.Id}");
    }

    // About an hour before a session with room left, a DM to whoever is still on « Peut-être »: pick
    // a side. Nobody asked for it, so silence mode holds it back (the flag stays unset, and the window
    // closes on its own). The flag is set before the DMs: a crash costs the nudge, never a second one.
    private async Task NudgeAsync(IServiceProvider services, SessionEvent session)
    {
        if (_silence.IsSilent(session.GuildId)) return;
        await services.GetRequiredService<EventService>().MarkMaybeNudgeSentAsync(session.Id);

        var line = _picker.Format(BotResponses.SessionMaybeNudgeLines, Format.Sanitize(session.Title),
            $"<t:{session.ScheduledAt.ToUnixTimeSeconds()}:R>", MessageFormat.Link(session));
        foreach (var maybe in session.Participants.Where(p => p.Status == ParticipantStatus.Maybe))
            await BotChat.DmAsync(_client, maybe.UserId, line, _logger, $"« peut-être » nudge of session {session.Id}");
    }

    // A session card moves on (En cours -> Terminée), its buttons gone once it starts.
    private async Task MoveOnAsync(IServiceProvider services, SessionEvent session)
    {
        var phase = session.PhaseAt(DateTimeOffset.UtcNow);
        if (_client.GetGuild(session.GuildId) is { } guild) await services.GetRequiredService<PostedCards>().RedrawAsync(guild, session);
        await services.GetRequiredService<EventService>().SetRenderedPhaseAsync(session.Id, phase);
    }

    // Polls and votes close on their own at their deadline (Poll.ClosesAt: EndsAt, or the old
    // two-day lifetime on rows from before deadlines existed). Closed before the card is redrawn: a
    // failure up to there leaves the poll open, for the next pass.
    private async Task ClosePollAsync(IServiceProvider services, Poll poll)
    {
        await services.GetRequiredService<PollService>().ClosePollAsync(poll.Id);
        poll.IsClosed = true;
        if (_client.GetGuild(poll.GuildId) is { } guild) await services.GetRequiredService<PostedCards>().RedrawAsync(guild, poll);
        // Her own weekend poll (WeekendPollService) has its own lines, and plans its clear
        // winner herself; everyone else's result goes to its organiser.
        if (poll.OrganizerId == _client.CurrentUser.Id)
            await AnnounceOwnPollAsync(poll, services);
        else
            await AnnounceResultAsync(poll);
    }

    // Someone's poll or vote reached its deadline: she says what won, as a reply to the card,
    // pinging its organiser and nobody else. A command set it up, so silence mode doesn't hold
    // it back. Swallows its own failures: the close is already written.
    private async Task AnnounceResultAsync(Poll poll)
    {
        if (poll.MessageId == 0) return;

        try
        {
            if (_client.GetGuild(poll.GuildId)?.GetTextChannel(poll.ChannelId) is not { } channel) return;

            var title = Format.Sanitize(poll.Title);
            var organizer = $"<@{poll.OrganizerId}>";
            var winners = PollRules.Leaders(poll);
            // A date poll's slots already past can't become a session: only the future ones count.
            if (poll.Kind == PollKind.DateSlots)
            {
                var now = DateTimeOffset.UtcNow;
                winners = winners.Where(o => o.ScheduledAt > now).ToList();
            }

            string line;
            MessageComponent? plan = null;
            if (winners.Count == 0)
                line = _picker.Format(BotResponses.PollClosedEmptyLines, organizer, title);
            else
            {
                var named = winners.Select(o => PollCards.OptionText(poll, o)).ToList();
                var result = named.Count == 1 ? named[0] : $"égalité entre {FrenchText.JoinAnd(named)}";
                var pool = poll.Kind == PollKind.DateSlots ? BotResponses.PollClosedSlotLines : BotResponses.VoteClosedResultLines;
                line = _picker.Format(pool, organizer, title, result);
                // A date that won can become a session from right here, without scrolling back to the card.
                if (poll.Kind == PollKind.DateSlots && poll.SessionEventId is null) plan = PollCards.PlanButton(poll.Id);
            }

            var reference = new MessageReference(poll.MessageId, poll.ChannelId, poll.GuildId, failIfNotExists: false);
            await BotChat.PostWithTypingAsync(channel, line, _logger, "poll result",
                new AllowedMentions { UserIds = new List<ulong> { poll.OrganizerId } }, reference, plan);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to announce the result of poll {PollId}.", poll.Id);
        }
    }

    // Her weekend poll just closed. One evening won alone (WeekendPoll.MinVotesForSession votes at
    // least): she creates the session herself and says so. Otherwise she says which evening(s) won,
    // with a « Créer une session » button that anyone who voted for one may use, or sulks that
    // nobody voted. Only future slots count, like the button. Swallows its own failures: the close
    // is already written, and a missing line is the worst case.
    private async Task AnnounceOwnPollAsync(Poll poll, IServiceProvider scoped)
    {
        if (poll.MessageId == 0) return;

        try
        {
            if (_client.GetGuild(poll.GuildId) is not { } guild || guild.GetTextChannel(poll.ChannelId) is not { } channel) return;

            var now = DateTimeOffset.UtcNow;
            var reference = new MessageReference(poll.MessageId, poll.ChannelId, poll.GuildId, failIfNotExists: false);

            if (await CreateWeekendSessionAsync(poll, guild, channel, scoped, now) is { } session)
            {
                var slot = $"<t:{session.ScheduledAt.ToUnixTimeSeconds()}:F>";
                var made = _picker.Format(BotResponses.WeekendPollSessionLines, slot, MessageFormat.Link(session));
                await BotChat.PostWithTypingAsync(channel, made, _logger, "weekend session", AllowedMentions.None, reference);
                return;
            }

            var future = poll.Options.Where(o => o.ScheduledAt > now).ToList();
            int max = future.Count == 0 ? 0 : future.Max(o => o.Votes.Count);

            string line;
            MessageComponent? plan = null;
            if (max == 0)
            {
                line = _picker.Pick(BotResponses.WeekendPollDeadLines);
            }
            else
            {
                var slots = string.Join(" ou ", future
                    .Where(o => o.Votes.Count == max)
                    .OrderBy(o => o.ScheduledAt)
                    .Select(o => $"<t:{o.ScheduledAt.ToUnixTimeSeconds()}:F>"));
                line = _picker.Format(BotResponses.WeekendPollResultLines, slots);
                if (poll.SessionEventId is null) plan = PollCards.PlanButton(poll.Id);
            }

            await BotChat.PostWithTypingAsync(channel, line, _logger, "weekend poll result", AllowedMentions.None, reference, plan);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to announce the result of poll {PollId}.", poll.Id);
        }
    }

    // The session her weekend poll's clear winner becomes: hers to organise (staff manage it), a
    // Game of the default length, unlimited places, every voter for that evening on it as
    // « peut-être » (no DM). Null when there is no clear winner, a session was already made from the
    // poll or sits at that slot, or the card can't be posted (the session is then removed, and the
    // poll keeps its button). The close is written before this runs and is never retried, so a
    // crash here costs the session, never a second one.
    private async Task<SessionEvent?> CreateWeekendSessionAsync(
        Poll poll, SocketGuild guild, ITextChannel channel, IServiceProvider scoped, DateTimeOffset now)
    {
        if (poll.SessionEventId is not null) return null;
        if (PollRules.ClearWinner(poll, now, WeekendPoll.MinVotesForSession) is not { } winner) return null;

        var events = scoped.GetRequiredService<EventService>();
        var polls = scoped.GetRequiredService<PollService>();
        var cards = scoped.GetRequiredService<PostedCards>();

        var at = winner.ScheduledAt;
        if ((await events.GetActiveEventsAsync(guild.Id)).Any(e => e.ScheduledAt == at)) return null;

        var session = await events.CreateEventAsync(
            guildId: guild.Id,
            channelId: channel.Id,
            organizerId: _client.CurrentUser.Id,
            title: WeekendPoll.SessionTitle(at),
            category: SessionCategory.Game,
            scheduledAt: at,
            maxPlayers: 0,
            participants: PollRules.VotersAt(poll, at));
        if (await cards.PublishAsync(guild, channel, session) is not null) return null;

        await polls.SetSessionAsync(poll.Id, session.Id);
        poll.SessionEventId = session.Id;
        await cards.RedrawAsync(guild, poll, MessageFormat.Link(session));
        _logger.LogInformation("Weekend poll {PollId} became session {EventId}.", poll.Id, session.Id);
        return session;
    }

    // /tonight calls whose evening is over close at midnight Paris. Five minutes late is fine for
    // that, so it rides this loop. The close is claimed before the card is redrawn: a failed edit
    // leaves a closed call whose buttons say so when clicked.
    private async Task CloseTonightAsync(IServiceProvider services, TonightCall call)
    {
        if (!await services.GetRequiredService<TonightService>().ClaimCloseAsync(call.Id)) return;
        call.Closed = true;
        if (_client.GetGuild(call.GuildId) is { } guild) await services.GetRequiredService<PostedCards>().RedrawAsync(guild, call);
    }

    // Weekly series: each occurrence is posted as an ordinary session, LeadDays before it, in the
    // series' channel. A command set it up, so silence mode doesn't hold it back. The session and
    // the series' LastOccurrence land in one save (EventService.CreateOccurrenceAsync), and a unique
    // index on (series, slot) backs it up: a restart mid-pass can't post one twice. A card that fails
    // to post is undone and retried next pass; a channel that is gone stops the series.
    private async Task PostOccurrenceAsync(IServiceProvider services, RecurringSession series)
    {
        var now = DateTimeOffset.UtcNow;
        var next = Recurrence.NextOccurrence(series, now);
        if (!Recurrence.DueToPost(next, now, series.LeadDays)) return;

        // Not in the cache yet (a guild still loading): try again next pass.
        if (_client.GetGuild(series.GuildId) is not { } guild) return;
        var events = services.GetRequiredService<EventService>();
        if (guild.GetTextChannel(series.ChannelId) is not { } channel)
        {
            await events.StopSeriesAsync(series.Id);
            _logger.LogWarning("Weekly series {SeriesId} stopped: its channel {ChannelId} is gone.", series.Id, series.ChannelId);
            return;
        }

        var previous = series.LastOccurrence;
        if (await events.CreateOccurrenceAsync(series.Id, next) is not { } session) return;
        try
        {
            await services.GetRequiredService<PostedCards>().PostAsync(guild, channel, session);
            _logger.LogInformation("Weekly series {SeriesId} posted session {EventId}.", series.Id, session.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Weekly series {SeriesId}: card not posted; retrying next pass.", series.Id);
            await events.UndoOccurrenceAsync(series.Id, session.Id, previous);
        }
    }
}
