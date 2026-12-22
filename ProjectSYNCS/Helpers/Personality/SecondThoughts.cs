using Discord;
using Microsoft.Extensions.Logging;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// What she says or adds, then thinks better of: a reaction taken back, a line deleted, a slip edited into its
/// denial. The first half goes out like the rest of her chatter (<see cref="BotChat"/>), the second a few seconds
/// later on its own (<see cref="Background"/>); a restart in between leaves the first version standing.
/// </summary>
public static class SecondThoughts
{
    /// <summary>How long a slip stands before its denial.</summary>
    public static TimeSpan BeforeDenial => Background.Within((3500, 5000));

    /// <summary>Takes a reaction of hers back.</summary>
    public static void TakeBack(IUserMessage message, IEmote emote, IUser her, ILogger logger) =>
        Background.Run(logger, "take a reaction back", () => message.RemoveReactionAsync(emote, her), Background.Within((2000, 4000)));

    /// <summary>Answers with a line, then deletes it. False when the line didn't go out.</summary>
    public static async Task<bool> SayThenDeleteAsync(IUserMessage replyTo, string line, ILogger logger, string what)
    {
        if (await BotChat.ReplyWithTypingAsync(replyTo, line, logger, what, AllowedMentions.None) is not { } sent) return false;
        Background.Run(logger, $"delete the {what}", () => sent.DeleteAsync(), Background.Within((4000, 6000)));
        return true;
    }

    /// <summary>Answers with a slip, then edits it into its denial. False when the slip didn't go out.</summary>
    public static async Task<bool> SayThenDenyAsync(IUserMessage replyTo, string slip, string denial, ILogger logger, string what)
    {
        if (await BotChat.ReplyWithTypingAsync(replyTo, slip, logger, what, AllowedMentions.None) is not { } sent) return false;
        Background.Run(logger, $"deny the {what}", () => sent.ModifyAsync(p => p.Content = denial), BeforeDenial);
        return true;
    }
}
