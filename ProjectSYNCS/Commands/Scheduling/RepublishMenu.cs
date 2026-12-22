using Discord;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Commands;

/// <summary>
/// The « Republier … dans ce salon » select under /when list, /vote list, /schedule list and /giveaway
/// list: brings a card back down in the channel (RepublishComponentHandler).
/// </summary>
public static class RepublishMenu
{
    /// <summary>Discord's cap on a select's options, so also what the lists above it show.</summary>
    public const int MaxCards = 25;

    public static MessageComponent Build(CardKind kind, string what, IEnumerable<(int Id, string Title)> cards)
    {
        var menu = new SelectMenuBuilder()
            .WithCustomId($"card:republish:{kind}")
            .WithPlaceholder($"Republier {what} dans ce salon");
        foreach (var (id, title) in cards.Take(MaxCards))
            menu.AddOption(FrenchText.Clip($"#{id} — {title}", 100), id.ToString());
        return new ComponentBuilder().WithSelectMenu(menu).Build();
    }
}
