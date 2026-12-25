using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

// « et Luca ? », « pourquoi ? » right after one of her answers (Helpers/Personality/FollowOn): she remembers what
// the answer was about, a minute for the person she gave it to (ChatListening), longer for a reply to it.
internal sealed partial class ChatterService
{
    // What her recent answers were about, by message: a reply to one says which it means, however old and
    // whoever asks. In memory, a restart forgets it by design.
    private readonly BoundedMap<ulong, AnswerTopic> _topics = new(300);

    // What an answer is about when its pick doesn't say: « pourquoi ? » fits nearly anything she says. Not a
    // condolence, nor Papa's hurt: there, a quip would be the wrong answer.
    private static AnswerTopic? TopicOf(IntentPick pick)
    {
        if (pick.Topic is { } topic) return topic;
        if (pick.Kind == AnswerKinds.PapaMean || pick.Kind == AnswerKinds.PapaDig
            || pick.Kind == AnswerKinds.Intent(ChatIntent.Grief) || pick.Kind == AnswerKinds.Intent(ChatIntent.Down)) return null;
        return pick.Kind == AnswerKinds.Intent(ChatIntent.DoYouLoveMe) || pick.Kind == AnswerKinds.Intent(ChatIntent.Love)
            ? new AnswerTopic(AnswerTopicKind.Love)
            : AnswerTopic.Other;
    }

    // The answer a message picks up from: the one it replies to, else her last one to this person, or to anyone
    // there when it is said to her (`toHer`). A reply to someone else is about what they said.
    private AnswerTopic? TopicBefore(SocketUserMessage message, bool toHer)
    {
        if (message.ReferencedMessage is { } replied)
            return replied.Author.Id == _client.CurrentUser.Id && _topics.TryGet(replied.Id, out var topic) ? topic : null;
        var now = DateTimeOffset.UtcNow;
        return toHer
            ? _listening.Nearest(message.Channel.Id, message.Author.Id, now)
            : _listening.About(message.Channel.Id, message.Author.Id, now).Topic;
    }

    private (FollowOnPlan Plan, AnswerTopic Topic, FollowOnAsk Ask)? ReadFollowOn(SocketUserMessage message, bool toHer)
    {
        if (TopicBefore(message, toHer) is not { } topic) return null;
        if (MessageCues.ReadFollowOn(message.Content ?? string.Empty, _client.CurrentUser.Id, DateTimeOffset.UtcNow) is not { } ask) return null;
        var guild = (message.Channel as SocketGuildChannel)?.Guild;
        // The plan compares several sides: the members are read once, and only if a side is a typed name.
        List<MemberName.Candidate>? members = null;
        ulong? Member(string side) =>
            guild is not null && MemberName.Match(side, members ??= Candidates(guild), cut: false) is { Count: 1 } found ? found[0] : null;
        return FollowOn.Plan(ask, topic, message.Author.Id, Member) is { } plan ? (plan, topic, ask) : null;
    }

    // Whether a message without her name still follows her last answer: nobody else has spoken since, it is asked,
    // and whoever it names is someone she knows where that matters (two of that name, and she asks which).
    private bool PicksUp(SocketUserMessage message)
    {
        if (!_listening.About(message.Channel.Id, message.Author.Id, DateTimeOffset.UtcNow).Alone) return false;
        if (ReadFollowOn(message, toHer: false) is not var (plan, _, ask) || ask is { Kind: FollowOnKind.And, Asked: false }) return false;
        if (!ask.Names(message.MentionedUsers.Select(u => u.Id).Where(id => id != _client.CurrentUser.Id))) return false;
        return plan is not { Answer: FollowOnAnswer.Stats or FollowOnAnswer.Session, A.Length: > 0 }
               || MembersNamed((message.Channel as SocketGuildChannel)?.Guild, plan.A).Count > 0;
    }

