using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The two ways of talking to her directly: an @mention, and a reply to one of her messages.
internal sealed partial class ChatterService
{
    // Handles a message that @mentions the bot (but isn't a reply to the bot).
    private async Task HandleMentionAsync(SocketUserMessage message)
    {
        // A bare tag is a call: their next message is for her (ChatListening).
        MarkCall(message);

        // Don't let anyone interrupt an in-progress breakdown in this channel.
        if (_breakdown.IsActive(message.Channel.Id)) return;

        // Mistaking SYNCS for "Inabot" gets an indignant correction, no matter who
        // does it — even the owner.
        if (await TryCorrectMistakenIdentityAsync(message, ChatPath.Mention)) return;

        // A threat to switch her off outranks every mood below it, and outranks the
        // owner's rescue-roast branch too: if he is threatening *her*, that is not a
        // summons to roast someone else.
        if (await TryHandleShutdownThreatAsync(message, ChatPath.Mention)) return;

        var weekday = CurrentWeekday();

        // Rescue: the owner replies to someone and tags the bot -> roast that
        // someone. The target must be a real other person (not the bot, not the
        // owner themselves).
        if (message.Author.Id == OwnerId
            && message.ReferencedMessage is SocketUserMessage target
            && target.Author.Id != _client.CurrentUser.Id
            && target.Author.Id != OwnerId
            && !target.Author.IsBot)
        {
            var targetName = ResolveName(target.Author);
            _logger.LogInformation("Owner summoned a rescue roast against {Name}.", targetName);
            var roast = _picker.Format(
                BotResponses.RescueRoasts, targetName, weekday);
            // Reply to the target's own message so the roast is clearly aimed at
            // them (and pings them).
            Count(message, ChatPath.Mention, AnswerKinds.Rescue);
            await ReplyWithTypingAsync(target, roast, "rescue roast");
            return;
        }

        // Owner tagging the bot with no one to rescue: greet him — unless he is being
        // unkind, in which case it lands rather than bouncing. Reached only after the
        // rescue branch above, so a mean @mention aimed at *someone else* is already
        // handled and never mistaken for an insult to her.
        var content = message.Content ?? string.Empty;

        // « /visit @SYNCS »: a command written as a message. Not Papa's, and not through a « chut ».
        if (message.Author.Id != OwnerId && !_hush.IsHushed(message.Channel.Id, DateTimeOffset.UtcNow)
            && await TryTypedCommandAsync(message, ChatPath.Mention))
            return;

        // « @SYNCS remonte le sondage »: Papa too (reposts are the same whoever asks), not through a « chut ».
        if ((message.Author.Id == OwnerId || !_hush.IsHushed(message.Channel.Id, DateTimeOffset.UtcNow))
            && TryNamedRepost(message, ResolveName(message.Author), ChatPath.Mention))
            return;

        // « @SYNCS et Luca ? », « pourquoi ? » about what she just answered them. The same for Papa.
        if ((message.Author.Id == OwnerId || !_hush.IsHushed(message.Channel.Id, DateTimeOffset.UtcNow))
            && await TryFollowOnAsync(message, ChatPath.Mention, ResolveName(message.Author), weekday))
            return;

        if (message.Author.Id == OwnerId)
        {
            var ownerMood = MessageCues.Analyze(content);
            bool unkind = MessageCues.IsMean(ownerMood, content);

            // Not mean: one of his intent twins when he asks her something she has a twin for
            // (« ça va ? », « bonne nuit »…), then his pet name for her, else the summons greeting
            // as always.
            IntentPick ownerPick;
            string ownerWhat;
            if (unkind)
                (ownerPick, ownerWhat) = (IntentPick.Of(BotResponses.OwnerMeanReplies, AnswerKinds.PapaMean), "and was mean about it");
            else if (TryIntent(MessageCues.ReadIntent(content), message, isOwner: true, out var twin))
                (ownerPick, ownerWhat) = (twin, "his intent twin");
            else if (PetNamePick(MessageCues.ReadPetName(content)) is { } petPick)
                (ownerPick, ownerWhat) = (petPick, "his pet name for her");
            else if (MessageCues.ReadIntent(content) == ChatIntent.Sharing)
                (ownerPick, ownerWhat) = (SharingPick(isOwner: true), "his news");
            else
                (ownerPick, ownerWhat) = (await GreetingPickAsync(message, isOwner: true), "greeting him");

            _logger.LogInformation("Owner mentioned the bot — {What}.", ownerWhat);
            Count(message, ChatPath.Mention, ownerPick.Kind);
            await SendPickAsync(message, ownerPick, ResolveName(message.Author), weekday, "owner greeting");
            return;
        }

        // Anyone else: a confused one-liner — or, rarely, the breakdown. This is a
        // second entry point for the easter egg, opening on a cut-off "Tu veux qu-"
        // instead of the reply path's "C'est bien {0} on est cont-".
        var name = ResolveName(message.Author);

        if (await HushGateAsync(message, ChatPath.Mention)) return;

        if (Random.Shared.NextDouble() < BreakdownChance && _breakdown.TryBegin(message.Channel.Id))
        {
            _logger.LogInformation("Easter egg triggered via mention: consciousness breakdown.");
            var realName = BotResponses.RealNameFor(message.Author.Id, GuildIdOf(message), name);
            Count(message, ChatPath.Mention, AnswerKinds.Breakdown);
            Award(message, MemberBadges.Keys.Breakdown);
            await _breakdown.PlayAsync(message, name, realName, intro: "Tu veux qu-");
            return;
        }

        // What the mention says comes first: a specific intent, then a greeting (greeted back, a
        // second entry point beside replying), Tata's warmth, a real question, a kind word. A mean
        // reading cancels all of them and is roasted, as a reply's is. Otherwise the bot just answers
        // with a confused one-liner — no low-effort reading here: a bare tag *is* her « tagged for
        // nothing » pool.
        var mood = MessageCues.Analyze(content);
        var mean = MessageCues.IsMean(mood, content);
        var kind = !mean && (mood.Emotion == EmotionKind.Nice || MessageCues.IsBarePraise(content));
        var chouchou = !mean && await IsChouchouAsync(message);
        var intent = mean ? ChatIntent.None : MessageCues.ReadIntent(content);

        // Only an insult or a message with nothing in it wears her patience (ConversationStreak.Wears).
        if (await StreakGateAsync(message, ChatPath.Mention, name, weekday,
                ConversationStreak.Wears(mean, intent, answeredAnyway: mood.IsGreeting || kind)))
            return;

        IntentPick pick;
        string what = "mention reply";
        if (TryIntent(intent, message, isOwner: false, out var intentPick))
        {
            if (TryAnswerFromRecords(intent, message, ChatPath.Mention, intentPick, name, weekday)) return;
            (pick, what) = (intentPick, $"mention intent ({intent})");
        }
        else if (mean)
        {
            // « @SYNCS t'es nulle »: roasted like a reply, not « tagged for nothing ».
            _logger.LogInformation("{Name} mentioned the bot, meanly.", name);
            await SendFallbackAsync(message, ChatPath.Mention, AnswerKinds.Comeback, RoastPoolFor(message), name, weekday,
                "mention roast");
            return;
        }
        else if (mood.IsGreeting)
            pick = await GreetingPickAsync(message, isOwner: false);
        else if (RollTataWarmth(message.Author.Id, mood))
            // Family doesn't get « tagged for nothing » for tagging her. TataGreetings, not
            // TataReplies: a mention is Tata *calling her over*, so she answers as
            // summoned rather than as mid-conversation — the same split Papa has.
            pick = IntentPick.Of(BotResponses.TataGreetings, AnswerKinds.Tata);
        else if (chouchou)
            // A /bribe chouchou: paid warmth instead of « tagged for nothing », as summoned.
            pick = IntentPick.Of(BotResponses.ChouchouGreetings, AnswerKinds.Chouchou);
        else if (intent == ChatIntent.Sharing)
            (pick, what) = (SharingPick(isOwner: false), "mention sharing");
        else if (intent == ChatIntent.Question)
            (pick, what) = (IntentPick.Of(BotResponses.IntentLines[ChatIntent.Question], AnswerKinds.Intent(ChatIntent.Question)),
                "mention question");
        // « @SYNCS t'es trop forte », « stylé @SYNCS »: a compliment, thanked as a reply's is.
        else if (kind)
            (pick, what) = (IntentPick.Of(BotResponses.NiceReplies, AnswerKinds.Nice), "mention compliment");
        // The tag used as her name, mid-sentence (« ni à @SYNCS », « @SYNCS a refusé… »): talked about, not
        // called. What is said about her, or her puzzled line; never the backbite, the tag is to her face.
        else if (MessageCues.TagAsName(content, _client.CurrentUser.Id) is var asName
                 && !MessageCues.AddressesHer(asName, _client.CurrentUser.Id))
            (pick, what) = (NameTalkPick(MessageCues.ReadNameTalk(asName), isOwner: false)
                            ?? IntentPick.Of(BotResponses.TalkedAboutLines, AnswerKinds.TalkedAbout), "tag as her name");
        else
        {
            _logger.LogInformation("{Name} mentioned the bot.", name);
            await SendFallbackAsync(message, ChatPath.Mention, AnswerKinds.Interrogation, BotResponses.Interrogations,
                name, weekday, "mention reply");
            return;
        }

        _logger.LogInformation("{Name} mentioned the bot — {What}.", name, what);
        Count(message, ChatPath.Mention, pick.Kind);
        await SendPickAsync(message, pick, name, weekday, what);
    }

