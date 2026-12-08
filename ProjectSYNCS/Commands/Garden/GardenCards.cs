using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /garden view — the garden as one Components V2 card, and the two steps the owner's buttons open in
// place (buying a plot, enlarging one). Static and Context-free, so the checks measure it at the
// largest garden. Sent and redrawn with AllowedMentions.None: the helpers are <@id> pills, silent.
//
// One verb per control, so no id repeats on a message (a disabled button counts):
//   gdn:sow:{plotId}      select of CropsFor, on an idle plot (the owner's)
//   gdn:harv:{plotId}     « Récolter », on a ripe plot
//   gdn:harvall:{ownerId}:{n} « Tout récolter » (n: the page it was clicked on)
//   gdn:buy:{ownerId}     « Acheter une parcelle » → BuildBuy, whose select is gdn:type:{ownerId}:{plotsOwned}
//   gdn:grow:{ownerId}:{n} select of the page's enlargeable plots (value: the plot id) → BuildGrow,
//                         whose « Agrandir » is gdn:growok:{plotId}:{toSize}
//   (the step carries the price it showed: the service refuses a stale one, GardenOutcome.Stale)
//   gdn:help:{ownerId}:{n} a neighbour's select of the owner's growing plots (value: the plot id), on
//                         the visitor's card and the owner's (posted, anyone but the owner may use it)
//   gdn:page:{ownerId}:{n} the pagers, and the way back from a step
// Components: a page of six plots is at worst 6 × 3 (a ripe plot is a section with its button, an
// idle one a text with its select row) plus the heading, the footer and four rows — the checks
// measure it (GardenCardChecks prints the worst).
public static class GardenCards
{
    public const int PlotsPerPage = 6;

    private static readonly Color Green = new(0x5F, 0xA8, 0x5F);

    public static int Pages(int plots) => Math.Max(1, (plots + PlotsPerPage - 1) / PlotsPerPage);

    /// <summary>The page a plot is on, for redrawing after acting on it.</summary>
    public static int PageOf(GardenView view, int plotId) =>
        Math.Max(0, view.Plots.ToList().FindIndex(p => p.Id == plotId)) / PlotsPerPage;

    /// <summary>
    /// The garden as <paramref name="viewerId"/> sees it: the owner's card has the actions and the
    /// « coup de main » select (for neighbours who see it posted), anyone else's only the select. <paramref name="notice"/> is one public line of hers
    /// above it (a harvest, a purchase, a level-up). A page past the end shows the last one.
    /// </summary>
    public static MessageComponent Build(GardenView view, ulong viewerId, string ownerName, int page, DateTimeOffset now,
        string? notice = null)
    {
        var ownerId = view.Profile.UserId;
        var isOwner = viewerId == ownerId;
        var pages = Pages(view.Plots.Count);
        page = Math.Clamp(page, 0, pages - 1);
        var level = GardenRules.LevelFor(view.Profile.Xp);
        var onPage = view.Plots.Skip(page * PlotsPerPage).Take(PlotsPerPage).ToList();

        var container = new ContainerBuilder().WithAccentColor(Green);
        if (!string.IsNullOrWhiteSpace(notice)) container.AddComponent(new TextDisplayBuilder(notice));
        container.AddComponent(new TextDisplayBuilder(
            $"## 🌱 Potager de {GardenText.Safe(ownerName)}\n{GardenText.LevelLine(view.Profile.Xp)}"));
        container.AddComponent(new SeparatorBuilder());

        foreach (var plot in onPage)
        {
            var text = new TextDisplayBuilder(PlotText(plot, view, now));
            var type = GardenCatalog.Type(plot.TypeKey);
            var ripe = plot.CropKey is not null && GardenRules.IsReady(plot.ReadyAt, now);
            if (isOwner && ripe)
                container.AddComponent(new SectionBuilder().AddComponent(text)
                    .WithAccessory(new ButtonBuilder("Récolter", $"gdn:harv:{plot.Id}", ButtonStyle.Success)));
            else
            {
                container.AddComponent(text);
                if (isOwner && plot.CropKey is null && type is not null && SowSelect(plot, type, level) is { } sow)
                    container.AddComponent(new ActionRowBuilder().WithSelectMenu(sow));
            }
        }

        container.AddComponent(new SeparatorBuilder());
        container.AddComponent(new TextDisplayBuilder(Footer(level, page, pages)));

        if (isOwner)
        {
            // Live while anything is in the ground, not only when something was ripe at drawing time: a
            // card left open must still harvest once its countdown passes (too early, the service says
            // so privately and redraws, which also brings the plots' « Récolter » back).
            var anyPlanted = view.Plots.Any(p => p.CropKey is not null);
            container.AddComponent(new ActionRowBuilder()
                .WithButton("Tout récolter", $"gdn:harvall:{ownerId}:{page}", ButtonStyle.Success, new Emoji("🧺"), disabled: !anyPlanted)
                .WithButton("Acheter une parcelle", $"gdn:buy:{ownerId}", ButtonStyle.Primary, new Emoji("🪴")));
            if (GrowSelect(onPage, ownerId, page) is { } grow)
                container.AddComponent(new ActionRowBuilder().WithSelectMenu(grow));
        }
        // The help select is on the owner's card too, so a posted garden can be helped by whoever sees
        // it (the handler turns the owner away). A visitor with nothing to help is told why.
        if (HelpSelect(view, ownerId, page, now) is { } help)
            container.AddComponent(new ActionRowBuilder().WithSelectMenu(help));
        else if (!isOwner)
            container.AddComponent(new TextDisplayBuilder(GardenText.NothingToHelp));

        var card = new ComponentBuilderV2().AddComponent(container);
        if (pages > 1)
            card.AddComponent(new ActionRowBuilder()
                .WithButton("◀", $"gdn:page:{ownerId}:{Math.Max(0, page - 1)}", ButtonStyle.Secondary, disabled: page == 0)
                .WithButton("▶", $"gdn:page:{ownerId}:{Math.Min(pages - 1, page + 1)}", ButtonStyle.Secondary, disabled: page >= pages - 1));
        return card.Build();
    }