    // Answers a follow-up; false when it is none, and the message goes on down its path. Costs no patience, but
    // an ended conversation stays ended (never said by name: that path keeps no count).
    private async Task<bool> TryFollowOnAsync(SocketUserMessage message, ChatPath path, string name, string weekday)
    {
        if (ReadFollowOn(message, toHer: path is ChatPath.Name or ChatPath.Mention) is not var (plan, topic, ask)) return false;
        var kind = ask.Kind == FollowOnKind.Why ? AnswerKinds.FollowOnWhy : AnswerKinds.FollowOnAnd;
        var guild = (message.Channel as SocketGuildChannel)?.Guild;
        var fromRecords = plan.Answer is FollowOnAnswer.Stats or FollowOnAnswer.Session;
        IntentPick? pick = null;
        if (fromRecords ? guild is null : (pick = FollowOnPick(plan, topic, message)) is null) return false;

        if (path != ChatPath.Name && await StreakGateAsync(message, path, name, weekday, wears: false)) return true;
        _logger.LogInformation("{Name} picked up from her last answer — {Answer}.", name, plan.Answer);
        if (fromRecords)
        {
            Background.Run(_logger, "answer a follow-up from the records",
                () => ReplyFromRecordsAsync(plan, topic, message, path, guild!, name, weekday));
            return true;
        }
        Count(message, path, kind);
        await SendPickAsync(message, pick!.Value, name, weekday, $"follow-up ({plan.Answer})");
        return true;
    }

    private IntentPick? FollowOnPick(FollowOnPlan plan, AnswerTopic topic, SocketUserMessage message)
    {
        var asker = message.Author.Id;
        return plan.Answer switch
        {
            FollowOnAnswer.Opinion => OpinionPick(plan.A, asker),
            FollowOnAnswer.RateMe => RateMePick(asker),
            FollowOnAnswer.Prefer => PreferPick(plan.A, plan.B, asker),
            FollowOnAnswer.Sides => SidesPick(plan.A, plan.B, asker),
            FollowOnAnswer.Choice => ChoicePick(plan.A, plan.B),
            FollowOnAnswer.YesNo => YesNoPick(),
            FollowOnAnswer.Ship => TryShip(new ShipPair(plan.A, plan.B), message, out var ship) ? ship : null,
            FollowOnAnswer.BestMatch => TryShip(new ShipPair("moi", "", ShipAskKind.BestMatch), message, out var match) ? match : null,
            FollowOnAnswer.BlameAlso => new IntentPick(BotResponses.BlameAlsoLines, Named(plan.A), string.Empty, QuotedMentions, AnswerKinds.FollowOnAnd)
                { Topic = new AnswerTopic(AnswerTopicKind.Blame, plan.A) },
            _ => WhyPick(topic, plan.Answer == FollowOnAnswer.WhyAgain, asker),
        };
    }

    // « pourquoi ? », from what the answer was about. Papa's are never one too many.
    private IntentPick WhyPick(AnswerTopic topic, bool again, ulong asker)
    {
        var feeling = topic.A.Length > 0 ? Verdicts.Feeling(topic.A, asker, _client.CurrentUser.Id) : RateFeeling.Meh;
        var (pool, a, b) = topic.Kind switch
        {
            AnswerTopicKind.Opinion when feeling == RateFeeling.Solemn => (BotResponses.WhyOpinionLines[feeling], "", ""),
            _ when again => (asker == OwnerId ? BotResponses.OwnerWhyLines : BotResponses.WhyAgainLines, "", ""),
            AnswerTopicKind.Prefer or AnswerTopicKind.Sides or AnswerTopicKind.Choice when feeling == RateFeeling.Herself =>
                (BotResponses.WhyOpinionLines[feeling], "", ""),
            AnswerTopicKind.Opinion => (BotResponses.WhyOpinionLines[feeling], Named(topic.A), ""),
            AnswerTopicKind.Sides when topic.B.Length > 0 => (BotResponses.WhyChosenLines, SideName(topic.A, asker), SideName(topic.B, asker)),
            AnswerTopicKind.Prefer or AnswerTopicKind.Choice => (BotResponses.WhyChosenLines, Named(topic.A), Named(topic.B)),
            AnswerTopicKind.Ship => (BotResponses.WhyShipLines, "", ""),
            AnswerTopicKind.YesNo => (BotResponses.WhyYesNoLines, "", ""),
            AnswerTopicKind.Blame => (BotResponses.WhyBlameLines, Named(topic.A), ""),
            _ => (asker == OwnerId ? BotResponses.OwnerWhyLines : BotResponses.WhyLines, "", ""),
        };
        return new IntentPick(pool, a, b, QuotedMentions, AnswerKinds.FollowOnWhy) { Topic = topic with { Whys = topic.Whys + 1 } };
    }

    // A side as she quotes it: a lone tag stays a pill, words go in « » (once), sanitised.
    private static string Named(string side) =>
        side.StartsWith('«') || side.StartsWith("<@") && side.IndexOf('>') == side.Length - 1 ? side : $"« {Discord.Format.Sanitize(side)} »";

