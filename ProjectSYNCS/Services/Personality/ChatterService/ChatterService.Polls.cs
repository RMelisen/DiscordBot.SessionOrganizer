using Discord;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using Poll = ProjectSYNCS.Models.Poll;

namespace ProjectSYNCS.Services;

internal sealed partial class ChatterService
{
    // ---- Polls asked in chat: « je vote pizza », « trouve un créneau pour un valo » ---------------
    // A vote is cast at once, like a click on the card (its lock, its rules, the card redrawn), when
    // what they said names options of one open poll (PollPick); under a poll's card, that poll only.
    // It can be taken back (« annule ça »). A /when poll is offered behind a green button that
    // publishes it here (`chatreq:when:`).

    private static string PollLink(Poll poll) =>
        poll.MessageId == 0 ? string.Empty : $"https://discord.com/channels/{poll.GuildId}/{poll.ChannelId}/{poll.MessageId}";

    private async Task<bool> VoteAsync(SocketUserMessage message, ChatPath path)
    {
        var guild = ((SocketGuildChannel)message.Channel).Guild;
        if (ChatActions.ReadUnvote(message.Content ?? string.Empty) is { } takeBack) return await UnvoteAsync(message, path, guild, takeBack);
        if (ChatActions.ReadVote(message.Content ?? string.Empty) is not { } said) return false;
        var now = DateTimeOffset.UtcNow;
        await using var scope = _services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var polls = sp.GetRequiredService<PollService>();

        var open = (await polls.GetActivePollsAsync(guild.Id, PollKind.Text))
            .Concat(await polls.GetActivePollsAsync(guild.Id, PollKind.DateSlots))
            .Where(p => PollRules.IsOpen(p, now)).ToList();
        if (open.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Vote, _picker.Pick(BotResponses.NoOpenVoteLines), "a vote with none open");
        // Under a poll's card: that poll only.
        if (message.ReferencedMessage is { } replied && open.FirstOrDefault(p => p.MessageId == replied.Id) is { } under)
            open = new List<Poll> { under };

        var candidates = open.Select(CandidateOf).ToList();
        var matches = PollPick.Find(said, candidates, now);
        if (matches.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Vote,
                string.Format(_picker.Pick(BotResponses.VoteNoMatchLines), $"« {Discord.Format.Sanitize(said)} »"), "a vote matching nothing");
        if (matches.Count > 1) return await AskWhichPollAsync(message, path, open.Where(p => matches.Any(m => m.PollId == p.Id)));

        return await CastVoteAsync(message, path, guild, sp, open.First(p => p.Id == matches[0].PollId), matches[0], now);
    }

    // The vote itself, under the poll's lock like a click: already theirs says so; a single-choice
    // poll moves the vote; the card is redrawn and the vote can be taken back (ChatUndo).
    private async Task<bool> CastVoteAsync(SocketUserMessage message, ChatPath path, SocketGuild guild, IServiceProvider sp,
        Poll poll, PollPick.Match match, DateTimeOffset now)
    {
        var polls = sp.GetRequiredService<PollService>();
        if (poll.SingleChoice && match.OptionIds.Count > 1)
            return await ReplyActionAsync(message, path, RequestTopic.Vote,
                "Ce vote n'accepte qu'un seul choix. Choisis-en un.", "several options on a single-choice poll");

        var locks = sp.GetRequiredService<SchedulingLocks>();
        var cards = sp.GetRequiredService<CardUpdater>();
        List<int> before;
        Poll updated;
        using (await locks.Polls.AcquireAsync(poll.Id))
        {
            if (await polls.GetPollWithVotesAsync(poll.Id) is not { } fresh || !PollRules.IsOpen(fresh, now))
                return await ReplyActionAsync(message, path, RequestTopic.Vote, "Ce vote vient d'être clôturé.", "a vote just closed");
            before = fresh.Options.Where(o => o.Votes.Any(v => v.UserId == message.Author.Id)).Select(o => o.Id).ToList();
            if (match.OptionIds.All(before.Contains) && (!fresh.SingleChoice || before.Count == 1))
                return await ReplyActionAsync(message, path, RequestTopic.Vote, _picker.Pick(BotResponses.VoteAlreadyLines),
                    "a vote already counted");
            var wanted = fresh.SingleChoice ? match.OptionIds.ToList() : before.Union(match.OptionIds).ToList();
            try
            {
                if (await polls.SetVotesAsync(poll.Id, message.Author.Id, message.Author.Username, wanted) is not { } saved)
                    return false;
                updated = saved;
            }
            catch (DbUpdateException ex)
            {
                // The unique index on (option, person): a click that raced this. Already counted.
                _logger.LogInformation(ex, "Duplicate chat vote on poll {PollId} by {UserId}.", poll.Id, message.Author.Id);
                return await ReplyActionAsync(message, path, RequestTopic.Vote, _picker.Pick(BotResponses.VoteAlreadyLines),
                    "a vote raced a click");
            }
            await cards.RedrawPollAsync(guild, updated);
        }

        var picked = updated.Options.Where(o => match.OptionIds.Contains(o.Id)).Select(o => PollCards.OptionText(updated, o)).ToList();
        var named = picked.Count == 1 ? picked[0] : string.Join(", ", picked.Take(picked.Count - 1)) + " et " + picked[^1];
        var line = string.Format(_picker.Pick(BotResponses.VoteCastLines), named, $"**{Discord.Format.Sanitize(updated.Title)}**");
        if (PollLink(updated) is { Length: > 0 } link) line += $"\n-# {link}";
        var sent = await ReplyActionSentAsync(message, path, RequestTopic.Vote, line, "a vote from chat");
        _undo.Record(message.Author.Id, new UndoVote(DateTimeOffset.UtcNow, sent?.Id ?? 0, guild.Id, poll.Id, before, updated.Title));
        return true;
    }