    /// <summary>The first step of buying: which kind of plot, at what price. The owner's, in place of the card.</summary>
    public static MessageComponent BuildBuy(ulong ownerId, int level, int plotsOwned)
    {
        var options = GardenCatalog.Types.Where(t => t.UnlockLevel <= level)
            .Select(t => new SelectMenuOptionBuilder(
                $"{t.Name}", t.Key,
                Cap("Y pousse : " + string.Join(", ", GardenCatalog.CropsFor(t.Key, level).Select(p => p.Name)) + ".", 100),
                new Emoji(t.Emoji)))
            .ToList();
        var container = new ContainerBuilder().WithAccentColor(Green)
            .AddComponent(new TextDisplayBuilder("## 🪴 Nouvelle parcelle\n" +
                string.Format(GardenText.BuyIntro, PebbleEconomy.Cailloux(GardenRules.PlotPrice(plotsOwned)))))
            .AddComponent(new ActionRowBuilder().WithSelectMenu(
                new SelectMenuBuilder().WithCustomId($"gdn:type:{ownerId}:{plotsOwned}").WithPlaceholder("Choisir le terrain…").WithOptions(options)))
            .AddComponent(new ActionRowBuilder().WithButton("Retour", $"gdn:page:{ownerId}:0", ButtonStyle.Secondary));
        return new ComponentBuilderV2().AddComponent(container).Build();
    }

    /// <summary>The confirmation of enlarging a plot, with the next size's price. « Non » goes back to <paramref name="page"/>.</summary>
    public static MessageComponent BuildGrow(ulong ownerId, GardenPlot plot, int page)
    {
        var type = GardenCatalog.Type(plot.TypeKey)!;
        var price = GardenRules.EnlargePrice(type, plot.Size + 1);
        var container = new ContainerBuilder().WithAccentColor(Green)
            .AddComponent(new TextDisplayBuilder($"## {type.Emoji} {GardenText.PlotName(type, plot.Slot)}\n" +
                string.Format(GardenText.GrowIntro, GardenText.PlotName(type, plot.Slot), plot.Size, plot.Size + 1, PebbleEconomy.Cailloux(price))))
            .AddComponent(new ActionRowBuilder()
                .WithButton($"Agrandir pour {PebbleEconomy.Cailloux(price)}", $"gdn:growok:{plot.Id}:{plot.Size + 1}", ButtonStyle.Success)
                .WithButton("Non", $"gdn:page:{ownerId}:{page}", ButtonStyle.Secondary));
        return new ComponentBuilderV2().AddComponent(container).Build();
    }

