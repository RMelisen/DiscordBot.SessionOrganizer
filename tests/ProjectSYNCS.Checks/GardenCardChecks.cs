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
                        var onPage = view.Plots.Skip(page * GardenCards.PlotsPerPage).Take(GardenCards.PlotsPerPage).ToList();
                        Expect(onPage.All(p => ids.Contains($"gdn:plot:{Owner}:{p.Id}")) && ids.Count(i => i.StartsWith("gdn:plot:")) == onPage.Count,
                            $"{name}/{who}/page {page + 1}: every plot on the page, and only those, has « Ouvrir »");
                        Expect(!ids.Any(id => id.StartsWith("gdn:seed") || id.StartsWith("gdn:harv:") || id.StartsWith("gdn:grow") || id.StartsWith("gdn:help")),
                            $"{name}/{who}/page {page + 1}: the overview sows, harvests, enlarges and helps nothing itself");
                        if (viewer == Visitor)
                            Expect(!ids.Any(id => id.StartsWith("gdn:harvall") || id.StartsWith("gdn:buy")), $"{name}/page {page + 1}: a visitor can only open plots");
                        foreach (var plot in onPage)
                            Shape($"{name}/{who}/plot {plot.Slot}", GardenCards.BuildPlot(view, plot, viewer, "Un nom \\ *long* " + new string('x', 32), Now,
                                notice: "🥕 une ligne de plus, courte et publique."), ref worstCount);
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
            Expect(first.Contains(" 1**") && first.Contains(" 6**") && !first.Contains(" 7**") && second.Contains(" 7**") && second.Contains(" 12**"),
                "the pages split the plots by slot");

            // The overview is plain: no picture on the title or the plots, no « next level opens », no helpers.
            var overview = string.Join("\n", Texts(GardenCards.Build(Garden(6, 20, 1, Fill.Growing, 2), Owner, "A", 0, Now)));
            Expect(overview.Contains("## Potager de A") && !GardenCatalog.Types.Any(t => overview.Contains(t.Emoji)), "no plot-type emoji on the overview's title or plots");
            Expect(!overview.Contains("Au niveau") && !overview.Contains("<@5000>") && !overview.Contains("🤝"), "the overview has no unlock line and no helpers");
            var low = string.Join("\n", Texts(GardenCards.Build(Garden(1, 1, 1, Fill.Idle, 0), Owner, "A", 0, Now)));
            Expect(!low.Contains("poireau") && !low.Contains("Au niveau"), "a level-1 garden does not announce what level 2 opens");

            // The owner's overview: « Tout récolter » and « Acheter une parcelle ».
            var mixed = Garden(6, 20, 1, Fill.Mixed, 0);
            var mixedIds = AllIds(GardenCards.Build(mixed, Owner, "A", 0, Now));
            Expect(mixedIds.Contains($"gdn:harvall:{Owner}:0") && mixedIds.Contains($"gdn:buy:{Owner}"), "harvest-all and buy are on the owner's overview");
            Expect(Buttons(GardenCards.Build(mixed, Owner, "A", 0, Now)).Where(b => b.CustomId.StartsWith("gdn:plot:")).All(b => b.Style == ButtonStyle.Primary && b.Label == "Ouvrir"),
                "« Ouvrir » is blurple (it opens the next step)");

            // A plot's card, the owner's: an idle plot sows, a ripe one harvests, a growing one does neither;
            // every one enlarges until its last size and goes back to its page.
            foreach (var plot in mixed.Plots)
            {
                var card = GardenCards.BuildPlot(mixed, plot, Owner, "A", Now);
                var ids = AllIds(card);
                var ripe = plot.CropKey is not null && GardenRules.IsReady(plot.ReadyAt, Now);
                Expect(ids.Contains($"gdn:seed:{plot.Id}:{plot.Size}") == (plot.CropKey is null), $"plot {plot.Slot}: sow only when idle");
                Expect(ids.Contains($"gdn:harv:{plot.Id}") == ripe, $"plot {plot.Slot}: harvest only when ripe");
                Expect(ids.Contains($"gdn:grow:{Owner}:{plot.Id}") == (plot.Size < GardenCatalog.Type(plot.TypeKey)!.MaxSize), $"plot {plot.Slot}: enlarge until the last size");
                Expect(ids.Contains($"gdn:page:{Owner}:0") && !ids.Any(i => i.StartsWith("gdn:help:")), $"plot {plot.Slot}: « Retour », and no help for the owner");
                Expect(!Texts(card).Any(t => GardenCatalog.Types.Any(ty => t.Contains("## " + ty.Emoji))), $"plot {plot.Slot}: no emoji on the title");
            }
            var sowPlot = mixed.Plots.First(p => p.CropKey is null);
            var sow = Selects(GardenCards.BuildPlot(mixed, sowPlot, Owner, "A", Now)).Single(s => s.CustomId == $"gdn:seed:{sowPlot.Id}:{sowPlot.Size}");
            Expect(sow.Options.Select(o => o.Value).SequenceEqual(GardenCatalog.CropsFor(sowPlot.TypeKey, 20).Select(c => c.Key)), "the sow select lists CropsFor");
            var bigPlot = Garden(1, 20, 1, Fill.Growing, 0);
            var bigCard = GardenCards.BuildPlot(bigPlot, bigPlot.Plots[0], Owner, "A", Now);
            var nextPrice = PebbleEconomy.Cailloux(GardenRules.EnlargePrice(GardenCatalog.Type(bigPlot.Plots[0].TypeKey)!, 2));
            Expect(Buttons(bigCard).Any(b => b.Label == $"Agrandir - {nextPrice}"), "« Agrandir - price » carries the next size's price");
            Expect(!string.Join("\n", Texts(bigCard)).Contains(nextPrice), "no price line in the plot card's text (it is on the button)");
            Expect(GardenText.PlotName(GardenCatalog.Types[0], 3) == "Potager 3", "plots are named « Potager 3 »");
            var lastPage = GardenCards.BuildPlot(twelve, twelve.Plots[8], Owner, "A", Now);
            Expect(AllIds(lastPage).Contains($"gdn:page:{Owner}:1"), "« Retour » goes back to the plot's page");

            // A new garden: the free Potager, one idle plot, level 1, carotte and salade.
            var fresh = Garden(1, 1, 1, Fill.Idle, 0);
            var freshText = string.Join("\n", Texts(GardenCards.Build(fresh, Owner, "Nouveau", 0, Now)));
            Expect(freshText.Contains("Niveau 1") && freshText.Contains("Potager"), "a new garden shows its level and its Potager");
            Expect(Selects(GardenCards.BuildPlot(fresh, fresh.Plots[0], Owner, "Nouveau", Now)).Single(s => s.CustomId.StartsWith("gdn:seed:")).Options.Count == 5,
                "a new garden can sow carotte, salade, haricots, courgette and radis");

            // Units (9.1.0): the plot card says its area and the harvest in its unit, never « ×n ».
            var carrots = Garden(1, 1, 1, Fill.Growing, 0);
            var carrotPlot = carrots.Plots[0];
            var carrotText = string.Join("\n", Texts(GardenCards.BuildPlot(carrots, carrotPlot, Owner, "A", Now)));
            var carrotCrop = GardenCatalog.Product(carrotPlot.CropKey!)!;
            Expect(carrotText.Contains(GardenText.AreaLabel(GardenCatalog.Type(carrotPlot.TypeKey)!, carrotPlot.Size))
                   && carrotText.Contains(GardenText.Amount(carrotCrop, carrotPlot.Units)) && !carrotText.Contains($"×{carrotPlot.Units}"),
                $"the plot card shows its area and the harvest in units ({carrotText})");
            var carrotOverview = string.Join("\n", Texts(GardenCards.Build(carrots, Owner, "A", 0, Now)));
            Expect(carrotOverview.Contains(GardenText.Amount(carrotCrop, carrotPlot.Units)) && !carrotOverview.Contains($"×{carrotPlot.Units}"), "the overview too");
            // Every sow menu at level 20: every product reads within 100 characters, with its unit and price.
            foreach (var type in GardenCatalog.Types)
            {
                var tv = Garden(1, 20, 6, Fill.Idle, 0);
                var tp = tv.Plots[0];
                tp.TypeKey = type.Key;
                tp.Size = type.MaxSize;
                var menu = Selects(GardenCards.BuildPlot(tv, tp, Owner, "A", Now)).Single(s => s.CustomId.StartsWith("gdn:seed:"));
                Expect(menu.Options.Count == GardenCatalog.CropsFor(type.Key, 20).Count && menu.Options.Count <= 25, $"{type.Key}: the sow menu lists its crops, at most 25");
                foreach (var (o, p) in menu.Options.Zip(GardenCatalog.CropsFor(type.Key, 20)))
                {
                    Expect(o.Description.Length <= 100 && o.Description.Contains(GardenText.Amount(p, GardenRules.Units(p, type, tp.Size))) && o.Description.Contains(GardenText.PriceLabel(p)),
                        $"{type.Key} {p.Key}: « {o.Description} »");
                    Expect(o.Label.Length <= 100 && o.Label.Contains(PebbleEconomy.Cailloux(GardenRules.SeedPrice(p, type, tp.Size))),
                        $"{type.Key} {p.Key}: the label carries the seed price for the plot's size (« {o.Label} »)");
                }
            }
            Expect(GardenCatalog.CropsFor("champ", 20).Count == 25, "the Champ's menu holds 25 crops, the cap");
            // Old data: an Élevage plot sown with œufs before they moved to the Basse-cour still draws.
            var old = Garden(1, 20, 1, Fill.Growing, 0);
            old.Plots[0].TypeKey = "elevage";
            old.Plots[0].CropKey = "prod.oeufs";
            old.Plots[0].Units = 2;
            Expect(string.Join("\n", Texts(GardenCards.BuildPlot(old, old.Plots[0], Owner, "A", Now))).Contains(GardenText.Amount(GardenCatalog.Product("prod.oeufs")!, 2)),
                "an old Élevage plot growing œufs still draws");

            // A neighbour on a plot's card: a growing plot with helps left offers the hand; anything else says why.
            var grow = Garden(4, 20, 1, Fill.Mixed, 1);
            foreach (var plot in grow.Plots)
            {
                var card = GardenCards.BuildPlot(grow, plot, Visitor, "A", Now);
                var helpable = plot.CropKey is not null && !GardenRules.IsReady(plot.ReadyAt, Now) && plot.Helps < GardenRules.MaxHelps;
                var ids = AllIds(card);
                Expect(ids.Contains($"gdn:help:{Owner}:{plot.Id}") == helpable, $"visitor, plot {plot.Slot}: the help button only on a growing plot with helps left");
                Expect(Texts(card).Any(t => t.Contains("Rien à aider")) == !helpable, $"visitor, plot {plot.Slot}: a plain line when there is nothing to help");
                Expect(!ids.Any(i => i.StartsWith("gdn:seed") || i.StartsWith("gdn:harv") || i.StartsWith("gdn:grow")), $"visitor, plot {plot.Slot}: no owner action");
            }
            var full = Garden(1, 20, 1, Fill.Growing, GardenRules.MaxHelps);
            Expect(!AllIds(GardenCards.BuildPlot(full, full.Plots[0], Visitor, "A", Now)).Any(i => i.StartsWith("gdn:help:")), "a plot with all its helps: no help button");

            // Helpers show on the plot's card, only with a crop in the ground.
            var idle = Garden(1, 1, 1, Fill.Idle, 3);
            Expect(!string.Join("\n", Texts(GardenCards.BuildPlot(idle, idle.Plots[0], Owner, "A", Now))).Contains("<@5000>"), "an idle plot does not list the last sowing's helpers");
            var helped = Garden(1, 1, 1, Fill.Growing, 2);
            var helpedText = string.Join("\n", Texts(GardenCards.BuildPlot(helped, helped.Plots[0], Owner, "A", Now)));
            Expect(helpedText.Contains("<@5000>") && helpedText.Contains("<@5001>") && helpedText.Contains("2/3"), "a growing plot's card lists its helpers");

            // « Tout récolter » stays live while anything is in the ground, so a card left open still
            // harvests once a countdown passes; with the ground empty it is off.
            ButtonComponent HarvAll(GardenView v) => Buttons(GardenCards.Build(v, Owner, "A", 0, Now)).Single(b => b.CustomId.StartsWith("gdn:harvall:"));
            Expect(HarvAll(Garden(3, 20, 1, Fill.Growing, 0)).IsDisabled != true, "« Tout récolter » is live while crops only grow");
            Expect(HarvAll(Garden(3, 20, 1, Fill.Idle, 0)).IsDisabled == true, "« Tout récolter » is off with nothing in the ground");
            Expect(Buttons(GardenCards.Build(Garden(1, 20, 1, Fill.Idle, 0), Owner, "A", 0, Now)).Single(b => b.CustomId.StartsWith("gdn:buy:")).Style == ButtonStyle.Primary,
                "« Acheter une parcelle » is blurple (it opens the next step)");

            // The two steps.
            var buy = GardenCards.BuildBuy(Owner, 20, 12);
            Shape("buy step", buy, ref worstCount);
            Expect(Selects(buy).Single().CustomId == $"gdn:pick:{Owner}:12:{GardenRules.PlotPrice(12)}" && Selects(buy).Single().Options.Count == GardenCatalog.Types.Count,
                "the buy step lists every unlocked type");
            Expect(Selects(GardenCards.BuildBuy(Owner, 1, 1)).Single().Options.Select(o => o.Value).SequenceEqual(new[] { "potager", "aromates" }),
                "a level-1 garden can buy a Potager or a Jardin d'aromates");
            var order = Selects(buy).Single().Options.Select(o => GardenCatalog.Type(o.Value)!.UnlockLevel).ToList();
            Expect(order.SequenceEqual(order.OrderBy(l => l)), "the buy step lists types by opening level");
            Expect(Selects(buy).Single().Options.All(o => o.Description.Length <= 100), "the buy step's descriptions fit 100");
            // Never cut mid-word: every listed item is a whole crop name or « les cultures du X ».
            var names = GardenCatalog.Products.Select(p => p.Name).Concat(GardenCatalog.Types.Select(t => $"les cultures du {t.Name}")).ToHashSet();
            foreach (var lvl in new[] { 1, 4, 10, 20 })
                foreach (var o in Selects(GardenCards.BuildBuy(Owner, lvl, 3)).Single().Options)
                {
                    var list = o.Description[(o.Description.IndexOf(": ") + 2)..].TrimEnd('.', '…');
                    Expect(o.Description.Length <= 100 && list.Split(", ").All(names.Contains), $"level {lvl} {o.Value}: whole names only ({o.Description})");
                }
            var champ = Selects(buy).Single().Options.Single(o => o.Value == "champ").Description;
            Expect(champ.Contains("les cultures du Potager") && champ.Contains("pomme de terre"), $"the Champ lists the Potager once, then its own crops ({champ})");
            Expect(Texts(buy).Any(t => t.Contains(PebbleEconomy.Cailloux(GardenRules.PlotPrice(12)))), "the buy step shows the price");
            Expect(Texts(buy).Any(t => t.StartsWith("## Nouvelle parcelle")), "the buy step's title has no emoji");
            var plot0 = twelve.Plots[0];
            var confirm = GardenCards.BuildGrow(Owner, plot0);
            Shape("grow step", confirm, ref worstCount);
            Expect(AllIds(confirm).Contains($"gdn:growok:{plot0.Id}:{plot0.Size + 1}") && AllIds(confirm).Contains($"gdn:plot:{Owner}:{plot0.Id}"),
                "the grow step confirms with growok, and « Non » goes back to the plot");
            Expect(Texts(confirm).Any(t => t.Contains(PebbleEconomy.Cailloux(GardenRules.EnlargePrice(GardenCatalog.Type(plot0.TypeKey)!, plot0.Size + 1)))),
                "the grow step shows the next size's price");

            // The ids carry numbers: every page, plot, help, grow, type and growok id parses.
            var shapes = new List<string>();
            shapes.AddRange(AllIds(buy));
            shapes.AddRange(AllIds(confirm));
            foreach (var (_, view) in largest)
                for (var page = 0; page < GardenCards.Pages(view.Plots.Count); page++)
                {
                    shapes.AddRange(AllIds(GardenCards.Build(view, Owner, "A", page, Now)));
                    foreach (var p in view.Plots.Skip(page * GardenCards.PlotsPerPage).Take(GardenCards.PlotsPerPage))
                    {
                        shapes.AddRange(AllIds(GardenCards.BuildPlot(view, p, Owner, "A", Now)));
                        shapes.AddRange(AllIds(GardenCards.BuildPlot(view, p, Visitor, "A", Now)));
                    }
                }
            foreach (var id in AllIds(buy).Where(i => i.StartsWith("gdn:pick:")))
            {
                var parts = id.Split(':');
                Expect(parts.Length == 5 && ulong.TryParse(parts[2], out _) && int.TryParse(parts[3], out _) && long.TryParse(parts[4], out _), $"id {id} has the shape gdn:pick:{{owner}}:{{plots}}:{{price}}");
            }
            foreach (var id in shapes.Where(i => new[] { "gdn:page:", "gdn:type:", "gdn:growok:", "gdn:plot:", "gdn:help:", "gdn:grow:" }.Any(i.StartsWith)))
            {
                var parts = id.Split(':');
                var ok = parts.Length == 4 && ulong.TryParse(parts[2], out _) && int.TryParse(parts[3], out var n)
                         && (n >= 0 || id.StartsWith("gdn:page:") && n == -1);   // the greyed ◀ of the first page (Paging.WithArrows)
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
    internal static void Shape(string name, MessageComponent card, ref int worst)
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

    internal static List<ButtonComponent> Buttons(MessageComponent card) => Walk(card).OfType<ButtonComponent>().ToList();

    private static List<SelectMenuComponent> Selects(MessageComponent card) => Walk(card).OfType<SelectMenuComponent>().ToList();

    internal static List<string> AllIds(MessageComponent card) =>
        Buttons(card).Select(b => b.CustomId).Concat(Selects(card).Select(s => s.CustomId)).Where(i => i is not null).ToList();

    internal static IEnumerable<string> Texts(MessageComponent card) => Walk(card).OfType<TextDisplayComponent>().Select(t => t.Content);
}
