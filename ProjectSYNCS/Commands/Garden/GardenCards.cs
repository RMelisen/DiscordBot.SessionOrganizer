using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /garden view — the garden as one Components V2 card: an overview, one line per plot with « Ouvrir »,
// and the plot card that button opens (everything about one plot, and what can be done to it), plus
// the two steps the owner's buttons open in place (buying a plot, enlarging one). Static and
// Context-free, so the checks measure them at the largest garden. Sent and redrawn with
// AllowedMentions.None: the helpers are <@id> pills, silent.
//
// One verb per control, so no id repeats on a message (a disabled button counts):
//   gdn:plot:{ownerId}:{plotId}  « Ouvrir » on the overview (and « Non » under the enlarge step) → BuildPlot
//   gdn:seed:{plotId}:{size} select of CropsFor, on an idle plot's card (the owner's); each option's label carries
//                          the seed price for that size (9.4.0; the older gdn:sow:{plotId} only answers Stale)
//   gdn:harv:{plotId}      « Récolter », on a ripe plot's card
//   gdn:harvall:{ownerId}:{n} « Tout récolter » on the overview (n: the page it was clicked on)
//   gdn:buy:{ownerId}      « Acheter une parcelle » → BuildBuy, whose select is gdn:pick:{ownerId}:{plotsOwned}:{price}
//                          (9.1.0; the older gdn:type:{ownerId}:{plotsOwned} only answers Stale)
//   gdn:grow:{ownerId}:{plotId} « Agrandir » on a plot's card → BuildGrow, whose « Agrandir » is gdn:growok:{plotId}:{toSize}
//   (the step carries the price it showed: the service refuses a stale one, GardenOutcome.Stale)
//   gdn:help:{ownerId}:{plotId} a neighbour's « Donner un coup de main », on a growing plot's card
//   gdn:page:{ownerId}:{n} the pagers, and « Retour » from a plot's card, the buy step or the stats card
//   gdn:stats:{ownerId}:{tab}:{page}:{back} « Statistiques » on the overview (anyone's), and the stats card's tabs → BuildStats;
//                          back is the overview page it came from, where « Retour » (gdn:page) lands
//   gdn:statpg:{ownerId}:{tab}:{page}:{back} the stats card's pagers (« Cultures »)
// Components: an overview page of six plots is 6 × 3 (a section, its text, its button) plus the
// heading, the footer, the owner's row and the pager — the checks measure it (GardenCardChecks prints the worst).
public static partial class GardenCards
{
    public const int PlotsPerPage = 6;

    private static readonly Color Green = new(0x5F, 0xA8, 0x5F);

    public static int Pages(int plots) => Math.Max(1, (plots + PlotsPerPage - 1) / PlotsPerPage);

    /// <summary>The page a plot is on, for redrawing after acting on it.</summary>
    public static int PageOf(GardenView view, int plotId) =>
        Math.Max(0, view.Plots.ToList().FindIndex(p => p.Id == plotId)) / PlotsPerPage;