    // One plot: its name and size, then what grows in it and when it is ripe, then who helped.
    private static string PlotText(GardenPlot plot, GardenView view, DateTimeOffset now)
    {
        var type = GardenCatalog.Type(plot.TypeKey);
        var head = $"{type?.Emoji ?? "🌱"} **{(type is null ? plot.TypeKey : GardenText.PlotName(type, plot.Slot))}** · taille {plot.Size}";
        if (plot.CropKey is null || GardenCatalog.Product(plot.CropKey) is not { } crop)
            return head + "\n*Libre : rien en terre.*";

        var ripe = GardenRules.IsReady(plot.ReadyAt, now);
        var when = ripe ? "**prêt à récolter**" : plot.ReadyAt is { } at ? $"prêt <t:{at.ToUnixTimeSeconds()}:R>" : "en terre";
        var text = $"{head}\n{GardenText.ProductLabel(crop)} ×{plot.Units} · {when}";
        // Helpers are the previous sowing's too on an idle plot: only a crop in the ground lists them.
        if (view.HelpersByPlot.TryGetValue(plot.Id, out var helpers) && helpers.Count > 0)
            text += $"\n🤝 {helpers.Count} : {string.Join(", ", helpers.Select(h => $"<@{h}>"))}";
        return text;
    }

    private static string Footer(int level, int page, int pages)
    {
        var parts = new List<string>();
        if (pages > 1) parts.Add($"Page {page + 1}/{pages}");
        for (var next = level + 1; next <= GardenRules.MaxLevel; next++)
            if (GardenText.UnlockedAt(next) is { } opens)
            {
                parts.Add($"Au niveau {next} : {opens}");
                break;
            }
        return parts.Count == 0 ? "-# Rien ne presse : tout pousse à son rythme." : "-# " + string.Join(" · ", parts);
    }

    // What an idle plot can sow at this level, or null when nothing (it cannot happen: a type opens with its first crop).
    private static SelectMenuBuilder? SowSelect(GardenPlot plot, PlotType type, int level)
    {
        var options = GardenCatalog.CropsFor(type.Key, level).Take(25)
            .Select(p => new SelectMenuOptionBuilder(
                p.Name, p.Key,
                $"{p.GrowHours} h · ×{GardenRules.Units(p, type, plot.Size)} · +{p.Xp} XP",
                new Emoji(p.Emoji)))
            .ToList();
        return options.Count == 0 ? null : new SelectMenuBuilder()
            .WithCustomId($"gdn:sow:{plot.Id}")
            .WithPlaceholder($"Semer sur {GardenText.PlotName(type, plot.Slot)}…")
            .WithOptions(options);
    }

    // The page's plots that can still grow bigger, each with the price of its next size.
    private static SelectMenuBuilder? GrowSelect(IReadOnlyList<GardenPlot> onPage, ulong ownerId, int page)
    {
        var options = onPage
            .Where(p => GardenCatalog.Type(p.TypeKey) is { } t && p.Size < t.MaxSize)
            .Select(p =>
            {
                var t = GardenCatalog.Type(p.TypeKey)!;
                return new SelectMenuOptionBuilder(
                    $"{GardenText.PlotName(t, p.Slot)} → taille {p.Size + 1}",
                    p.Id.ToString(),
                    PebbleEconomy.Cailloux(GardenRules.EnlargePrice(t, p.Size + 1)),
                    new Emoji(t.Emoji));
            })
            .ToList();
        return options.Count == 0 ? null : new SelectMenuBuilder()
            .WithCustomId($"gdn:grow:{ownerId}:{page}")
            .WithPlaceholder("Agrandir une parcelle…")
            .WithOptions(options);
    }

    // A visitor's « Donner un coup de main »: the owner's plots still growing, soonest ripe first.
    private static SelectMenuBuilder? HelpSelect(GardenView view, ulong ownerId, int page, DateTimeOffset now)
    {
        var options = view.Plots
            .Where(p => p.CropKey is not null && p.ReadyAt is { } r && !GardenRules.IsReady(r, now) && p.Helps < GardenRules.MaxHelps
                        && GardenCatalog.Product(p.CropKey) is not null)
            .OrderBy(p => p.ReadyAt)
            .Take(25)
            .Select(p =>
            {
                var type = GardenCatalog.Type(p.TypeKey);
                var crop = GardenCatalog.Product(p.CropKey!)!;
                var left = (long)Math.Ceiling((p.ReadyAt!.Value - now).TotalMinutes);
                return new SelectMenuOptionBuilder(
                    Cap($"{crop.Name} · {(type is null ? p.TypeKey : GardenText.PlotName(type, p.Slot))}", 100),
                    p.Id.ToString(),
                    $"Prêt dans {LevelCardUi.Duration(left)} · {p.Helps}/{GardenRules.MaxHelps} coups de main",
                    new Emoji(crop.Emoji));
            })
            .ToList();
        return options.Count == 0 ? null : new SelectMenuBuilder()
            .WithCustomId($"gdn:help:{ownerId}:{page}")
            .WithPlaceholder("Donner un coup de main…")
            .WithOptions(options);
    }

    private static string Cap(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
}