    // The humans on the server a tag or a typed name may mean; none in a DM.
    private static IReadOnlyList<ulong> MembersNamed(SocketGuild? guild, string side)
    {
        if (guild is null) return [];
        if (MentionUtils.TryParseUser(side, out var id)) return guild.GetUser(id) is { IsBot: false } ? [id] : [];
        return MemberName.Match(side, Candidates(guild));
    }

    private static ulong? MemberNamed(SocketGuild? guild, string side) =>
        MembersNamed(guild, side) is { Count: 1 } found ? found[0] : null;

    // « et Luca ? » after someone's numbers, « et samedi ? », « et Luca ? » after a session: read off the gateway
    // handler, like the answers they follow. A read that fails gets her answer to any question.
    private async Task ReplyFromRecordsAsync(
        FollowOnPlan plan, AnswerTopic topic, SocketUserMessage message, ChatPath path, SocketGuild guild, string name, string weekday)
    {
        string line;
        var next = topic;
        try
        {
            await using var scope = _services.CreateAsyncScope();
            var who = plan.A.Length > 0 ? MemberNamed(guild, plan.A) : null;
            if (plan.A.Length > 0 && who is null)
                line = _picker.Format(BotResponses.FollowOnWhoLines, name, weekday, Named(plan.A));
            else if (plan.Answer == FollowOnAnswer.Stats)
            {
                next = topic with { Stats = plan.Stats ?? topic.Stats, Whys = 0 };
                line = TheirStatsLine(await scope.ServiceProvider.GetRequiredService<RecapService>().GetAsync(guild.Id, who!.Value, StatsPeriod.AllTime),
                    next.Stats, who.Value, message.Author.Id, name, weekday);
            }
            else
                (line, next) = SessionLine(await scope.ServiceProvider.GetRequiredService<EventService>().GetUpcomingOrRunningAsync(guild.Id),
                    plan, topic, who, message.Author.Id, guild.Id, name, weekday);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read the records for a follow-up from {UserId}.", message.Author.Id);
            line = _picker.Format(BotResponses.IntentLines[ChatIntent.Question], name, weekday);
        }
        Count(message, path, AnswerKinds.FollowOnAnd);
        await ReplyWithTypingAsync(message, line, $"follow-up ({plan.Answer})", AllowedMentions.None, next);
    }

    // Their own numbers when it is them, else what /recap shows anyone of that person.
    private string TheirStatsLine(RecapStats stats, MyStatsTopic about, ulong who, ulong asker, string name, string weekday)
    {
        if (who == asker) return MyStatsLine(stats, about, name, weekday);
        return MyStats.Said(stats, about) is { } said
            ? _picker.Format(BotResponses.TheirStatsLines[about], name, weekday, $"<@{who}>", said)
            : _picker.Format(BotResponses.TheirStatsEmptyLines, name, weekday, $"<@{who}>");
    }

    // The session on another day or after that one, or whether someone comes to it. Titles are sanitised, and the
    // reply goes out with mentions off.
    private (string Line, AnswerTopic Next) SessionLine(
        List<SessionEvent> sessions, FollowOnPlan plan, AnswerTopic topic, ulong? who, ulong asker, ulong guildId, string name, string weekday)
    {
        static string Title(SessionEvent s) => $"« {Discord.Format.Sanitize(s.Title)} »";

        var id = who is not null
            ? sessions.Find(s => s.Id == topic.SessionId)?.Id
            : FollowOn.SessionAt(sessions.Select(s => (s.Id, s.ScheduledAt)).ToList(), topic.SessionId, plan.B, DateTimeOffset.UtcNow);
        if (sessions.Find(s => s.Id == id) is not { } session)
            return (_picker.Format(BotResponses.SessionNoOtherLines, name, weekday), topic);

        if (who is not null)
        {
            var call = session.Participants.Find(p => p.UserId == who)?.Status switch
            {
                ParticipantStatus.Joined => RollCall.In,
                ParticipantStatus.Maybe => RollCall.Maybe,
                _ => RollCall.NotListed,
            };
            var pools = who == asker ? BotResponses.SessionRosterYouLines : BotResponses.SessionRosterLines;
            return (_picker.Format(pools[call], name, weekday, $"<@{who}>", Title(session)), topic);
        }

        var unix = session.ScheduledAt.ToUnixTimeSeconds();
        return (_picker.Format(BotResponses.SessionOtherLines, name, weekday,
                $"{Title(session)}, <t:{unix}:F> (<t:{unix}:R>)", RosterOf(session, guildId)),
            topic with { SessionId = session.Id, Whys = 0 });
    }
}