    /// <summary>
    /// The overview as <paramref name="viewerId"/> sees it: one line per plot with « Ouvrir », and for the
    /// owner « Tout récolter » and « Acheter une parcelle ». Anyone may open a plot (a neighbour helps from
    /// its card). <paramref name="notice"/> is one public line of hers above it (a harvest, a purchase, a
    /// level-up). A page past the end shows the last one.
    /// </summary>
    public static MessageComponent Build(GardenView view, ulong viewerId, string ownerName, int page, DateTimeOffset now,
        string? notice = null)
    {
        var ownerId = view.Profile.UserId;
        var isOwner = viewerId == ownerId;
        var pages = Pages(view.Plots.Count);
        page = Math.Clamp(page, 0, pages - 1);
        var onPage = view.Plots.Skip(page * PlotsPerPage).Take(PlotsPerPage).ToList();

        var container = new ContainerBuilder().WithAccentColor(Green);
        if (!string.IsNullOrWhiteSpace(notice)) container.AddComponent(new TextDisplayBuilder(notice));
        container.AddComponent(new TextDisplayBuilder(
            $"## Potager de {GardenText.Safe(ownerName)}\n{GardenText.LevelLine(view.Profile.Xp)}"));
        container.AddComponent(new SeparatorBuilder());

        foreach (var plot in onPage)
            container.AddComponent(new SectionBuilder()
                .AddComponent(new TextDisplayBuilder(OverviewText(plot, now)))
                .WithAccessory(new ButtonBuilder("Ouvrir", $"gdn:plot:{ownerId}:{plot.Id}", ButtonStyle.Primary)));

        container.AddComponent(new SeparatorBuilder());
        container.AddComponent(new TextDisplayBuilder(Footer(isOwner, page, pages)));

        if (isOwner)
        {
            // Live while anything is in the ground, not only when something was ripe at drawing time: a
            // card left open must still harvest once its countdown passes (too early, the service says
            // so privately and redraws).
            var anyPlanted = view.Plots.Any(p => p.CropKey is not null);
            container.AddComponent(new ActionRowBuilder()
                .WithButton("Tout récolter", $"gdn:harvall:{ownerId}:{page}", ButtonStyle.Success, disabled: !anyPlanted)
                .WithButton("Acheter une parcelle", $"gdn:buy:{ownerId}", ButtonStyle.Primary)
                .WithButton("Statistiques", $"gdn:stats:{ownerId}:0:0:{page}", ButtonStyle.Primary));
        }
        else
            container.AddComponent(new ActionRowBuilder()
                .WithButton("Statistiques", $"gdn:stats:{ownerId}:0:0:{page}", ButtonStyle.Primary));

        var card = new ComponentBuilderV2().AddComponent(container);
        if (pages > 1)
            card.AddComponent(new ActionRowBuilder()
                .WithButton("◀", $"gdn:page:{ownerId}:{Math.Max(0, page - 1)}", ButtonStyle.Secondary, disabled: page == 0)
                .WithButton("▶", $"gdn:page:{ownerId}:{Math.Min(pages - 1, page + 1)}", ButtonStyle.Secondary, disabled: page >= pages - 1));
        return card.Build();
    }

    /// <summary>
    /// One plot, all of it: what grows and when, who helped; the next size's price is on « Agrandir ». The owner sows,
    /// harvests and enlarges here; anyone else gives a hand. « Retour » goes back to the plot's page.
    /// </summary>
    public static MessageComponent BuildPlot(GardenView view, GardenPlot plot, ulong viewerId, string ownerName, DateTimeOffset now,
        string? notice = null)
    {
        var ownerId = view.Profile.UserId;
        var isOwner = viewerId == ownerId;
        var type = GardenCatalog.Type(plot.TypeKey);
        var level = GardenRules.LevelFor(view.Profile.Xp);
        var crop = plot.CropKey is null ? null : GardenCatalog.Product(plot.CropKey);
        var ripe = crop is not null && GardenRules.IsReady(plot.ReadyAt, now);
        var growing = crop is not null && !ripe;

        var container = new ContainerBuilder().WithAccentColor(Green);
        if (!string.IsNullOrWhiteSpace(notice)) container.AddComponent(new TextDisplayBuilder(notice));
        var maxSize = type?.MaxSize ?? plot.Size;
        var area = type is null ? "" : $"{GardenText.AreaLabel(type, plot.Size)} · ";
        container.AddComponent(new TextDisplayBuilder(
            $"## {Name(plot)}\n-# Potager de {GardenText.Safe(ownerName)} · {area}taille {plot.Size}/{maxSize}"));
        container.AddComponent(new SeparatorBuilder());

        var lines = new List<string>();
        if (crop is null)
            lines.Add("*Libre : rien en terre.*");
        else
        {
            lines.Add($"{GardenText.ProductEmoji(crop)} {GardenText.Amount(crop, plot.Units)}");
            var sown = plot.SownAt is { } s ? $"Semé <t:{s.ToUnixTimeSeconds()}:R>" : null;
            var when = ripe ? "**prêt à récolter**" : plot.ReadyAt is { } at ? $"prêt <t:{at.ToUnixTimeSeconds()}:R>" : "en terre";
            lines.Add(sown is null ? Upper(when) : $"{sown} · {when}");
            // Helpers are the previous sowing's too on an idle plot: only a crop in the ground lists them.
            var helpers = view.HelpersByPlot.TryGetValue(plot.Id, out var h) && h.Count > 0
                ? " · " + string.Join(", ", h.Select(id => $"<@{id}>")) : "";
            lines.Add($"🤝 Coups de main : {plot.Helps}/{GardenRules.MaxHelps}{helpers}");
        }
        var helpable = !isOwner && growing && plot.Helps < GardenRules.MaxHelps;
        if (!isOwner && !helpable)
            lines.Add(GardenText.NothingToHelp);
        container.AddComponent(new TextDisplayBuilder(string.Join("\n", lines)));

        if (isOwner && crop is null && type is not null && SowSelect(plot, type, level) is { } sow)
            container.AddComponent(new ActionRowBuilder().WithSelectMenu(sow));

        var row = new ActionRowBuilder();
        if (isOwner && ripe)
            row.WithButton("Récolter", $"gdn:harv:{plot.Id}", ButtonStyle.Success);
        if (isOwner && type is not null && plot.Size < type.MaxSize)
            row.WithButton($"Agrandir - {PebbleEconomy.Cailloux(GardenRules.EnlargePrice(type, plot.Size + 1))}", $"gdn:grow:{ownerId}:{plot.Id}", ButtonStyle.Primary);
        if (helpable)
            row.WithButton("Donner un coup de main", $"gdn:help:{ownerId}:{plot.Id}", ButtonStyle.Primary, new Emoji("🤝"));
        row.WithButton("Retour", $"gdn:page:{ownerId}:{PageOf(view, plot.Id)}", ButtonStyle.Secondary);
        container.AddComponent(row);

        return new ComponentBuilderV2().AddComponent(container).Build();
    }

