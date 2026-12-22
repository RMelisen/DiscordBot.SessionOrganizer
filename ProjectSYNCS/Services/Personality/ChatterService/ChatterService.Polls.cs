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

    // « je vote pizza »: the options of one open poll they name.
    private async Task<bool> VoteAsync(SocketUserMessage message, ChatPath path)
    {
        if (ChatActions.ReadUnvote(message.Content ?? string.Empty) is { } takeBack) return await UnvoteAsync(message, path, takeBack);
        if (ChatActions.ReadVote(message.Content ?? string.Empty) is not { } said) return false;
        var now = DateTimeOffset.UtcNow;
        await using var scope = _services.CreateAsyncScope();

        var open = await OpenPollsAsync(scope.ServiceProvider, message, now, _ => true);
        if (open.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Vote, _picker.Pick(BotResponses.NoOpenVoteLines), "a vote with none open");
        return await PickPollAsync(message, path, open, said, now) is { } match
            ? await CastVoteAsync(message, path, scope.ServiceProvider, open.First(p => p.Id == match.PollId), match, now)
            : true;
    }

    // « retire mon vote (pour pizza) »: among the open polls they voted in, the options named, or all their
    // votes when there is only one such poll.
    private async Task<bool> UnvoteAsync(SocketUserMessage message, ChatPath path, string said)
    {
        var now = DateTimeOffset.UtcNow;
        var me = message.Author.Id;
        await using var scope = _services.CreateAsyncScope();

        var mine = await OpenPollsAsync(scope.ServiceProvider, message, now, p => p.Options.Any(o => o.Votes.Any(v => v.UserId == me)));
        if (mine.Count == 0)
            return await ReplyActionAsync(message, path, RequestTopic.Vote, _picker.Pick(BotResponses.NoVoteToRemoveLines), "no vote to take back");

        PollPick.Match? named = null;
        if (said.Length > 0)
        {
            named = await PickPollAsync(message, path, mine, said, now);
            if (named is null) return true;
        }
        else if (mine.Count > 1) return await AskWhichPollAsync(message, path, mine);

        return await ChangeVotesAsync(message, path, scope.ServiceProvider, named?.PollId ?? mine[0].Id, now,
            new VoteWords(BotResponses.UnvoteLines, "Tu n'avais pas voté pour ça. Rien à retirer.", "a vote taken back from chat"),
            (_, before) =>
            {
                var taken = named is null ? before : before.Intersect(named.OptionIds).ToList();
                return (before.Except(taken).ToList(), taken);
            });
    }

    // Already theirs says so; a single-choice poll moves the vote.
    private async Task<bool> CastVoteAsync(SocketUserMessage message, ChatPath path, IServiceProvider sp, Poll poll,
        PollPick.Match match, DateTimeOffset now)
    {
        if (poll.SingleChoice && match.OptionIds.Count > 1)
            return await ReplyActionAsync(message, path, RequestTopic.Vote,
                "Ce vote n'accepte qu'un seul choix. Choisis-en un.", "several options on a single-choice poll");

        return await ChangeVotesAsync(message, path, sp, poll.Id, now,
            new VoteWords(BotResponses.VoteCastLines, _picker.Pick(BotResponses.VoteAlreadyLines), "a vote from chat"),
            (fresh, before) =>
            {
                var counted = match.OptionIds.All(before.Contains) && (!fresh.SingleChoice || before.Count == 1);
                return (fresh.SingleChoice ? match.OptionIds.ToList() : before.Union(match.OptionIds).ToList(),
                    counted ? [] : match.OptionIds.ToList());
            });
    }

    // The open polls of this server, or, under a poll's card, that one only.
    private static async Task<List<Poll>> OpenPollsAsync(IServiceProvider sp, SocketUserMessage message, DateTimeOffset now,
        Func<Poll, bool> where)
    {
        var guildId = ((SocketGuildChannel)message.Channel).Guild.Id;
        var open = (await sp.GetRequiredService<PollService>().GetActivePollsAsync(guildId))
            .Where(p => PollRules.IsOpen(p, now) && where(p)).ToList();
        return message.ReferencedMessage is { } replied && open.FirstOrDefault(p => p.MessageId == replied.Id) is { } under
            ? [under] : open;
    }

    // The one poll among these whose options they named. Null when there is none, or several: said already.
    private async Task<PollPick.Match?> PickPollAsync(SocketUserMessage message, ChatPath path, List<Poll> polls, string said,
        DateTimeOffset now)
    {
        var matches = PollPick.Find(said, polls.Select(CandidateOf).ToList(), now);
        if (matches is [var only]) return only;
        if (matches.Count == 0)
            await ReplyActionAsync(message, path, RequestTopic.Vote,
                _picker.Format(BotResponses.VoteNoMatchLines, $"« {Discord.Format.Sanitize(said)} »"), "a vote matching nothing");
        else await AskWhichPollAsync(message, path, polls.Where(p => matches.Any(m => m.PollId == p.Id)));
        return null;
    }

    // The answer once their votes changed ({0} the options, {1} the poll), the one when nothing did, and
    // what the log calls it.
    private sealed record VoteWords(string[] Changed, string Nothing, string What);

    // Their votes on one poll, changed under its lock like a click on its card. `change` gets the poll and
    // their votes as they are now, and gives their votes from then on and the options the change is about
    // (none: nothing to change). The card is redrawn, and « annule ça » puts them back (ChatUndo).
    private async Task<bool> ChangeVotesAsync(SocketUserMessage message, ChatPath path, IServiceProvider sp, int pollId,
        DateTimeOffset now, VoteWords words, Func<Poll, List<int>, (List<int> Votes, List<int> About)> change)
    {
        var guild = ((SocketGuildChannel)message.Channel).Guild;
        var me = message.Author.Id;
        var polls = sp.GetRequiredService<PollService>();
        List<int> before, about;
        Poll updated;
        using (await sp.GetRequiredService<SchedulingLocks>().Polls.AcquireAsync(pollId))
        {
            if (await polls.GetPollWithVotesAsync(pollId) is not { } fresh || !PollRules.IsOpen(fresh, now))
                return await ReplyActionAsync(message, path, RequestTopic.Vote, "Ce vote vient d'être clôturé.", $"{words.What}, just closed");
            before = fresh.Options.Where(o => o.Votes.Any(v => v.UserId == me)).Select(o => o.Id).ToList();
            (var votes, about) = change(fresh, before);
            if (about.Count == 0)
                return await ReplyActionAsync(message, path, RequestTopic.Vote, words.Nothing, $"{words.What}, nothing to change");
            try
            {
                if (await polls.SetVotesAsync(pollId, me, message.Author.Username, votes) is not { } saved) return false;
                updated = saved;
            }
            catch (DbUpdateException ex)
            {
                // The unique index on (option, person): a click that raced this. Already counted.
                _logger.LogInformation(ex, "Chat vote on poll {PollId} by {UserId} raced a click.", pollId, me);
                return await ReplyActionAsync(message, path, RequestTopic.Vote, words.Nothing, $"{words.What}, raced by a click");
            }
            await sp.GetRequiredService<PostedCards>().RedrawAsync(guild, updated);
        }

        var options = updated.Options.Where(o => about.Contains(o.Id)).Select(o => PollCards.OptionText(updated, o));
        var line = _picker.Format(words.Changed, FrenchText.JoinAnd(options.ToList()), $"**{Discord.Format.Sanitize(updated.Title)}**");
        if (MessageFormat.Link(updated) is { Length: > 0 } link) line += $"\n-# {link}";
        var sent = await ReplyActionSentAsync(message, path, RequestTopic.Vote, line, words.What);
        _undo.Record(me, new UndoVote(DateTimeOffset.UtcNow, sent?.Id ?? 0, guild.Id, pollId, before, updated.Title));
        return true;
    }

    private Task<bool> AskWhichPollAsync(SocketUserMessage message, ChatPath path, IEnumerable<Poll> polls)
    {
        var list = polls.Take(5).Select(p => $"- **{Discord.Format.Sanitize(p.Title)}** {MessageFormat.Link(p)}".TrimEnd());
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
                    await CastVoteAsync(message, ChatPath.Reply, sp, poll, match, now);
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
        var line = _picker.Format(BotResponses.SlotsOfferLines, $"**{Discord.Format.Sanitize(ask.Title)}**") + "\n" + slots;
        var components = new ComponentBuilder()
            .WithButton("Lancer le sondage", $"chatreq:when:{id}", ButtonStyle.Success, new Emoji("📅")).Build();
        return await SendActionAsync(message, path, RequestTopic.Slots, line, components);
    }
}