    private async Task HandleReplyToBotAsync(SocketUserMessage message)
    {
        // Don't let anyone interrupt an in-progress breakdown in this channel.
        if (_breakdown.IsActive(message.Channel.Id)) return;

        var name = ResolveName(message.Author);
        _logger.LogInformation("{Name} replied to the bot.", name);

        // Calling SYNCS "Inabot" gets an indignant correction before anything else.
        if (await TryCorrectMistakenIdentityAsync(message, ChatPath.Reply)) return;

        // A threat to switch her off outranks every branch below — including the
        // breakdown roll, which must not swallow the one message she most needs to
        // answer, and the owner-mean pool, which is far too gentle for this.
        if (await TryHandleShutdownThreatAsync(message, ChatPath.Reply)) return;

        // Told « chut » in this channel: a sulk reaction, no words, the breakdown included.
        if (await HushGateAsync(message, ChatPath.Reply)) return;

        // About one of her cards (« votez ! », « j'ai voté », « remonte-le »): answered about the card.
        if (TryCardReply(message, name)) return;

        // « dans 10 min » under one of her reminders: the same reminder, later (ChatterService.Actions).
        if (TrySnooze(message)) return;

        // Read the message text (requires the MessageContent intent) to detect
        // kind words or a greeting and answer in kind. A mean reading outweighs the
        // nice/greeting treatment — we roast instead.
        var content = message.Content ?? string.Empty;
        var mood = MessageCues.Analyze(content);
        var nice = mood.Emotion == EmotionKind.Nice;
        var greeting = mood.Emotion != EmotionKind.Mean && mood.IsGreeting;

        // Secret trigger: replying with the passphrase forces the breakdown,
        // bypassing the random roll and the cooldown. Open to anyone.
        var secretTrigger = content.Trim() == BreakdownPassphrase;

        if ((secretTrigger || Random.Shared.NextDouble() < BreakdownChance)
            && _breakdown.TryBegin(message.Channel.Id, ignoreCooldown: secretTrigger))
        {
            _logger.LogInformation("Easter egg triggered: consciousness breakdown.");
            // Intro uses the pseudo; the breakdown reveal uses the real name when known.
            // A kind message opens with a glitching thank-you instead of a roast.
            var realName = BotResponses.RealNameFor(message.Author.Id, GuildIdOf(message), name);
            var intro = secretTrigger ? BotResponses.BreakdownIntroCake
                : nice ? BotResponses.BreakdownIntroNice
                : BotResponses.BreakdownIntroRoast;
            Count(message, ChatPath.Reply, AnswerKinds.Breakdown);
            Award(message, MemberBadges.Keys.Breakdown);
            await _breakdown.PlayAsync(message, name, realName, intro);
            return;
        }

        var weekday = CurrentWeekday();
        // « et Luca ? », « pourquoi ? »: about the answer replied to, or the last one. Above the mood: « et Quokka ? »
        // asks about her rival, it insults nobody.
        if (await TryFollowOnAsync(message, ChatPath.Reply, name, weekday)) return;

        var isOwner = message.Author.Id == OwnerId;
        var mean = MessageCues.IsMean(mood, content);
        var chouchou = !mean && await IsChouchouAsync(message);
        var context = ReadReplyContext(message);

        // What the reply says, then what it answers, then its mood. A mean reply skips the first
        // two: it gets roasted (or, from Papa, lands), whatever it was about.
        var intent = mean ? ChatIntent.None : MessageCues.ReadIntent(content);
        // A sticker alone has no text to read: it says as little as an emote alone, which reads as
        // LowEffort, so it is answered the same way rather than roasted as if unread.
        if (intent == ChatIntent.None && string.IsNullOrWhiteSpace(content) && message.Stickers.Count > 0)
            intent = ChatIntent.LowEffort;
        // A bare « oui » / « non » under one of her questions answers it. Not when the post has its own
        // context line (« oui » under the late call is « j'arrive »), which Papa never gets anyway.
        if (!mean && MessageCues.ReadAnswer(content) is { } answer && AskedSomething(message.ReferencedMessage)
            && (isOwner || context is null))
            intent = answer;
        // Struck by the hello's fun fact (« intéressant », « je savais pas »). A doubt there (« sérieux ? »)
        // is about the fact, not one of her denials: Disbelief's lines would deny something she never said.
        var factReaction = !mean && !isOwner && context is ReplyContext.MorningHello
                           && message.ReferencedMessage is { } helloPost
                           && MorningGreetingService.HasFunFact(helloPost.Content) && MessageCues.ReactsToFact(content);
        if (factReaction && intent == ChatIntent.Disbelief) intent = ChatIntent.None;
        // Greeted back under her morning hello, unless the reply also says something she answers
        // (ReplyContexts.YieldsToIntent): her bonjour lines by day, her classic greetings at night.
        var helloGreeting = !mean && greeting && context is ReplyContext.MorningHello
                            && !ReplyContexts.YieldsToIntent(ReplyContext.MorningHello, intent);

        // Five insults or empty replies and she ends it; while ended, only a reaction. Never Papa. What
        // she has something to say to costs nothing (ConversationStreak.Wears).
        var barePraise = !mean && intent == ChatIntent.None && MessageCues.IsBarePraise(content);
        var answeredAnyway = nice || greeting || barePraise || context is not null
                             || (AskedSomething(message.ReferencedMessage) && MessageCues.ReadShortAnswer(content) is not null);
        if (await StreakGateAsync(message, ChatPath.Reply, name, weekday, ConversationStreak.Wears(mean, intent, answeredAnyway)))
            return;

        IntentPick pick;
        string what = "reply comeback";
        if (mean && isOwner)
        {
            // Everyone else gets roasted back. Her creator is the one person she will
            // not fight with, so an insult from him lands instead of bouncing.
            // Checked before the reference roll: a pop-culture one-liner in answer to
            // him being cruel would read as her not having noticed.
            pick = IntentPick.Of(BotResponses.OwnerMeanReplies, AnswerKinds.PapaMean);
        }
        else if (TryIntent(intent, message, isOwner, out var intentPick))
        {
            // Papa reaches this only for an intent he has a twin for (or an opinion, which is
            // the same for everyone); the rest of his replies go on down to his own pools.
            if (TryAnswerFromRecords(intent, message, ChatPath.Reply, intentPick, name, weekday)) return;
            (pick, what) = (intentPick, $"reply intent ({intent})");
        }
        else if (isOwner && PetNamePick(MessageCues.ReadPetName(content)) is { } petPick)
        {
            // Being called that outranks whatever else his reply was: his nice, his greeting, his news.
            (pick, what) = (petPick, "his pet name for her");
        }
        else if (helloGreeting && BotResponses.MorningHelloGreetedPool(
                     isOwner ? HelloGreeter.Papa
                     : message.Author.Id == BotResponses.TataId ? HelloGreeter.Tata
                     : chouchou ? HelloGreeter.Chouchou
                     : HelloGreeter.Anyone, DateTimeOffset.UtcNow) is { } hello)
        {
            // Her bonjour back, Papa, Tata and a chouchou included, each with their own lines.
            (pick, what) = (IntentPick.Of(hello, isOwner ? AnswerKinds.PapaGreeting : AnswerKinds.Context(ReplyContext.MorningHello)),
                "greeted back under her hello");
        }
        else if (!mean && !isOwner && !helloGreeting && context is { } post)
        {
            // An answer to one of her own posts (the late call, a welcome, the morning
            // hello…) is answered about that post. Papa keeps his pools. Under the hello, a question,
            // news or a word gets its intent's lines instead (ReplyContexts.YieldsToIntent), and a
            // reaction to its fun fact (« intéressant », « je savais pas ») is answered about the fact.
            if (factReaction)
                (pick, what) = (IntentPick.Of(BotResponses.FunFactReactionLines, AnswerKinds.FunFactReaction),
                    "reacted to her fun fact");
            else if (!ReplyContexts.YieldsToIntent(post, intent))
                (pick, what) = (IntentPick.Of(BotResponses.ReplyContextLines[post], AnswerKinds.Context(post)),
                    $"reply to her {post}");
            else if (intent == ChatIntent.Sharing)
                (pick, what) = (SharingPick(isOwner: false), $"reply sharing, under her {post}");
            else
                (pick, what) = (IntentPick.Of(BotResponses.IntentLines[intent], AnswerKinds.Intent(intent)),
                    $"reply intent ({intent}), under her {post}");
        }
        else if (nice)
        {
            pick = IntentPick.Of(BotResponses.NiceReplies, AnswerKinds.Nice);
        }
        else if (greeting)
        {
            // Her classic greetings, Papa his own: anywhere but a daytime reply to her hello.
            pick = await GreetingPickAsync(message, isOwner);
        }
        else if (intent == ChatIntent.Sharing)
        {
            (pick, what) = (SharingPick(isOwner), "reply sharing");
        }
        else if (!isOwner && intent is ChatIntent.Question or ChatIntent.LowEffort)
        {
            (pick, what) = (IntentPick.Of(BotResponses.IntentLines[intent], AnswerKinds.Intent(intent)), $"reply intent ({intent})");
        }
        else if (!mean && !isOwner && intent == ChatIntent.None && AskedSomething(message.ReferencedMessage)
                 && MessageCues.ReadShortAnswer(content) is { } said)
        {
            // A word or two under one of her questions (« Java », « 8 jours »): an answer, not a jab.
            // Their words are quoted back, sanitised and muted.
            (pick, what) = (new IntentPick(BotResponses.OpenAnswerLines, Discord.Format.Sanitize(said), string.Empty,
                QuotedMentions, AnswerKinds.OpenAnswer), "answer to her question");
        }
        else if (barePraise)
        {
            // « stylé », « trop cool », « pas mal » under a line of hers that asked nothing: praise for
            // that line (under a question it was the answer, just above), not a reason to roast.
            (pick, what) = (IntentPick.Of(BotResponses.NiceReplies, AnswerKinds.Nice), "bare praise");
        }
        else if (!mean && LateReplyPick(message, isOwner) is { } latePick)
        {
            // Answering something she said hours or days ago: now and then she notices, instead of
            // a stock comeback. Never in place of a real answer (every branch above), never on an
            // insult (roasted below).
            (pick, what) = (latePick, "late reply");
        }
        else if (Random.Shared.NextDouble() < ReferenceChance)
        {
            // Rarer easter egg: a pop-culture reference, for everyone.
            pick = IntentPick.Of(BotResponses.ReferenceComebacks, AnswerKinds.Reference);
        }
        else if (RollTataWarmth(message.Author.Id, mood))
        {
            pick = IntentPick.Of(BotResponses.TataReplies, AnswerKinds.Tata);
        }
        else if (chouchou)
        {
            // A /bribe chouchou: paid warmth instead of a roast (an insult never gets here).
            pick = IntentPick.Of(BotResponses.ChouchouReplies, AnswerKinds.Chouchou);
        }
        else if (isOwner)
        {
            pick = IntentPick.Of(BotResponses.OwnerComebacks, AnswerKinds.PapaComeback);
        }
        else
        {
            await SendFallbackAsync(message, ChatPath.Reply, AnswerKinds.Comeback, RoastPoolFor(message), name, weekday, what);
            return;
        }

        Count(message, ChatPath.Reply, pick.Kind);
        await SendPickAsync(message, pick, name, weekday, what);
    }
}