    /// <summary>The first step of buying: which kind of plot, at what price. The owner's, in place of the card.</summary>
    public static MessageComponent BuildBuy(ulong ownerId, int level, int plotsOwned)
    {
        // By opening level (stable: catalogue order within a level), since types are appended over time.
        var options = GardenCatalog.Types.Where(t => t.UnlockLevel <= level).OrderBy(t => t.UnlockLevel)
            .Select(t => new SelectMenuOptionBuilder(
                $"{t.Name}", t.Key,
                BuyDescription(t, level),
                new Emoji(t.Emoji)))
            .ToList();
        var container = new ContainerBuilder().WithAccentColor(Green)
            .AddComponent(new TextDisplayBuilder("## Nouvelle parcelle\n" +
                string.Format(GardenText.BuyIntro, PebbleEconomy.Cailloux(GardenRules.PlotPrice(plotsOwned)))))
            .AddComponent(new ActionRowBuilder().WithSelectMenu(
                new SelectMenuBuilder().WithCustomId($"gdn:pick:{ownerId}:{plotsOwned}:{GardenRules.PlotPrice(plotsOwned)}").WithPlaceholder("Choisir le terrain…").WithOptions(options)))
            .AddComponent(new ActionRowBuilder().WithButton("Retour", $"gdn:page:{ownerId}:0", ButtonStyle.Secondary));
        return new ComponentBuilderV2().AddComponent(container).Build();
    }

    /// <summary>The confirmation of enlarging a plot, with the next size's price. « Non » goes back to the plot's card.</summary>
    public static MessageComponent BuildGrow(ulong ownerId, GardenPlot plot)
    {
        var type = GardenCatalog.Type(plot.TypeKey)!;
        var price = GardenRules.EnlargePrice(type, plot.Size + 1);
        var container = new ContainerBuilder().WithAccentColor(Green)
            .AddComponent(new TextDisplayBuilder($"## {GardenText.PlotName(type, plot.Slot)}\n" +
                string.Format(GardenText.GrowIntro, GardenText.PlotName(type, plot.Slot), GardenText.AreaLabel(type, plot.Size),
                    GardenText.AreaLabel(type, plot.Size + 1), PebbleEconomy.Cailloux(price))))
            .AddComponent(new ActionRowBuilder()
                .WithButton($"Agrandir pour {PebbleEconomy.Cailloux(price)}", $"gdn:growok:{plot.Id}:{plot.Size + 1}", ButtonStyle.Success)
                .WithButton("Non", $"gdn:plot:{ownerId}:{plot.Id}", ButtonStyle.Secondary));
        return new ComponentBuilderV2().AddComponent(container).Build();
    }

