using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The bot's "personality": decides how to react to user messages — replies to
// the bot, @mentions, level-up announcements — and occasionally triggers the
// breakdown easter egg. Pure response logic; the canned text lives in
// BotResponses and the breakdown playback in BreakdownService.
internal sealed partial class ChatterService
{
    private readonly DiscordSocketClient _client;
    private readonly BreakdownService _breakdown;
    private readonly AvailabilityService _availability;
    private readonly GlitchService _glitch;
    private readonly ResponsePicker _picker;
    private readonly HerMessages _herMessages;
    private readonly PiHealthService _health;
    private readonly IServiceProvider _services;
    private readonly ActivityCounter _activity;
    private readonly ReplyWatchService _watch;
    private readonly ChatOffers _offers;
    private readonly ChouchouBook _chouchous;
    private readonly ILogger<ChatterService> _logger;

    // Secret badges earned through her chat; fire-and-forget, never awaited on the gateway path.
    private readonly BadgeAwarder _badges;

    // Who has been wearing her patience, per channel (ConversationStreak). In memory.
    private readonly ConversationStreak _streaks;

    // The channels where she was told « chut » (ChatHush), shared with every service that chats there.
    private readonly ChatHush _hush;

    // Who she is still listening to after a call or an answer (ChatListening): « syncs ? » then
    // « t'es en quelle version ? » is one question in two messages.
    private readonly ChatListening _listening;

    // Replies under her cards (« votez ! », « j'ai voté », « remonte-le »), answered about the card.
    private readonly CardReplyService _cards;

    // Fact lines (her records, quoted): at most one per person every FactCooldown. Its own gate,
    // shared with nothing else.
    private readonly CooldownGate<ulong> _factGate = new(FactCooldown, forget: FactCooldown);

    // How often a fallback line becomes one of her records instead (ChatFacts), and how long a
    // person then waits before the next one. Rare on purpose: a surprise, not a dashboard.
    private const double FactChance = 0.15;
    private static readonly TimeSpan FactCooldown = TimeSpan.FromHours(6);

    // « Ça faisait longtemps » (GreetingPickAsync): one look at someone's last active day per
    // ReturnCheckEvery. Its own gate, shared with nothing else.
    private static readonly TimeSpan ReturnCheckEvery = TimeSpan.FromHours(24);
    private readonly CooldownGate<(ulong Guild, ulong User)> _returnGate = new(ReturnCheckEvery, forget: ReturnCheckEvery);

    // On the Pi, half of her « ça va ? » answers quote her real temperature.
    private const double TemperatureChance = 0.5;

    // Someone telling her about their day: half the time she is interested, half the time « euh, ok ? ».
    private const double SharingInterestChance = 0.5;

    // Rodhengard, the owner: gets compliments instead of roasts.
    private const ulong OwnerId = AvailabilityService.OwnerId;

    // 1-in-1000 chance of the breakdown; 1-in-200 of a pop-culture reference.
    private const double BreakdownChance = 0.001;
    private const double ReferenceChance = 0.008;

    // How often a sentence ending on "quoi ?" gets answered. Raised from the original
    // 1-in-50: the bait is rarer in practice than it looks, and at 2% the joke fired so
    // seldom that nobody connected the answer to the setup.
    private const double QuoicoubehChance = 0.2;

    // How often a sentence ending on a "si" sound gets "Tron" / "Trouille". Lower than
    // quoicoubeh: "merci", "aussi" and "ici" end sentences all day.
    private const double TronChance = 0.08;
    private static readonly string[] _tronLines = { "Tron", "Trouille" };

    // How often Tata gets warmth instead of the usual roast or brush-off. Deliberately
    // short of Papa's unconditional treatment: he is never teased, she mostly isn't,
    // everyone else always is. Three legible tiers rather than two arbitrary favourites.
    private const double TataWarmthChance = 0.6;

    // Secret passphrase: anyone replying with exactly this forces a breakdown.
    private const string BreakdownPassphrase = "The cake is a lie.";

