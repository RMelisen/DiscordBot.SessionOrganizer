using Discord;

namespace ProjectSYNCS.Helpers;

/// <summary>A list shown one page at a time, and its ◀ ▶. Pages count from 0. A select menu's pages are <see cref="SelectPages"/>.</summary>
public static class Paging
{
    /// <summary>How many pages it takes, at least one.</summary>
    public static int Count(int items, int size) => Math.Max(1, (items + size - 1) / size);

    /// <summary>The page to show, and how many there are. <paramref name="asked"/> comes from a custom-id: any number is brought back to a page that exists.</summary>
    public static (int Page, int Pages) Of(int items, int size, int asked)
    {
        var pages = Count(items, size);
        return (Math.Clamp(asked, 0, pages - 1), pages);
    }

    /// <summary>
    /// ◀ and ▶, greyed out at the ends; <paramref name="id"/> gives the custom-id leading to a page. A greyed
    /// arrow leads one page outside the list, so the two never share an id, which Discord rejects even when
    /// disabled. For the same reason the row's verb is its own (<see cref="StatsPeriodUi"/>).
    /// </summary>
    public static ActionRowBuilder WithArrows(this ActionRowBuilder row, int page, int pages, Func<int, string> id) => row
        .WithButton("◀", id(page - 1), ButtonStyle.Secondary, disabled: page <= 0)
        .WithButton("▶", id(page + 1), ButtonStyle.Secondary, disabled: page >= pages - 1);
}