    // « retire mon vote (pour pizza) »: among the open polls they voted in (under a card, that one),
    // the options named, or all their votes when there is only one such poll. Under the poll's lock,
    // the card redrawn, undoable like a vote.
    private async Task<bool> UnvoteAsync(SocketUserMessage message, ChatPath path, SocketGuild guild, string said)
    {
        var now = DateTimeOffset.UtcNow;
        var me = message.Author.Id;
        await using var scope = _services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var polls = sp.GetRequiredService<PollService>();
        var mine = (await polls.GetActivePollsAsync(guild.Id, PollKind.Text))
            .Concat(await polls.GetActivePollsAsync(guild.Id, PollKind.DateSlots))
            .Where(p => PollRules.IsOpen(p, now) && p.Options.Any(o => o.Votes.Any(v => v.UserId == me))).ToList();
        if (message.ReferencedMessage is { } replied && mine.FirstOrDefault(p => p.MessageId == replied.Id) is { } under)
            mine = new List<Poll> { under };
        if (mine.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Vote, _picker.Pick(BotResponses.NoVoteToRemoveLines), "no vote to take back");

        Poll poll;
        IReadOnlyCollection<int>? remove = null;
        if (said.Length > 0)
        {
            var matches = PollPick.Find(said, mine.Select(CandidateOf).ToList(), now);
            if (matches.Count == 0)
                return await ReplyActionAsync(message, path, RequestTopic.Vote,
                    string.Format(_picker.Pick(BotResponses.VoteNoMatchLines), $"« {Discord.Format.Sanitize(said)} »"), "an unvote matching nothing");
            if (matches.Count > 1) return await AskWhichPollAsync(message, path, mine.Where(p => matches.Any(m => m.PollId == p.Id)));
            poll = mine.First(p => p.Id == matches[0].PollId);
            remove = matches[0].OptionIds;
        }
        else if (mine.Count > 1) return await AskWhichPollAsync(message, path, mine);
        else poll = mine[0];

        var locks = sp.GetRequiredService<SchedulingLocks>();
        List<int> before;
        List<int> taken;
        Poll updated;
        using (await locks.Polls.AcquireAsync(poll.Id))
        {
            if (await polls.GetPollWithVotesAsync(poll.Id) is not { } fresh || !PollRules.IsOpen(fresh, now))
                return await ReplyActionAsync(message, path, RequestTopic.Vote, "Ce vote vient d'être clôturé.", "an unvote on a closed poll");
            before = fresh.Options.Where(o => o.Votes.Any(v => v.UserId == me)).Select(o => o.Id).ToList();
            taken = remove is null ? before : before.Intersect(remove).ToList();
            if (taken.Count == 0)
                return await ReplyActionAsync(message, path, RequestTopic.Vote, "Tu n'avais pas voté pour ça. Rien à retirer.", "an unvote of nothing");
            if (await polls.SetVotesAsync(poll.Id, me, message.Author.Username, before.Except(taken).ToList()) is not { } saved) return false;
            updated = saved;
            await sp.GetRequiredService<CardUpdater>().RedrawPollAsync(guild, updated);
        }

        var names = updated.Options.Where(o => taken.Contains(o.Id)).Select(o => PollCards.OptionText(updated, o)).ToList();
        var named = names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1)) + " et " + names[^1];
        var line = string.Format(_picker.Pick(BotResponses.UnvoteLines), named, $"**{Discord.Format.Sanitize(updated.Title)}**");
        if (PollLink(updated) is { Length: > 0 } link) line += $"\n-# {link}";
        var sent = await ReplyActionSentAsync(message, path, RequestTopic.Vote, line, "a vote taken back from chat");
        _undo.Record(me, new UndoVote(DateTimeOffset.UtcNow, sent?.Id ?? 0, guild.Id, poll.Id, before, updated.Title));
        return true;
    }

    private Task<bool> AskWhichPollAsync(SocketUserMessage message, ChatPath path, IEnumerable<Poll> polls)
    {
        var list = polls.Take(5).Select(p => $"- **{Discord.Format.Sanitize(p.Title)}** {PollLink(p)}".TrimEnd());
        return ReplyActionAsync(message, path, RequestTopic.Vote,
            _picker.Pick(BotResponses.VoteWhichLines) + "\n" + string.Join('\n', list), "a vote matching several polls");
    }

    // ---- A vote under a poll's card: « samedi pour moi », « je vote pizza » ------------------------
    // Read before the card reply (ChatterService.Listening, TryCardReply): when it names options of
    // that poll, it is cast; otherwise the reply goes on as any card reply (« clique sur la carte »).
    private bool TryCardVote(SocketUserMessage message, CardRef card, Func<bool> otherwise)
    {
        if (card.Kind != CardKind.Poll || message.Channel is not SocketGuildChannel { Guild: var guild }) return false;
        if (ChatActions.ReadCardVote(message.Content ?? string.Empty) is not { } said) return false;
        _ = Task.Run(async () =>
        {
            try
            {
                var now = DateTimeOffset.UtcNow;
                await using var scope = _services.CreateAsyncScope();
                var sp = scope.ServiceProvider;
                if (await sp.GetRequiredService<PollService>().GetPollWithVotesAsync(card.Id) is { } poll
                    && poll.GuildId == guild.Id && PollRules.IsOpen(poll, now)
                    && PollPick.Find(said, new[] { CandidateOf(poll) }, now) is [var match])
                {
                    await CastVoteAsync(message, ChatPath.Reply, guild, sp, poll, match, now);
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not cast a vote replied under card {Card}.", card);
            }
            otherwise();
        });
        return true;
    }

    private static PollPick.Candidate CandidateOf(Poll p) =>
        new(p.Id, p.Kind == PollKind.DateSlots,
            p.Options.Select(o => new PollPick.Option(o.Id, o.Label, p.Kind == PollKind.DateSlots ? o.ScheduledAt : null)).ToList());

    private async Task<bool> OfferSlotsAsync(SocketUserMessage message, ChatPath path)
    {
        var ask = ChatActions.ReadSlots(message.Content ?? string.Empty, DateTimeOffset.UtcNow);
        if (ask.Slots.Count < 2)
            return await ReplyActionAsync(message, path, RequestTopic.Slots, _picker.Pick(BotResponses.SlotsWhenLines), "a /when with no slots");

        var id = _offers.Add(new ChatOffer(message.Author.Id, ask.Title, null, Array.Empty<string>(), Slots: ask.Slots));
        var slots = string.Join('\n', ask.Slots.Select(s => $"- <t:{s.ToUnixTimeSeconds()}:F>"));
        var line = string.Format(_picker.Pick(BotResponses.SlotsOfferLines), $"**{Discord.Format.Sanitize(ask.Title)}**") + "\n" + slots;
        var components = new ComponentBuilder()
            .WithButton("Lancer le sondage", $"chatreq:when:{id}", ButtonStyle.Success, new Emoji("📅")).Build();
        return await SendActionAsync(message, path, RequestTopic.Slots, line, components);
    }
}