    public ChatterService(
        DiscordSocketClient client,
        BreakdownService breakdown,
        AvailabilityService availability,
        ResponsePicker picker,
        GlitchService glitch,
        HerMessages herMessages,
        PiHealthService health,
        IServiceProvider services,
        ConversationStreak streaks,
        ChatHush hush,
        ChatListening listening,
        CardReplyService cards,
        BadgeAwarder badges,
        ActivityCounter activity,
        ReplyWatchService watch,
        ChatOffers offers,
        ChouchouBook chouchous,
        ILogger<ChatterService> logger)
    {
        _chouchous = chouchous;
        _offers = offers;
        _activity = activity;
        _watch = watch;
        _badges = badges;
        _cards = cards;
        _streaks = streaks;
        _hush = hush;
        _listening = listening;
        _glitch = glitch;
        _client = client;
        _breakdown = breakdown;
        _availability = availability;
        _picker = picker;
        _herMessages = herMessages;
        _health = health;
        _services = services;
        _logger = logger;
    }

    public async Task HandleMessageAsync(SocketMessage rawMessage)
    {
        if (rawMessage is not SocketUserMessage message) return;

        // Once someone else has spoken, « pourquoi ? » without her name may be for them (ChatListening.About).
        if (message.Author.Id != _client.CurrentUser.Id) _listening.Heard(message.Channel.Id, message.Author.Id);

        // Bots are ignored, with one exception: the level-up bot's "passage de
        // niveau" announcement, which we congratulate.
        if (message.Author.IsBot)
        {
            await HandleLevelUpAsync(message);
            return;
        }

        // The owner answering, in DM, one of the absence notices the bot forwarded
        // him. Must come before the reply-to-bot branch below, which would
        // otherwise treat it as a reply to the bot and fire a comeback.
        if (await TryRelayOwnerReplyAsync(message)) return;

        // While the owner is flagged absent, a ping aimed at him gets a formal
        // "unavailable" notice — this takes priority over the usual chatter.
        if (await TryHandleOwnerAbsenceAsync(message)) return;

        // A verdict on the bot herself ("good bot" / "bad bot") belongs to
        // BotFeedbackTracker, which answers it and keeps the tally. Without this the
        // reply-to-bot branch below would swallow it and fire a comeback instead —
        // praising her would get you insulted. Checked after the DM relay above so
        // the owner answering a forwarded mention still relays normally.
        if (message.Channel is SocketGuildChannel
            && MessageCues.ReadFeedback(message.Content ?? string.Empty) != FeedbackKind.None) return;

        // Established behaviour: a reply to one of the bot's own messages gets a comeback.
        if (message.ReferencedMessage?.Author.Id == _client.CurrentUser.Id)
        {
            await HandleReplyToBotAsync(message);
            return;
        }

        // A normal message that @mentions the bot. The owner can summon the bot
        // to roast whoever they're replying to; anyone else just gets a confused
        // one-liner (or a greeting back).
        if (message.MentionedUsers.Any(u => u.Id == _client.CurrentUser.Id))
        {
            await HandleMentionAsync(message);
            return;
        }

        // The one branch that fires without being addressed at all: a shutdown verb
        // sitting next to her *name*. Saying "redémarrer syncs" is addressing her —
        // the name does the same disambiguating work an @mention does for the pronoun
        // phrases, so this is the only threat wording safe to catch ambiently. Last,
        // so anything aimed at her above still wins.
        if (MessageCues.ThreatensShutdownByName(message.Content ?? string.Empty)
            || MessageCues.ThreatensBanByName(message.Content ?? string.Empty))
        {
            await TryHandleShutdownThreatAsync(message, ChatPath.Name);
            return;
        }

        // Her name said in a conversation nobody addressed to her. After the threat above,
        // which names her too and must win.
        if (await TryHandleTalkedAboutAsync(message)) return;

        // Right after « syncs ? » or one of her answers, what that person says next may still be for
        // her without her name. After the talked-about branch: a message naming her is read there.
        if (await TryHandleFollowUpAsync(message)) return;

        // Told « chut » here: the eggs are her own initiative, and she is keeping quiet.
        if (_hush.IsHushed(message.Channel.Id, DateTimeOffset.UtcNow)) return;

        // Both eggs bait on the last word, so at most one can match; the first to fire
        // ends the pass either way.
        if (await TryQuoicoubehAsync(message)) return;
        await TryTronAsync(message);
    }

