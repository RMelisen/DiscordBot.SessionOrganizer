using Discord;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// The filter row every ranking command shows, in one place.
/// </summary>
/// <remarks>
/// <c>/emotestats</c> and <c>/goodbot</c> offer the same three windows, and two
/// commands labelling the same filter differently would read as a bug. The labels are
/// user-facing French; the custom-id prefix is what differs between callers.
/// </remarks>
public static class StatsPeriodUi
{
    /// <summary>The three windows, in the order they are shown.</summary>
    public static readonly StatsPeriod[] All =
        { StatsPeriod.Month, StatsPeriod.Week, StatsPeriod.AllTime };

    public static string Label(StatsPeriod period) => period switch
    {
        StatsPeriod.Month => "30 jours",
        StatsPeriod.Week => "7 jours",
        _ => "Depuis toujours",
    };

    /// <summary>The window a custom-id names, or the command's own when it isn't one.</summary>
    public static StatsPeriod Parse(string text, StatsPeriod fallback) =>
        Enum.TryParse<StatsPeriod>(text, out var period) ? period : fallback;

    /// <summary>
    /// Adds the filter buttons to a row. Ids are built as
    /// <c>{idPrefix}:{period}:0</c> — changing the window always resets to page 0,
    /// since the ranking is a different list and page 4 of the old one means nothing.
    /// The active filter is highlighted and disabled, so it reads as the current view
    /// rather than an available action.
    /// </summary>
    /// <remarks>
    /// <para><b><paramref name="idPrefix"/> must not be the prefix the caller's paging
    /// buttons use.</b> Discord rejects a message whose components share a custom-id —
    /// with <c>COMPONENT_CUSTOM_ID_DUPLICATED</c>, and regardless of either being
    /// disabled — and the active filter's id here is exactly
    /// <c>{prefix}:{currentPeriod}:0</c>, which is also what a "◀" pointing at page 0
    /// would produce from the same prefix. Every caller therefore gives its filter row
    /// its own verb (<c>…:win:</c>) and keeps paging on another (<c>…:view:</c> /
    /// <c>…:page:</c>), with a handler for each.</para>
    /// <para>This is not hypothetical: it shipped, and it takes 2+ pages and one click
    /// on "▶" to hit.</para>
    /// </remarks>
    public static ActionRowBuilder AddFilterRow(
        this ActionRowBuilder builder, string idPrefix, StatsPeriod active)
    {
        foreach (var period in All)
        {
            builder.WithButton(
                Label(period),
                $"{idPrefix}:{period}:0",
                period == active ? ButtonStyle.Primary : ButtonStyle.Secondary,
                disabled: period == active);
        }
        return builder;
    }
}
