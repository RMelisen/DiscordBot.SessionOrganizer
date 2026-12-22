using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Commands;

public enum GraveSort { Recent, Longest }

// /plynling graveyard — every dead Plynling in the server (or one person's), five per page,
// each with its memorial as the picture. Components V2, like /leaderboard, and for the same
// budget: a row with a picture costs three components; 5 rows + two button rows = 24/40.
//
// Two button rows, two verbs: `grave:sort:` and `grave:page:`. Both encode the same state,
// so sharing a verb would collide by construction (COMPONENT_CUSTOM_ID_DUPLICATED). The
// buttons are handled in PlynlingComponentHandler; this class only draws.
public static class PlynlingGraveyardCards
{
    public const int PageSize = 5;

    // Ties break on id so the order is stable across re-renders.
    public static List<Plynling> Order(IEnumerable<Plynling> graves, GraveSort sort, DateTimeOffset now) =>
        sort == GraveSort.Longest
            ? graves.OrderByDescending(p => PlynlingLife.Age(p, now)).ThenBy(p => p.Id).ToList()
            : graves.OrderByDescending(p => p.DiedAt).ThenBy(p => p.Id).ToList();

    public static GraveSortLabel Label(GraveSort sort) => sort == GraveSort.Longest
        ? new GraveSortLabel("plus longues vies", "⏳ Plus longue vie")
        : new GraveSortLabel("plus récents", "🕯️ Plus récents");

    public static MessageComponent BuildPage(
        IReadOnlyList<Plynling> graves, GraveSort sort, ulong owner, int page, DateTimeOffset now)
    {
        var ordered = Order(graves, sort, now);
        (page, var totalPages) = Paging.Of(ordered.Count, PageSize, page);

        var container = new ContainerBuilder()
            .WithAccentColor(new Color(0x5A5E78))
            .AddComponent(new TextDisplayBuilder(PlynlingCardUi.GraveyardTitle(owner, Label(sort))));

        if (ordered.Count == 0)
            container.AddComponent(new TextDisplayBuilder(PlynlingCardUi.EmptyGraveyard(owner)));

        foreach (var plynling in ordered.Skip(page * PageSize).Take(PageSize))
        {
            var tier = PlynlingCatalog.MemorialTier(plynling);
            container.AddComponent(new SectionBuilder()
                .WithAccessory(new ThumbnailBuilder()
                    .WithMedia(new UnfurledMediaItemProperties(PlynlingArt.Memorial(plynling.Species, tier)))
                    .WithDescription(PlynlingCatalog.MemorialName(tier)))
                .AddComponent(new TextDisplayBuilder(PlynlingCardUi.GraveLine(plynling, now))));
        }

        container.AddComponent(new TextDisplayBuilder($"-# Page {page + 1}/{totalPages} · {FrenchText.Count(ordered.Count, "tombe", "tombes")}"));

        var sortRow = new ActionRowBuilder();
        foreach (var candidate in new[] { GraveSort.Recent, GraveSort.Longest })
            sortRow.WithButton(Label(candidate).Button, $"grave:sort:{candidate}:{owner}:0",
                candidate == sort ? ButtonStyle.Primary : ButtonStyle.Secondary, disabled: candidate == sort);

        return new ComponentBuilderV2()
            .AddComponent(container)
            .AddComponent(sortRow)
            .AddComponent(new ActionRowBuilder().WithArrows(page, totalPages, n => $"grave:page:{sort}:{owner}:{n}"))
            .Build();
    }
}