    // Someone said « syncs » without tagging or replying to her. She heard her name and has no
    // idea why: a puzzled one-liner (Papa gets his own, she is glad he talks about her). A mean
    // reading is the exception, and gets roasted as if it had been said to her face — from Papa
    // it lands, as on the reply path. A greeting with her name is addressed to her ("salut
    // syncs"), so it is greeted back like a mention would be. Guild only: in a DM her name is
    // already addressing her.
    //
    // No limits, on purpose: every message naming her gets its answer, like a mention does.
    //
    // A mean reading is scored over the whole message, so "syncs, ce boss est nul" reads as an
    // insult. Accepted: her name narrows the target far more than ReactionService's ambient read
    // does, and an undeserved roast is her normal register.
    //
    // Papa's pet names (« ma framboise », « ma fille ») name her too, from him only. A mean reading
    // or a specific intent wins as with her name; anything else gets the pet name's own pool, ahead
    // of the greeting: being called that is what she reacts to.
    private async Task<bool> TryHandleTalkedAboutAsync(SocketUserMessage message)
    {
        if (message.Channel is not SocketGuildChannel) return false;

        var content = message.Content ?? string.Empty;
        var isOwner = message.Author.Id == OwnerId;
        var petName = isOwner ? MessageCues.ReadPetName(content) : PetName.None;
        if (petName == PetName.None && !MessageCues.NamesHer(content)) return false;
        // Silent, and swallowed: nothing interrupts a breakdown, and a « chut » holds against her name
        // said in passing. Papa is never kept waiting.
        if (_breakdown.IsActive(message.Channel.Id)) return true;
        if (!isOwner && _hush.IsHushed(message.Channel.Id, DateTimeOffset.UtcNow)) return true;
        // « /visit syncs »: a command written as a message. Not Papa's: he knows where the list is.
        if (!isOwner && await TryTypedCommandAsync(message, ChatPath.Name)) return true;
        // « syncs ? », « hé syncs »: a call, so their next message is for her (ChatListening).
        MarkCall(message);

        var mood = MessageCues.Analyze(content);
        var selfId = _client.CurrentUser.Id;
        var addressed = MessageCues.AddressesHer(content, selfId)
                        || petName != PetName.None && MessageCues.AddressesHerByPetName(content, selfId);
        var name = ResolveName(message.Author);
        var intent = ChatIntent.None;
        // What is said about her (MessageCues.ReadNameTalk). Read even when AddressesHer says it is said
        // to her: « syncs m'agace », « syncs comprend rien » look like an address and aren't one. A
        // specific intent still comes first (below).
        var talk = MessageCues.ReadNameTalk(content);
        IntentPick pick;
        string what;

        // « syncs, dis à @Luca que… »: the tag is who to tell, not who is spoken to, so AddressesHer
        // can't see it; her name opening or closing the message is the address.
        if (Relay.Read(content) is { Named: true, LeadId: null } && TryRelay(message, out var relayPick))
        {
            what = "named relay";
            pick = relayPick;
        }
        // « syncs et Luca ? », « et syncs ? »: about what she just answered them.
        else if ((addressed || _listening.About(message.Channel.Id, message.Author.Id, DateTimeOffset.UtcNow).Alone)
                 && await TryFollowOnAsync(message, ChatPath.Name, name, CurrentWeekday()))
            return true;
        // Someone defending her (« laissez syncs tranquille »), even rudely to the others: never a backbite.
        else if (talk == NameTalk.Defended)
        {
            what = "defended";
            pick = isOwner
                ? IntentPick.Of(BotResponses.OwnerDefendedLines, AnswerKinds.PapaDefended)
                : IntentPick.Of(BotResponses.DefendedLines, AnswerKinds.Defended);
        }
        // Called a liar to her face is teasing (Disbelief, below); behind her back it stays a backbite.
        else if (mood.Emotion == EmotionKind.Mean && (MessageCues.IsMean(mood, content) || !addressed))
        {
            what = "backbite roast";
            if (isOwner)
                pick = IntentPick.Of(BotResponses.OwnerMeanReplies, AnswerKinds.PapaMean);
            else
            {
                var pool = BotResponses.BackbiteRoasts;
                // Same double weight as the reply path's roast.
                if (BotResponses.PersonalComebacksFor(message.Author.Id, GuildIdOf(message)) is { } personal)
                    pool = pool.Concat(personal).Concat(personal).ToArray();
                pick = IntentPick.Of(pool, AnswerKinds.Backbite);
            }
        }
        // « syncs remonte le sondage »: an order about one of her cards, which she carries out.
        else if (addressed && TryNamedRepost(message, name, ChatPath.Name))
            return true;
        // « syncs, ça va ? » is addressing her even without a tag: a specific intent is answered
        // as such. Not a generic question or a low-effort word: she may not be the one asked. Nor
        // when her name is only mentioned (« @Luca, discute avec Syncs quand tu peux »): that
        // « tu » is Luca.
        else if (addressed
                 && TryIntent(intent = MessageCues.ReadIntent(content), message, isOwner, out var intentPick))
        {
            if (TryAnswerFromRecords(intent, message, ChatPath.Name, intentPick, name, CurrentWeekday())) return true;
            what = "named intent";
            pick = intentPick;
        }
        else if (PetNamePick(petName) is { } petPick)
        {
            what = "pet name";
            pick = petPick;
        }
        // Papa about to test or update her: she can't wait (the updates side of her dilemma).
        else if (talk == NameTalk.WorkOnHer && isOwner)
        {
            what = "Papa working on her";
            pick = IntentPick.Of(BotResponses.OwnerWorksOnHerLines, AnswerKinds.PapaWorksOnHer);
        }
        // A dig, ship talk, her consulted, put on a side or laughed about (NameTalkPick).
        else if (NameTalkPick(talk, isOwner) is { } talkPick)
        {
            what = $"name talk ({talk})";
            pick = talkPick;
        }
        else if (mood.IsGreeting)
        {
            what = "named greeting";
            pick = await GreetingPickAsync(message, isOwner);
        }
        // « syncs tu es de l'assemblée de Jodoigne ? »: a question put to her by name, as a reply's would be.
        // Not Papa's: he never gets Question.
        else if (!isOwner && addressed && intent == ChatIntent.Question && MessageCues.AsksHerByName(content))
        {
            what = "named question";
            pick = IntentPick.Of(BotResponses.IntentLines[ChatIntent.Question], AnswerKinds.Intent(ChatIntent.Question));
        }
        // « syncs t'es trop forte », « stylé syncs »: a compliment said to her by name, thanked as a reply's
        // is. Said to her only: « j'ai adoré la session, syncs était là » is about the session.
        else if (addressed && (mood.Emotion == EmotionKind.Nice || MessageCues.IsBarePraise(content)))
        {
            what = "named compliment";
            pick = IntentPick.Of(BotResponses.NiceReplies, AnswerKinds.Nice);
        }
        else
        {
            what = "talked-about line";
            pick = isOwner
                ? IntentPick.Of(BotResponses.TalkedAboutOwnerLines, AnswerKinds.PapaTalkedAbout)
                : IntentPick.Of(BotResponses.TalkedAboutLines, AnswerKinds.TalkedAbout);
        }

        _logger.LogInformation("{Name} said her name without addressing her — {What}.", name, what);
        Count(message, ChatPath.Name, pick.Kind);
        await SendPickAsync(message, pick, name, CurrentWeekday(), what);
        return true;
    }

