using Discord;

namespace ProjectSYNCS.Helpers;

/// <summary>What an edit does to a message she posted: rewritten as a classic message, or turned into a Components V2 card.</summary>
public static class MessageEdit
{
    /// <summary>Takes a message's buttons off.</summary>
    public static readonly MessageComponent NoButtons = new ComponentBuilder().Build();

    /// <summary>
    /// A classic message: the text and the embed given replace the old ones, what isn't given stays. The
    /// buttons are always replaced, and go when none are given, so a message that moved on never keeps
    /// buttons that no longer fit it.
    /// </summary>
    public static void Rewrite(this MessageProperties message, string? text = null, Embed? embed = null, MessageComponent? buttons = null)
    {
        if (text is not null) message.Content = text;
        if (embed is not null) message.Embed = embed;
        message.Components = buttons ?? NoButtons;
        message.AllowedMentions = AllowedMentions.None;
    }

    /// <summary>
    /// A Components V2 card. Such a message holds no text and no embed (clearing them converts a card
    /// posted before V2), and refuses an edit that doesn't repeat its flag.
    /// </summary>
    public static void Show(this MessageProperties message, MessageComponent card)
    {
        message.Components = card;
        message.Flags = MessageFlags.ComponentsV2;
        message.Content = string.Empty;
        message.Embeds = Array.Empty<Embed>();
        message.AllowedMentions = AllowedMentions.None;
    }
}
