using Discord;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Commands;

/// <summary>What a ranking shows over one period: its rows best first, their rank left out.</summary>
public sealed record Ranking(string Title, Color Color, IReadOnlyList<string> Rows, string EmptyLine, string Footer);

/// <summary>
/// A ranking command shown as an embed: twenty rows a page, the period filters, ◀ ▶ (/goodbot, /emotestats).
/// Mentions in an embed never ping, so a board can name twenty people.
/// </summary>
/// <remarks>
/// The buttons carry the whole view (<c>{prefix}:win:{period}:0</c>, <c>{prefix}:view:{period}:{page}</c>), since a
/// handler has no memory of what was on screen. Two verbs, one behaviour: see <see cref="StatsPeriodUi"/>.
/// The two handlers stay in each module (Discord.Net only reads the ones a module declares itself) and call
/// <see cref="ShowAsync"/>.
/// </remarks>
public abstract class RankingModule(string prefix, StatsPeriod opensOn) : SyncsModuleBase
{
    private const int PageSize = 20;

    protected abstract Task<Ranking> LoadAsync(StatsPeriod period);

    /// <summary>The first page, as the answer to a deferred command.</summary>
    protected async Task PostAsync() => await SendCardAsync(Build(prefix, await LoadAsync(opensOn), opensOn, 0));

    /// <summary>A click on a filter or an arrow: the message turns to that view.</summary>
    protected async Task ShowAsync(string periodStr, string pageStr)
    {
        await DeferAsync();
        var period = StatsPeriodUi.Parse(periodStr, opensOn);
        int.TryParse(pageStr, out var page);
        await ShowCardAsync(Build(prefix, await LoadAsync(period), period, page));
    }

    /// <summary>One page of it. Static and Context-free, so the checks can measure a full one.</summary>
    public static (Embed Embed, MessageComponent Buttons) Build(string prefix, Ranking ranking, StatsPeriod period, int asked)
    {
        var (page, pages) = Paging.Of(ranking.Rows.Count, PageSize, asked);
        var first = page * PageSize;
        var rows = ranking.Rows.Skip(first).Take(PageSize).Select((row, i) => $"**{first + i + 1}.** {row}");

        var embed = new EmbedBuilder()
            .WithTitle($"{ranking.Title} — {StatsPeriodUi.Label(period)}")
            .WithDescription(ranking.Rows.Count == 0 ? ranking.EmptyLine : string.Join("\n", rows))
            .WithColor(ranking.Color)
            .WithFooter($"Page {page + 1}/{pages} — {ranking.Footer}")
            .Build();
        var buttons = new ComponentBuilder()
            .AddRow(new ActionRowBuilder().AddFilterRow($"{prefix}:win", period))
            .AddRow(new ActionRowBuilder().WithArrows(page, pages, n => $"{prefix}:view:{period}:{n}"))
            .Build();
        return (embed, buttons);
    }
}