    // What is said about her, as its pool; null for nothing said, and for Defended and WorkOnHer, which the
    // talked-about path reads above the rest. Shared with a tag used as her name (HandleMentionAsync).
    private static IntentPick? NameTalkPick(NameTalk talk, bool isOwner) => talk switch
    {
        // « à côté de la plaque comme syncs »: wounded pride, not a roast; she was dug at, not insulted.
        // From Papa it lands, quietly (his mean pool).
        NameTalk.Dig => isOwner
            ? IntentPick.Of(BotResponses.OwnerMeanReplies, AnswerKinds.PapaDig)
            : IntentPick.Of(BotResponses.TalkedAboutDigLines, AnswerKinds.Dig),
        // « vous la shippez avec qui ? », « syncs est jalouse »: denial that confirms, Papa included.
        NameTalk.Ship => IntentPick.Of(BotResponses.TalkedAboutShipLines, AnswerKinds.ShipTalk),
        // « demande à syncs »: pleased to be asked, Papa included.
        NameTalk.Consulted => IntentPick.Of(BotResponses.TalkedAboutConsultedLines, AnswerKinds.Consulted),
        // « syncs est du côté de @Luca »: nobody enlists her. Papa does: always on his side.
        NameTalk.Sides => isOwner
            ? IntentPick.Of(BotResponses.OwnerSidesLines, AnswerKinds.PapaSides)
            : IntentPick.Of(BotResponses.TalkedAboutSidesLines, AnswerKinds.Sides),
        // « bahahaha la réaction de syncs »: it was on purpose. Papa included.
        NameTalk.Laughed => IntentPick.Of(BotResponses.TalkedAboutLaughLines, AnswerKinds.Laughed),
        // « les logs de syncs », « pour refroidir syncs »: her insides are hers. From Papa, it is his work on her.
        NameTalk.Insides => isOwner
            ? IntentPick.Of(BotResponses.OwnerWorksOnHerLines, AnswerKinds.PapaWorksOnHer)
            : IntentPick.Of(BotResponses.TalkedAboutInsidesLines, AnswerKinds.Insides),
        _ => null,
    };