    // « Potager 2 », or the stored key for a type the catalogue no longer knows.
    private static string Name(GardenPlot plot) =>
        GardenCatalog.Type(plot.TypeKey) is { } type ? GardenText.PlotName(type, plot.Slot) : plot.TypeKey;

    // One plot on the overview: its name and size, then what grows in it and when it is ripe.
    private static string OverviewText(GardenPlot plot, DateTimeOffset now)
    {
        var head = GardenCatalog.Type(plot.TypeKey) is { } type
            ? $"**{Name(plot)}** · {GardenText.AreaLabel(type, plot.Size)}" : $"**{Name(plot)}** · taille {plot.Size}";
        if (plot.CropKey is null || GardenCatalog.Product(plot.CropKey) is not { } crop)
            return head + "\n*Libre*";
        var when = GardenRules.IsReady(plot.ReadyAt, now) ? "**prêt à récolter**"
            : plot.ReadyAt is { } at ? $"prêt <t:{at.ToUnixTimeSeconds()}:R>" : "en terre";
        return $"{head}\n{GardenText.ProductEmoji(crop)} {GardenText.Amount(crop, plot.Units)} · {when}";
    }

    private static string Footer(bool isOwner, int page, int pages)
    {
        var hint = isOwner ? GardenText.OverviewHintOwner : GardenText.OverviewHintVisitor;
        return pages > 1 ? $"-# Page {page + 1}/{pages} · {hint}" : $"-# {hint}";
    }

    // What an idle plot can sow at this level, each with its seed price for the plot's size, or null when nothing (it cannot happen: a type opens with its first crop).
    private static SelectMenuBuilder? SowSelect(GardenPlot plot, PlotType type, int level)
    {
        var options = GardenCatalog.CropsFor(type.Key, level).Take(25)
            .Select(p => new SelectMenuOptionBuilder(
                $"{p.Name} · {PebbleEconomy.Cailloux(GardenRules.SeedPrice(p, type, plot.Size))} pour semer", p.Key,
                $"{p.GrowHours} h · {GardenText.Amount(p, GardenRules.Units(p, type, plot.Size))} · {GardenText.PriceLabel(p)} · +{p.Xp} XP",
                new Emoji(p.Emoji)))
            .ToList();
        return options.Count == 0 ? null : new SelectMenuBuilder()
            .WithCustomId($"gdn:seed:{plot.Id}:{plot.Size}")
            .WithPlaceholder("Semer…")
            .WithOptions(options);
    }

    private static string Upper(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // A buy option's line: the area, then what grows there, whole names only, cut with « … » to fit 100.
    // A guest type's crops are named once (« les cultures du Potager »), so the Champ's own still show.
    private static string BuyDescription(PlotType t, int level)
    {
        var crops = GardenCatalog.CropsFor(t.Key, level);
        var items = crops.Where(p => p.Types[0] != t.Key).Select(p => GardenCatalog.Type(p.Types[0])?.Name).OfType<string>().Distinct()
            .Select(n => $"les cultures du {n}")
            .Concat(crops.Where(p => p.Types[0] == t.Key).Select(p => p.Name)).ToList();
        var head = $"{GardenText.AreaLabel(t, 1)} · y pousse : ";
        for (var n = items.Count; n > 0; n--)
        {
            var text = head + string.Join(", ", items.Take(n)) + (n == items.Count ? "." : "…");
            if (text.Length <= 100) return text;
        }
        return Cap(head.TrimEnd(' ', ':'), 100);
    }

    private static string Cap(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
}
