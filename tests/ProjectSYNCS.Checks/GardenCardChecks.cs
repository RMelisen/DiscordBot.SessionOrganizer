using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

// 77 (cards). Le potager's card, built in memory with no database: at the largest garden the
// simulation reaches (12 plots, three helpers each, every emoji a 35-character custom markup), on a
// new garden, as a visitor, on every page, and the two in-place steps (buying, enlarging). Components
// V2's caps (40 components, 4000 characters), Discord's label and option caps, no duplicate
// custom-id, and who may press what.
public static class GardenCardChecks
{
    private static Action<string> _fail = _ => { };

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("garden cards: " + what);
    }

    private const ulong Owner = 1000, Visitor = 2000;

    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    public static void Cards(Action<string> fail)
    {
        _fail = fail;
        try { Run(); }
        catch (Exception ex) { Expect(false, "threw: " + ex); }
    }

    // What a plot is doing in a built garden.
    private enum Fill { Growing, Ready, Idle, Mixed }

    // A garden of `plots` plots (types in catalogue order), at the given level, every plot in `fill`.
    private static GardenView Garden(int plots, int level, int size, Fill fill, int helpers)
    {
        var profile = new GardenProfile { Id = 1, GuildId = 10, UserId = Owner, Xp = GardenRules.XpFor(level) };
        var list = new List<GardenPlot>();
        var helps = new Dictionary<int, IReadOnlyList<ulong>>();
        for (var i = 0; i < plots; i++)
        {
            var type = GardenCatalog.Types.Where(t => t.UnlockLevel <= level).ElementAt(i % GardenCatalog.Types.Count(t => t.UnlockLevel <= level));
            var crop = GardenCatalog.CropsFor(type.Key, level).Last();
            var f = fill == Fill.Mixed ? (Fill)(i % 3) : fill;
            var plot = new GardenPlot { Id = 100 + i, GuildId = 10, UserId = Owner, Slot = i + 1, TypeKey = type.Key, Size = Math.Min(size, type.MaxSize) };
            if (f != Fill.Idle)
            {
                plot.CropKey = crop.Key;
                plot.SownAt = Now.AddHours(-3);
                plot.ReadyAt = f == Fill.Ready ? Now.AddMinutes(-5) : Now.AddHours(crop.GrowHours - 3);
                plot.Units = GardenRules.Units(crop, type, plot.Size);
                plot.Helps = Math.Min(helpers, GardenRules.MaxHelps);
            }
            list.Add(plot);
            helps[plot.Id] = Enumerable.Range(0, helpers).Select(h => 5000UL + (ulong)h).ToList();   // idle plots keep the last sowing's helpers
        }
        return new GardenView(profile, list, helps);
    }

    private static void Run()
    {
        // Products show their catalogue emoji (no drawn icons), so the card is measured as sent.
        try
        {
            var worstCount = 0;
            var largest = new[]
            {
                ("largest, growing", Garden(12, 20, 3, Fill.Growing, 3)),
                ("largest, ready", Garden(12, 20, 3, Fill.Ready, 3)),
                ("largest, idle", Garden(12, 20, 3, Fill.Idle, 3)),
                ("largest, mixed", Garden(12, 20, 3, Fill.Mixed, 3)),
                ("a very large one", Garden(25, 20, 4, Fill.Idle, 3)),
                ("a new garden", Garden(1, 1, 1, Fill.Idle, 0)),
                ("a small one", Garden(3, 5, 1, Fill.Mixed, 1)),
            };
            foreach (var (name, view) in largest)
            {
                var pages = GardenCards.Pages(view.Plots.Count);
                for (var page = 0; page < pages; page++)
                {
                    foreach (var (who, viewer) in new[] { ("owner", Owner), ("visitor", Visitor) })
                    {
                        var card = GardenCards.Build(view, viewer, "Un nom \\ *long* " + new string('x', 32), page, Now,
                            notice: "🥕 une ligne de plus, courte et publique.");
                        Shape($"{name}/{who}/page {page + 1}", card, ref worstCount);
                        var ids = AllIds(card);
                        if (viewer == Visitor)
                            Expect(!ids.Any(id => id.StartsWith("gdn:sow") || id.StartsWith("gdn:harv") || id.StartsWith("gdn:buy") || id.StartsWith("gdn:grow")),
                                $"{name}/page {page + 1}: a visitor can only help");
                        else
                            Expect(ids.Where(id => id.StartsWith("gdn:help")).All(id => id == $"gdn:help:{Owner}:{page}"),
                                $"{name}/page {page + 1}: the owner's card helps only this garden");
                    }
                }
            }
            Console.WriteLine($"garden card at worst: {worstCount} components");

            // Page sizes and clamping.
            Expect(GardenCards.PlotsPerPage == 6, "six plots a page");
            Expect(GardenCards.Pages(0) == 1 && GardenCards.Pages(6) == 1 && GardenCards.Pages(7) == 2 && GardenCards.Pages(12) == 2 && GardenCards.Pages(13) == 3,
                "page counts at the edges");
            var twelve = Garden(12, 20, 3, Fill.Growing, 3);
            var past = Texts(GardenCards.Build(twelve, Owner, "A", 99, Now)).ToList();
            Expect(past.Any(t => t.Contains("Page 2/2")), "a page past the end shows the last one");
            var first = string.Join("\n", Texts(GardenCards.Build(twelve, Owner, "A", 0, Now)));
            var second = string.Join("\n", Texts(GardenCards.Build(twelve, Owner, "A", 1, Now)));
            Expect(first.Contains("n°1") && first.Contains("n°6") && !first.Contains("n°7") && second.Contains("n°7") && second.Contains("n°12"),
                "the pages split the plots by slot");
            Expect(Selects(GardenCards.Build(twelve, Owner, "A", 0, Now)).All(s => !s.CustomId.StartsWith("gdn:grow:") || s.Options.All(o => int.Parse(o.Value) < 106)),
                "the enlarge select lists only the page's plots");

            // The owner's actions, in the right place.
            var mixed = Garden(6, 20, 1, Fill.Mixed, 0);
            var mixedIds = AllIds(GardenCards.Build(mixed, Owner, "A", 0, Now));
            Expect(mixedIds.Contains($"gdn:harvall:{Owner}:0") && mixedIds.Contains($"gdn:buy:{Owner}"), "harvest-all and buy are on the owner's card");
            Expect(mixed.Plots.Where(p => p.CropKey is null).All(p => mixedIds.Contains($"gdn:sow:{p.Id}")), "every idle plot has its sow select");
            Expect(mixed.Plots.Where(p => p.CropKey is not null && GardenRules.IsReady(p.ReadyAt, Now)).All(p => mixedIds.Contains($"gdn:harv:{p.Id}")),
                "every ripe plot has its harvest button");
            Expect(!mixed.Plots.Where(p => p.CropKey is not null && !GardenRules.IsReady(p.ReadyAt, Now)).Any(p => mixedIds.Contains($"gdn:harv:{p.Id}") || mixedIds.Contains($"gdn:sow:{p.Id}")),
                "a growing plot has no harvest and no sow");
            var sow = Selects(GardenCards.Build(mixed, Owner, "A", 0, Now)).First(s => s.CustomId.StartsWith("gdn:sow:"));
            var sowPlot = mixed.Plots.Single(p => $"gdn:sow:{p.Id}" == sow.CustomId);
            Expect(sow.Options.Select(o => o.Value).SequenceEqual(GardenCatalog.CropsFor(sowPlot.TypeKey, 20).Select(c => c.Key)), "the sow select lists CropsFor");

            // A posted card can be helped: the owner's card carries the same help select as a visitor's,
            // and no « Rien à aider » line when nothing grows (the owner needs no excuse).
            var ownerHelp = Selects(GardenCards.Build(mixed, Owner, "A", 0, Now)).SingleOrDefault(s => s.CustomId == $"gdn:help:{Owner}:0");
            var visitorHelp = Selects(GardenCards.Build(mixed, Visitor, "A", 0, Now)).SingleOrDefault(s => s.CustomId == $"gdn:help:{Owner}:0");
            Expect(ownerHelp is not null && visitorHelp is not null && ownerHelp.Options.Select(o => o.Value).SequenceEqual(visitorHelp.Options.Select(o => o.Value)),
                "the owner's posted card offers the neighbours' help select");
            var ownerNothing = GardenCards.Build(Garden(3, 20, 1, Fill.Ready, 0), Owner, "A", 0, Now);
            Expect(!Selects(ownerNothing).Any(s => s.CustomId.StartsWith("gdn:help:")) && !Texts(ownerNothing).Any(t => t.Contains("Rien à aider")),
                "nothing growing: no help select and no excuse on the owner's card");

            // « Tout récolter » stays live while anything is in the ground, so a card left open still
            // harvests once a countdown passes; with the ground empty it is off.
            ButtonComponent HarvAll(GardenView v) => Buttons(GardenCards.Build(v, Owner, "A", 0, Now)).Single(b => b.CustomId.StartsWith("gdn:harvall:"));
            Expect(HarvAll(Garden(3, 20, 1, Fill.Growing, 0)).IsDisabled != true, "« Tout récolter » is live while crops only grow");
            Expect(HarvAll(Garden(3, 20, 1, Fill.Idle, 0)).IsDisabled == true, "« Tout récolter » is off with nothing in the ground");

            // A new garden: the free Potager, one idle plot, level 1.
            var fresh = Garden(1, 1, 1, Fill.Idle, 0);
            var freshText = string.Join("\n", Texts(GardenCards.Build(fresh, Owner, "Nouveau", 0, Now)));
            Expect(freshText.Contains("Niveau 1") && freshText.Contains("Potager"), "a new garden shows its level and its Potager");
            Expect(Selects(GardenCards.Build(fresh, Owner, "Nouveau", 0, Now)).Single(s => s.CustomId.StartsWith("gdn:sow:")).Options.Count == 2,
                "a new garden can sow carotte and salade");

            // The visitor: the select lists growing, not-ready plots of the owner; none → no select and a plain line.
            var grow = Garden(4, 20, 1, Fill.Mixed, 1);
            var help = Selects(GardenCards.Build(grow, Visitor, "A", 0, Now)).Single(s => s.CustomId == $"gdn:help:{Owner}:0");
            var growing = grow.Plots.Where(p => p.CropKey is not null && !GardenRules.IsReady(p.ReadyAt, Now)).Select(p => p.Id.ToString()).ToList();
            Expect(help.Options.Select(o => o.Value).SequenceEqual(growing), "the help select lists exactly the growing plots");
            var nothing = Garden(3, 20, 1, Fill.Ready, 0);
            var nothingCard = GardenCards.Build(nothing, Visitor, "A", 0, Now);
            Expect(!Selects(nothingCard).Any(), "no growing plot: no select for a visitor");
            Expect(Texts(nothingCard).Any(t => t.Contains("Rien à aider")), "no growing plot: a plain line says why");

            // A plot that has had its MaxHelps is not offered; with none left, no select and the plain line.
            var full = Garden(3, 20, 1, Fill.Growing, GardenRules.MaxHelps);
            var fullCard = GardenCards.Build(full, Visitor, "A", 0, Now);
            Expect(!Selects(fullCard).Any() && Texts(fullCard).Any(t => t.Contains("Rien à aider")), "plots with all their helps: no help select");
            var oneFull = Garden(3, 20, 1, Fill.Growing, 0);
            oneFull.Plots[0].Helps = GardenRules.MaxHelps;
            var oneFullHelp = Selects(GardenCards.Build(oneFull, Visitor, "A", 0, Now)).Single(s => s.CustomId == $"gdn:help:{Owner}:0");
            Expect(oneFullHelp.Options.Count == 2 && oneFullHelp.Options.All(o => o.Value != oneFull.Plots[0].Id.ToString()), "the full plot is left out of the help select");
            Expect(Buttons(GardenCards.Build(Garden(1, 20, 1, Fill.Idle, 0), Owner, "A", 0, Now)).Single(b => b.CustomId.StartsWith("gdn:buy:")).Style == ButtonStyle.Primary,
                "« Acheter une parcelle » is blurple (it opens the next step)");

            // Helpers show only on a plot with a crop in the ground.
            var idleWithHelpers = string.Join("\n", Texts(GardenCards.Build(Garden(1, 1, 1, Fill.Idle, 3), Owner, "A", 0, Now)));
            Expect(!idleWithHelpers.Contains("<@5000>"), "an idle plot does not list the last sowing's helpers");
            var growingWithHelpers = string.Join("\n", Texts(GardenCards.Build(Garden(1, 1, 1, Fill.Growing, 2), Owner, "A", 0, Now)));
            Expect(growingWithHelpers.Contains("<@5000>") && growingWithHelpers.Contains("<@5001>") && growingWithHelpers.Contains("🤝 2"), "a growing plot lists its helpers");

            // The two steps.
            var buy = GardenCards.BuildBuy(Owner, 20, 12);
            Shape("buy step", buy, ref worstCount);
            Expect(Selects(buy).Single().CustomId == $"gdn:type:{Owner}:12" && Selects(buy).Single().Options.Count == GardenCatalog.Types.Count,
                "the buy step lists every unlocked type");
            Expect(Selects(GardenCards.BuildBuy(Owner, 1, 1)).Single().Options.Count == 1, "a level-1 garden can only buy a Potager");
            Expect(Texts(buy).Any(t => t.Contains(PebbleEconomy.Cailloux(GardenRules.PlotPrice(12)))), "the buy step shows the price");
            var plot = twelve.Plots[0];
            var confirm = GardenCards.BuildGrow(Owner, plot, 0);
            Shape("grow step", confirm, ref worstCount);
            Expect(AllIds(confirm).Contains($"gdn:growok:{plot.Id}:{plot.Size + 1}"), "the grow step confirms with growok");
            Expect(Texts(confirm).Any(t => t.Contains(PebbleEconomy.Cailloux(GardenRules.EnlargePrice(GardenCatalog.Type(plot.TypeKey)!, plot.Size + 1)))),
                "the grow step shows the next size's price");

            // The ids carry what the step priced: every page, type and growok id parses and stays unique.
            var shapes = new List<string>();
            shapes.AddRange(AllIds(buy));
            shapes.AddRange(AllIds(confirm));
            foreach (var (_, view) in largest)
                for (var page = 0; page < GardenCards.Pages(view.Plots.Count); page++)
                    shapes.AddRange(AllIds(GardenCards.Build(view, Owner, "A", page, Now)).Where(i => i.StartsWith("gdn:page:")));
            foreach (var id in shapes.Where(i => i.StartsWith("gdn:page:") || i.StartsWith("gdn:type:") || i.StartsWith("gdn:growok:")))
            {
                var parts = id.Split(':');
                var ok = parts.Length == 4 && ulong.TryParse(parts[2], out _) && int.TryParse(parts[3], out var n) && n >= 0;
                Expect(ok, $"id {id} has the shape gdn:verb:{{id}}:{{number}}");
            }

            // The new badge: known, a palier, counted from a stored count, writable.
            var info = MemberBadges.ByKey("voisin");
            Expect(info is { Kind: MemberBadgeKind.Palier, Name: "Bon voisin" } && info.Thresholds.SequenceEqual(new long[] { 5, 25, 75, 200, 500 }), "voisin is a palier « Bon voisin »");
            Expect(MemberBadges.IsAwardable(1, MemberBadges.Keys.Voisin) && !MemberBadges.IsAwardable(0, MemberBadges.Keys.Voisin), "voisin is awardable in a guild only");
            var facts = new MemberBadgeFacts(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, false, null,
                new Dictionary<string, StoredBadge> { ["voisin"] = new(25, Now) });
            Expect(MemberBadges.Evaluate(facts, Now).Single(s => s.Info.Key == "voisin").Tier == CollectionTier.Silver, "voisin is counted from its stored count (25 = Argent)");
        }
        finally { ItemEmojis.Clear(); }   // back to the fallbacks, like the other sections
    }

    // The shared caps of one card.
    private static void Shape(string name, MessageComponent card, ref int worst)
    {
        var parts = card.Components.Select(EconomySinkChecks.Measure).ToList();
        var (text, count) = (parts.Sum(p => p.Text), parts.Sum(p => p.Count));
        worst = Math.Max(worst, count);
        Expect(count <= 40, $"{name}: ≤ 40 components (has {count})");
        Expect(text <= 4000, $"{name}: ≤ 4000 characters (has {text})");
        var ids = AllIds(card);
        Expect(ids.Distinct().Count() == ids.Count, $"{name}: no duplicate custom-id ({string.Join(", ", ids.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key))})");
        Expect(ids.All(i => i.Length <= 100), $"{name}: custom-id ≤ 100");
        Expect(Buttons(card).All(b => (b.Label?.Length ?? 0) <= 80), $"{name}: button label ≤ 80");
        Expect(Selects(card).All(s => (s.Placeholder?.Length ?? 0) <= 150 && s.Options.All(o => o.Label.Length <= 100 && (o.Description?.Length ?? 0) <= 100)), $"{name}: select label caps");
        Expect(Selects(card).All(s => s.Options.Count is >= 1 and <= 25), $"{name}: 1..25 options");
        Expect(Walk(card.Components).OfType<ActionRowComponent>().All(r => r.Components.Count <= 5), $"{name}: ≤ 5 per row");
    }

    private static IEnumerable<IMessageComponent> Walk(IEnumerable<IMessageComponent> components)
    {
        foreach (var c in components)
        {
            yield return c;
            IEnumerable<IMessageComponent> kids = c switch
            {
                ContainerComponent x => x.Components,
                SectionComponent x => x.Accessory is null ? x.Components : x.Components.Append(x.Accessory),
                ActionRowComponent x => x.Components,
                _ => Array.Empty<IMessageComponent>(),
            };
            foreach (var k in Walk(kids)) yield return k;
        }
    }

    private static IEnumerable<IMessageComponent> Walk(MessageComponent card) => Walk(card.Components);

    private static List<ButtonComponent> Buttons(MessageComponent card) => Walk(card).OfType<ButtonComponent>().ToList();

    private static List<SelectMenuComponent> Selects(MessageComponent card) => Walk(card).OfType<SelectMenuComponent>().ToList();

    private static List<string> AllIds(MessageComponent card) =>
        Buttons(card).Select(b => b.CustomId).Concat(Selects(card).Select(s => s.CustomId)).Where(i => i is not null).ToList();

    private static IEnumerable<string> Texts(MessageComponent card) => Walk(card).OfType<TextDisplayComponent>().Select(t => t.Content);
}