    // « /visit syncs », « ;visit syncs »: one of her commands written as a message, which Discord sent as
    // text. She says where to type it (TypedCommand). True when answered.
    private async Task<bool> TryTypedCommandAsync(SocketUserMessage message, ChatPath path)
    {
        if (_services.GetService<InteractionService>() is not { } interactions) return false;
        if (TypedCommand.Read(message.Content, interactions.SlashCommands.Select(CommandPath.Of)) is not { } command)
            return false;
        _logger.LogInformation("{Name} wrote /{Command} as a message.", ResolveName(message.Author), command);
        var pick = new IntentPick(BotResponses.TypedCommandLines, $"`/{command}`", string.Empty, null, AnswerKinds.TypedCommand);
        Count(message, path, pick.Kind);
        await SendPickAsync(message, pick, ResolveName(message.Author), CurrentWeekday(), "typed command");
        return true;
    }

    // Someone finished a sentence on a "si" sound ("merci", "aussi", "ici") and got
    // caught. Same ambient slot and same rationing philosophy as quoicoubeh, with a
    // lower roll: these endings are far commoner than "quoi", so the bait rations the
    // joke less and the odds have to do more of the work.
    private async Task TryTronAsync(SocketUserMessage message)
    {
        if (Random.Shared.NextDouble() >= TronChance) return;

        if (!MessageCues.EndsOnSiSound(message.Content ?? string.Empty)) return;

        _logger.LogInformation("Tron fired on a message ending in a 'si' sound.");
        if (await ReplyWithTypingAsync(message, _picker.Pick(_tronLines) + " " + Emotes.Sparkle, "tron") is not null)
            Award(message, MemberBadges.Keys.Tron);
    }

    // Someone finished a sentence on "quoi ?" and got caught. Ambient like the
    // shutdown-by-name branch above and below it in priority: anything actually aimed
    // at her is handled earlier and returns, so this only ever fires on the
    // conversations she was not part of — which is exactly where the joke belongs.
    //
    // The roll is the only rationing, deliberately. There is no per-channel cooldown
    // the way ReactionService and RivalryService have: ending a sentence on "quoi" is
    // itself uncommon, so the bait rations the joke far more than the odds do, and a
    // cooldown on top would bury it. Same call ReferenceChance makes.
    private async Task<bool> TryQuoicoubehAsync(SocketUserMessage message)
    {
        if (Random.Shared.NextDouble() >= QuoicoubehChance) return false;

        // Rolled before the match, which costs nothing in odds — both orders give
        // P(bait) x QuoicoubehChance — but skips tokenizing four messages in five, on
        // the hottest path in the bot.
        var answer = MessageCues.ReadQuoiBait(message.Content ?? string.Empty);
        if (answer is null) return false;

        _logger.LogInformation("Quoicoubeh fired on a message ending in bait.");
        if (await ReplyWithTypingAsync(message, answer, "quoicoubeh") is not null)
            Award(message, MemberBadges.Keys.Quoicoubeh);
        return true;
    }

