using Discord;
using Discord.Net;
using Microsoft.Extensions.Logging;

namespace ProjectSYNCS.Helpers;

// The single send path for the bot's *own* chatter. Every personality line goes
// through here, so it pauses behind the typing indicator first — she reads as
// composing an answer instead of firing back instantly — and so the swallow-and-log
// lives in exactly one place.
//
// Two paths deliberately skip this and send directly: the owner-reply relay and the
// DM acknowledgements. Delaying a human's words, or a "✅ transmis" receipt, only
// adds latency.
//
// Three send methods share that one pause: ReplyWithTypingAsync / PostWithTypingAsync
// for plain text, PostEmbedWithTypingAsync for an embed (the level-up card, so far
// its only caller).
//
// Sticker tags (Helpers/Core/Sticker) are split off here: the clean text is what goes out, and a
// tagged line that went out hands its tag to FollowUp. FollowUp is the one static seam in this
// class, set once in Program.cs to StickerService.TryFollowUp: BotChat is static with dozens of
// call sites, and the sticker gate is in-memory state that belongs in a singleton. Left null,
// lines still go out clean, with no strip.
public static class BotChat
{
    /// <summary>Called after a tagged line went out. Set once in Program.cs.</summary>
    public static Action<IMessageChannel, StickerTag>? FollowUp { get; set; }

    /// <summary>
    /// Replies behind the typing indicator. Returns the sent message, or null if the
    /// send failed — callers that need to remember what they just said (see
    /// BotFeedbackTracker suppressing verdicts on its own bad-bot replies) need its
    /// id, and there is no other way to learn it. <paramref name="allowedMentions"/> as in
    /// <see cref="PostWithTypingAsync"/>: left null, Discord's default applies; the quiz
    /// passes AllowedMentions.None so a winner's mention shows without pinging.
    /// </summary>
    public static async Task<IUserMessage?> ReplyWithTypingAsync(
        IUserMessage replyTo, string line, ILogger logger, string what,
        AllowedMentions? allowedMentions = null)
    {
        var (text, sticker) = Sticker.Split(line);
        IUserMessage sent;
        try
        {
            using (replyTo.Channel.EnterTypingState())
            {
                await Task.Delay(TypingDelayFor(text));
            }
            sent = await replyTo.ReplyAsync(text, allowedMentions: allowedMentions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send {What} in channel {ChannelId}.", what, replyTo.Channel.Id);
            return null;
        }
        if (sticker is { } tag) FollowUp?.Invoke(replyTo.Channel, tag);
        return sent;
    }

    /// <summary>
    /// Posts behind the typing indicator. <paramref name="allowedMentions"/> is for the
    /// rare line that is *meant* to ping — the giveaway draw announcing its winners —
    /// and should be as narrow as the line needs (users only, never roles or everyone).
    /// Left null, Discord's default applies, which is what ordinary chatter wants.
    /// Returns the sent message, or null if the send failed (AmbientService edits its
    /// self-correcting lines through it). <paramref name="replyTo"/> answers a message that
    /// isn't an <see cref="IUserMessage"/> — Discord's own « X joined » line (WelcomeService).
    /// <paramref name="components"/> puts buttons under the line (a closed poll's « Créer la session »).
    /// </summary>
    public static async Task<IUserMessage?> PostWithTypingAsync(
        IMessageChannel channel, string line, ILogger logger, string what,
        AllowedMentions? allowedMentions = null, MessageReference? replyTo = null,
        MessageComponent? components = null)
    {
        var (text, sticker) = Sticker.Split(line);
        IUserMessage sent;
        try
        {
            using (channel.EnterTypingState())
            {
                await Task.Delay(TypingDelayFor(text));
            }
            sent = await channel.SendMessageAsync(text, allowedMentions: allowedMentions, messageReference: replyTo,
                components: components);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send {What} in channel {ChannelId}.", what, channel.Id);
            return null;
        }
        if (sticker is { } tag) FollowUp?.Invoke(channel, tag);
        return sent;
    }

    /// <summary>
    /// Posts an embed behind the same typing pause. <paramref name="delayText"/> is
    /// only used to size that pause — the embed carries the actual content, and
    /// nothing here is sent as message text. The caller splits its own line (the tag
    /// would otherwise show inside the embed) and passes the tag as <paramref name="sticker"/>.
    /// Returns the sent message, or null if the send failed, like its two siblings.
    /// <paramref name="components"/> and <paramref name="replyTo"/> as in <see cref="PostWithTypingAsync"/>
    /// (teams dealt from a chat request: the card's « Remélanger », under the message that asked).
    /// </summary>
    public static async Task<IUserMessage?> PostEmbedWithTypingAsync(
        IMessageChannel channel, Embed embed, string delayText, ILogger logger, string what,
        StickerTag? sticker = null, MessageComponent? components = null, MessageReference? replyTo = null,
        AllowedMentions? allowedMentions = null)
    {
        IUserMessage sent;
        try
        {
            using (channel.EnterTypingState())
            {
                await Task.Delay(TypingDelayFor(delayText));
            }
            sent = await channel.SendMessageAsync(embed: embed, components: components, messageReference: replyTo,
                allowedMentions: allowedMentions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send {What} in channel {ChannelId}.", what, channel.Id);
            return null;
        }
        if (sticker is { } tag) FollowUp?.Invoke(channel, tag);
        return sent;
    }

    /// <summary>
    /// Adds a reaction written as pool markup (<see cref="EmoteMarkup"/>). Returns the emote, for a caller that takes
    /// it back later, or null if it couldn't be added.
    /// </summary>
    public static async Task<IEmote?> ReactAsync(IUserMessage message, string markup, ILogger logger, string what)
    {
        if (EmoteMarkup.Parse(markup) is not { } emote) return null;
        try
        {
            await message.AddReactionAsync(emote);
            return emote;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to add the {What} in channel {ChannelId}.", what, message.Channel.Id);
            return null;
        }
    }

    /// <summary>
    /// Sends someone a private message, at once and pinging nobody else. Returns it, or null when it didn't go out:
    /// closed DMs, or no server shared any more, are an ordinary answer, and anything else is logged.
    /// </summary>
    public static async Task<IUserMessage?> DmAsync(IDiscordClient client, ulong userId, string line, ILogger logger, string what,
        MessageComponent? components = null, Embed? embed = null)
    {
        try
        {
            if (await client.GetUserAsync(userId) is { } user)
                return await user.SendMessageAsync(Sticker.Strip(line), embed: embed, allowedMentions: AllowedMentions.None, components: components);
            logger.LogInformation("User {UserId} can't be found; {What} not sent.", userId, what);
        }
        catch (HttpException ex) when (ex.DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
        {
            logger.LogInformation("User {UserId} takes no DMs; {What} not sent.", userId, what);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send {What} to user {UserId}.", what, userId);
        }
        return null;
    }

    // How long to "type" a chat line before sending it. Much snappier than
    // BreakdownService's laboured pacing, which is dramatising a collapse: this fires
    // on every single reply, and the whole pause has to stay comfortably inside
    // Discord.Net's 3 s HandlerTimeout.
    private static TimeSpan TypingDelayFor(string text)
    {
        const int baseMs = 350;
        const int perChar = 30;     // ~33 chars/sec — a brisk typist
        var ms = baseMs + text.Length * perChar;
        return TimeSpan.FromMilliseconds(Math.Clamp(ms, 500, 2000));
    }
}