    // Answers the *other* leveling bot's announcements — congratulating the person and
    // sulking about where the level came from, in the same line. Posts a plain message
    // in the channel (no reply, no ping).
    //
    // She is jealous here rather than cheerful because the level was earned on a rival's
    // system instead of hers. The person who levelled is still owed a "bravo", which is
    // why this stays a single grudging line rather than a pure sulk, and why
    // RivalryService still skips exactly these messages: one response per announcement,
    // not a reaction and a mutter on top.
    private async Task HandleLevelUpAsync(SocketUserMessage message)
    {
        // Shared with RivalryService, which has to skip exactly the messages answered
        // here. See Helpers/Xp/LevelUpAnnouncement.
        if (!LevelUpAnnouncement.Matches(message.Author, message.Content)) return;
        LevelUpAnnouncement.TryReadLevel(message.Content, out var level);

        // Easter egg: level 67 gets the meme whatever her mood. A fixed string, so it
        // never goes through ResponsePicker and never burns one of that channel's
        // exclusion slots on a line the pool doesn't contain.
        var line = level == "67"
            ? "SIX SEVEEEN"
            : _picker.Format(BotResponses.RivalLevelUpLines, level);

        await PostWithTypingAsync(message.Channel, line, "rival level-up reaction");
    }

    // ---- Sending a personality line ---------------------------------------
    // Thin wrappers over Helpers/Core/BotChat, which owns the typing pause, the delay
    // formula and the swallow-and-log. It lives there rather than here because
    // BotFeedbackTracker sends chatter too, and a second copy of the delay clamp —
    // which has to stay inside Discord.Net's 3 s HandlerTimeout — is exactly the
    // kind of constant that drifts apart. `what` only labels the log line. Through
    // GlitchService, so a very rare line comes out corrupted and is quietly fixed.

    // `topic` is what the answer is about, for « et Luca ? » and « pourquoi ? » after it
    // (ChatterService.FollowOn); none, and they aren't read as following it.
    // Every answer keeps her listening to that person for a moment (ChatListening), and is
    // watched for an hour in case the message it answers is edited or deleted (ReplyWatchService).
    // Null when the send failed (BotChat), which the secret-badge sites check.
    private async Task<IUserMessage?> ReplyWithTypingAsync(
        SocketUserMessage replyTo, string line, string what, AllowedMentions? allowedMentions = null, AnswerTopic? topic = null)
    {
        if (!replyTo.Author.IsBot) _listening.Answered(replyTo.Channel.Id, replyTo.Author.Id, DateTimeOffset.UtcNow, topic);
        var sent = await _glitch.ReplyWithTypingAsync(replyTo, line, _logger, what, allowedMentions);
        if (sent is not null && topic is not null) _topics.Set(sent.Id, topic);
        if (sent is not null)
            _watch.Watch(replyTo, sent, Sticker.Strip(line), ResolveName(replyTo.Author), MessageCues.IsMean(replyTo.Content ?? string.Empty),
                replyTo.Author.Id == OwnerId);
        return sent;
    }

    // One secret badge for the author of a message, in the guild it was said in (0 in a DM: no award).
    private void Award(SocketUserMessage message, string key) =>
        _badges.Award((message.Channel as SocketGuildChannel)?.Guild.Id ?? 0, message.Author.Id, key);

    private Task PostWithTypingAsync(ISocketMessageChannel channel, string line, string what) =>
        _glitch.PostWithTypingAsync(channel, line, _logger, what);

    // The late-reply remark (LateReply), when the message replied to is old enough and the roll wins;
    // {2} is when she wrote it. Rolls the dice, so call it once per message.
    private static IntentPick? LateReplyPick(SocketUserMessage message, bool isOwner)
    {
        if (message.ReferencedMessage is not { } hers
            || LateReply.Ago(hers.Timestamp, DateTimeOffset.UtcNow) is not { } ago
            || Random.Shared.NextDouble() >= LateReply.Chance) return null;
        return new IntentPick(isOwner ? BotResponses.OwnerLateReplyLines : BotResponses.LateReplyLines, ago, string.Empty,
            null, isOwner ? AnswerKinds.PapaLateReply : AnswerKinds.LateReply);
    }

    // Her greetings for right now: bonjour or bonsoir, or now and then the week moment's (Replies.Week).
    private static string[] GreetingPool(bool owner) =>
        BotResponses.GreetingLines(owner, DateTimeOffset.UtcNow, Random.Shared.NextDouble());

    // A greeting back. Someone away three weeks or more (LongAbsence) gets « ça faisait longtemps »
    // (glad, never how long); everyone else GreetingPool. The look is a database read, so each person gets
    // one per ReturnCheckEvery (a day, so never twice on the day they come back; by the next look
    // their last active day is that day, and it stays quiet).
    // A failed read greets as usual and frees the claim.
    private async Task<IntentPick> GreetingPickAsync(SocketUserMessage message, bool isOwner)
    {
        if (message.Channel is SocketGuildChannel channel && _returnGate.TryClaim((channel.Guild.Id, message.Author.Id)))
        {
            try
            {
                var today = AppTime.TodayKey;
                await using var scope = _services.CreateAsyncScope();
                var last = await scope.ServiceProvider.GetRequiredService<XpService>()
                    .LastActiveDayBeforeAsync(channel.Guild.Id, message.Author.Id, today);
                if (LongAbsence.DaysAway(today, last) is not null)
                    return isOwner
                        ? IntentPick.Of(BotResponses.OwnerReturningGreetings, AnswerKinds.PapaReturning)
                        : IntentPick.Of(BotResponses.ReturningGreetings, AnswerKinds.Returning);
            }
            catch (Exception ex)
            {
                _returnGate.Release((channel.Guild.Id, message.Author.Id));
                _logger.LogWarning(ex, "Could not read when {UserId} was last active; greeting as usual.", message.Author.Id);
            }
        }
        return IntentPick.Of(GreetingPool(isOwner), isOwner ? AnswerKinds.PapaGreeting : AnswerKinds.Greeting);
    }

    // The current weekday name in French, for the {1} format placeholder.
    private static string CurrentWeekday() =>
        AppTime.Now.ToString("dddd", AppCulture.Fr);

    // Whether the author paid to be her chouchou (/bribe favourite): every message gets the warm pool,
    // no dice, since they paid (the owner's call, above Tata's 60 %). From ChouchouBook's memory,
    // never a database read per message. A DM has no guild, so no chouchou.
    private async Task<bool> IsChouchouAsync(SocketUserMessage message) =>
        message.Channel is SocketGuildChannel channel
        && await _chouchous.IsFavouriteAsync(channel.Guild.Id, message.Author.Id, DateTimeOffset.UtcNow);

    // Whether this message should get Tata's warm pool instead of the usual roast or
    // brush-off. **Rolls the dice**, so call it exactly once per message.
    //
    // A mean message never qualifies: she is warm to her aunt, not a doormat, so an
    // insult from Tata bounces back like anyone else's — and her PersonalComebacks
    // lines are still folded into that roast pool. Unlike Papa, who is exempt from
    // teasing outright, Tata is merely favoured.
    // Her roasts, with this person's custom lines folded in twice so each has double weight.
    private static string[] RoastPoolFor(SocketUserMessage message)
    {
        var pool = BotResponses.Comebacks;
        if (BotResponses.PersonalComebacksFor(message.Author.Id, GuildIdOf(message)) is { } personal)
            pool = pool.Concat(personal).Concat(personal).ToArray();
        return pool;
    }

    private static bool RollTataWarmth(ulong authorId, MessageMood mood) =>
        authorId == BotResponses.TataId
        && mood.Emotion != EmotionKind.Mean
        && Random.Shared.NextDouble() < TataWarmthChance;

    // Resolves the friendliest display name available: a family override (see
    // BotResponses.FamilyNicknames) first, then server nickname, then global display
    // name, then username.
    private static string ResolveName(IUser user) => BotResponses.DisplayNameFor(user);

    // The server a message came from, null in a DM: the home-only maps (real names,
    // personal comebacks) are asked with it.
    private static ulong? GuildIdOf(IMessage message) => (message.Channel as IGuildChannel)?.GuildId;
}
