using Discord;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// What a collection page lists: everything, what was found (held or not), or what never was.
public enum CollectionFilter { All, Found, Missing }

// /inventory view's pages. One page no longer fits once every item has its icon: a custom
// emoji is ~35 characters where Unicode is 2, and someone holding everything passed Discord's 6000
// for a message's embeds (measured ≈ 7 100).
// The wardrobe is itself two pages (thèmes, titres, auras / accessoires, cadres): with everything
// owned one page had to drop the names. Code-only, it travels in inv:page:{page}.
public enum InventoryPage { Items, Wardrobe, Wardrobe2, Produce }

/// <summary>
/// The pages of /inventory view and /inventory collection. The builders are static and Context-free, so a full page's
/// size is checkable; <see cref="PageAsync"/> and <see cref="BookAsync"/> read what a page shows, for the command and
/// for every click alike.
/// </summary>
public static class InventoryCards
{
    public const string OverviewPage = "all";

    /// <summary>One page of someone's inventory, as it is now.</summary>
    public static async Task<(Embed Embed, MessageComponent Buttons)> PageAsync(InventoryService inventory, ulong guildId, ulong userId,
        InventoryPage page = InventoryPage.Items) =>
        BuildInventoryPage(await inventory.GetAllAsync(guildId, userId), (await inventory.GetCompletionsAsync(guildId, userId)).Count,
            await inventory.BalanceAsync(guildId, userId), page);

    /// <summary>One page of someone's collection book, as it is now.</summary>
    public static async Task<(Embed Embed, MessageComponent Buttons)> BookAsync(InventoryService inventory, ulong guildId, ulong userId,
        string page = OverviewPage, CollectionFilter filter = CollectionFilter.All) =>
        BuildCollectionPage(userId, await inventory.GetAllAsync(guildId, userId), await inventory.GetCompletionsAsync(guildId, userId),
            page, filter);

    // Both sides of an offer as « N × emoji nom », for every line that names them.
    public static (string Give, string Want) TradeSides(TradeOffer offer) =>
        (PlynlingText.TradeSide(ItemCatalog.ByKey(offer.GiveKey)!, offer.GiveQty),
         PlynlingText.TradeSide(ItemCatalog.ByKey(offer.WantKey)!, offer.WantQty));

    // ---- the collection book ---------------------------------------------------------------
    //
    // An overview page (every set's progress) and one page per set, picked from a menu — a menu
    // rather than a row of buttons because Discord allows 5 buttons a row, and the overview plus
    // six sets is already seven. A set's page carries a Tout / Trouvés / Manquants filter. The
    // state lives in the custom-ids (nothing secret: it is someone's public book), and every click
    // re-reads the inventory, so the page is never stale. Two verbs for the two controls —
    // `col:set:` and `col:fil:` — so their ids can never collide.
    //
    // A completed set's page also carries « Déposer » (`col:dep:`, a third verb): it spends one of
    // each item for another completion — the way up the tiers. It shows only when the page says a
    // turn-in is possible (completed, one of each held); the handler re-checks the clicker and
    // everything else.
    public static (Embed Embed, MessageComponent Buttons) BuildCollectionPage(ulong userId,
        IReadOnlyCollection<InventoryItem> held, IReadOnlyCollection<CollectionCompletion> completions,
        string page, CollectionFilter filter)
    {
        var quantities = held.ToDictionary(i => i.Key, i => i.Quantity);
        var done = completions.ToDictionary(c => c.SetKey, c => c.Count);
        var set = ItemCatalog.Sets.FirstOrDefault(s => s.Key == page);
        var embed = set is null
            ? BuildOverview(userId, quantities, done)
            : BuildSetPage(userId, set, quantities, done.GetValueOrDefault(set.Key), filter);

        var menu = new SelectMenuBuilder()
            .WithCustomId($"col:set:{userId}:{filter}")
            .AddOption("Aperçu", OverviewPage, "Toutes les collections", new Emoji("📖"), isDefault: set is null);
        foreach (var s in ItemCatalog.Sets)
        {
            var items = ItemCatalog.InSet(s.Key).ToList();
            var have = items.Count(i => quantities.ContainsKey(i.Key));
            var description = done.TryGetValue(s.Key, out var count)
                ? $"Complète · {CollectionTiers.Label(CollectionTiers.TierFor(count))}"
                : $"{have}/{items.Count} trouvés";
            menu.AddOption(s.Name, s.Key, description, EmoteMarkup.Parse(s.Emoji), isDefault: s.Key == set?.Key);
        }
        var components = new ComponentBuilder().WithSelectMenu(menu, row: 0);
        if (set is not null)
        {
            foreach (var f in Enum.GetValues<CollectionFilter>())
                components.WithButton(FilterLabel(f), $"col:fil:{userId}:{set.Key}:{f}",
                    f == filter ? ButtonStyle.Primary : ButtonStyle.Secondary, disabled: f == filter, row: 1);
            if (done.ContainsKey(set.Key) && CanTurnIn(set.Key, quantities))
                components.WithButton($"Déposer la collection (+{PebbleEconomy.Cailloux(set.Reward)})",
                    $"col:dep:{userId}:{set.Key}:{filter}", ButtonStyle.Primary, new Emoji("📥"), row: 2);
        }
        return (embed, components.Build());
    }

    // One of each item of the set in hand — what a turn-in spends.
    public static bool CanTurnIn(string setKey, IReadOnlyDictionary<string, int> quantities) =>
        ItemCatalog.InSet(setKey).All(i => quantities.GetValueOrDefault(i.Key) > 0);

    // A completed set's standing: badge, tier, completions and the next step up.
    public static string TierLine(CollectionSet set, int count)
    {
        var tier = CollectionTiers.TierFor(count);
        var next = CollectionTiers.Next(count) is { } n ? $" · prochain : {CollectionTiers.Label(n.Tier)} à {n.At}" : " · palier maximum";
        return $"{CollectionTiers.Badge(set, tier)} **{CollectionTiers.Label(tier)}** · complétée {count} fois{next}";
    }

    public static string FilterLabel(CollectionFilter filter) => filter switch
    {
        CollectionFilter.Found => "Trouvés",
        CollectionFilter.Missing => "Manquants",
        _ => "Tout",
    };

    private static Embed BuildOverview(ulong userId, IReadOnlyDictionary<string, int> quantities, IReadOnlyDictionary<string, int> done)
    {
        var found = ItemCatalog.Collectibles.Count(i => quantities.ContainsKey(i.Key));
        var lines = ItemCatalog.Sets.Select(s =>
        {
            var items = ItemCatalog.InSet(s.Key).ToList();
            var have = items.Count(i => quantities.ContainsKey(i.Key));
            if (!done.TryGetValue(s.Key, out var count))
                return $"**{s.Name}**\n{RewardBar(s, have, items.Count)}";
            return $"**{s.Name}**\n{TierLine(s, count)}\n{TurnInBar(s, items, quantities)}";
        });
        // A blank line between sets, so each reads as its own block.
        return new EmbedBuilder()
            .WithTitle("Carnet de collection")
            .WithColor(Color.Purple)
            .WithDescription($"<@{userId}> · **{found}/{ItemCatalog.Collectibles.Count()}** objets trouvés · " +
                             $"{done.Count}/{ItemCatalog.Sets.Count} collections complètes\n\n" + string.Join("\n\n", lines))
            .WithFooter("Trouve des objets de collection avec /plynling forage, les jeux, les visites " +
                        "ou en les échangeant avec des amis.")
            .Build();
    }

    // Where a set's items are found (ForagePlaces): the place holding most of them, then the others —
    // places only, never item names, since the book hides what was never found (« ??? »).
    // « -# 🌾 Se trouve surtout au Communal, aussi à la Sommeille et à la Lisière ».
    private static string WhereLine(IReadOnlyList<ItemInfo> items)
    {
        var places = items.SelectMany(ForagePlaces.Of).GroupBy(p => p).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        if (places.Count == 0) return "";
        var others = places.Skip(1).Select(ForagePlaces.At).ToList();
        var also = others.Count == 0 ? "" : $", aussi {FrenchText.JoinAnd(others)}";
        return $"-# {places[0].Emoji} Se trouve {(others.Count > 0 ? "surtout " : "")}{ForagePlaces.At(places[0])}{also} — `/plynling forage place:`";
    }

    // « `██████░░` 5/8 · +100 cailloux »: how far along the next payout is.
    private static string RewardBar(CollectionSet set, int have, int total) =>
        $"`{LevelCardUi.ProgressBar(have, total)}` {have}/{total} · +{PebbleEconomy.Cailloux(set.Reward)}";

    // A completed set's bar counts what is in hand toward the next turn-in (one of each), not what
    // was ever found — that one is full for good. Kept past Diamant: a turn-in still pays.
    private static string TurnInBar(CollectionSet set, IReadOnlyList<ItemInfo> items,
        IReadOnlyDictionary<string, int> quantities) =>
        RewardBar(set, items.Count(i => quantities.GetValueOrDefault(i.Key) > 0), items.Count);

    private static Embed BuildSetPage(ulong userId, CollectionSet set, IReadOnlyDictionary<string, int> quantities,
        int completions, CollectionFilter filter)
    {
        var items = ItemCatalog.InSet(set.Key).ToList();
        var have = items.Count(i => quantities.ContainsKey(i.Key));
        // A blank line under the badge block, before where to look, so the header breathes.
        var header = completions > 0
            ? $"<@{userId}> · **{have}/{items.Count}** trouvés · complète\n{TierLine(set, completions)}\n" +
              TurnInBar(set, items, quantities)
            : $"<@{userId}> · **{have}/{items.Count}** trouvés · complète : +{PebbleEconomy.Cailloux(set.Reward)}\n" +
              $"`{LevelCardUi.ProgressBar(have, items.Count)}`";
        var embed = new EmbedBuilder()
            .WithTitle(set.Name)
            .WithColor(Color.Purple)
            .WithDescription(WhereLine(items) is { Length: > 0 } where ? $"{header}\n\n{where}" : header);

        bool Shown(ItemInfo i) => filter switch
        {
            CollectionFilter.Found => quantities.ContainsKey(i.Key),
            CollectionFilter.Missing => !quantities.ContainsKey(i.Key),
            _ => true,
        };
        var any = false;
        foreach (var (label, section) in ItemCatalog.Sections(set.Key))
        {
            var lines = section.Where(Shown).Select(i => BookLine(i, quantities, withRarity: label.Length == 0)).ToList();
            if (lines.Count == 0) continue;
            any = true;
            var sectionHave = section.Count(i => quantities.ContainsKey(i.Key));
            var name = label.Length > 0 ? $"{FrenchText.Capitalise(label)} — {sectionHave}/{section.Count}" : "Objets";
            embed.AddField(name, string.Join("\n", lines), inline: label.Length > 0);
        }
        if (!any)
            embed.AddField(FilterLabel(filter), filter == CollectionFilter.Missing ? $"Rien ne manque ici {Emotes.Sparkle}" : "Rien de trouvé ici pour l'instant.");
        return embed.Build();
    }

    // One item in the book. Found: its quantity, « ×0 » once traded or sold, since it still counts
    // for the set. Never found: « ??? » with only its
    // rarity and season, since that is when to look. A page split by rarity leaves the rarity out
    // of each line — the field says it, and the line is kept short enough to fit 12 in 1024.
    public static string BookLine(ItemInfo item, IReadOnlyDictionary<string, int> quantities, bool withRarity)
    {
        var rarity = withRarity ? $" · {ItemCatalog.RarityLabel(item.Rarity)}" : "";
        var season = item.Season == Season.None ? "" : $" · {ItemCatalog.SeasonLabel(item.Season)}";
        if (!quantities.TryGetValue(item.Key, out var count))
            return $"❔ ???{rarity}{season}";
        return $"{item.Emoji} {item.Name} ×{count}{rarity}";
    }

    // Static and Context-free, like every other builder here, so its size is checkable. Both pages
    // share the title and the footer; the buttons carry one id per page (inv:page:{page}), so the
    // two can never collide, and the page on screen is the disabled one.
    public static (Embed Embed, MessageComponent Buttons) BuildInventoryPage(
        IReadOnlyCollection<InventoryItem> held, int setsCompleted, long balance, InventoryPage page)
    {
        var byKey = held.ToDictionary(i => i.Key);
        int Count(string key) => byKey.TryGetValue(key, out var row) ? row.Quantity : 0;

        var embed = new EmbedBuilder()
            .WithTitle(page switch
            {
                InventoryPage.Items => "Ton inventaire",
                InventoryPage.Wardrobe => "Ton inventaire — garde-robe (1/2)",
                InventoryPage.Produce => "Ton inventaire — récoltes",
                _ => "Ton inventaire — garde-robe (2/2)",
            })
            .WithColor(Color.Purple)
            .WithFooter($"🪨 {PebbleEconomy.Cailloux(balance)}");

        if (page == InventoryPage.Items)
        {
            // The garden's foods are listed on the harvest page, not here.
            var pantry = string.Join("\n", PlynlingCatalog.Foods.Where(f => !f.PantryOnly).Select(f =>
            {
                var item = ItemCatalog.ByKey(ItemCatalog.FoodKey(f.Food))!;
                return $"{item.Emoji} {item.Name} : **{Count(item.Key)}**";
            }));
            foreach (var key in new[] { ItemCatalog.SoapKey, ItemCatalog.MedicineKey })
            {
                var care = ItemCatalog.ByKey(key)!;
                pantry += $"\n{care.Emoji} {care.Name} : **{Count(care.Key)}**";
            }
            embed.AddField("Garde-manger", pantry + "\n-# Nourrir puise ici d'abord : 1 pour ton Plynling, 2 pour celui d'un autre. " +
                "« Soigner » aussi, 1 médicament ; « Laver » prend 1 savon quand le bain gratuit attend.");

            // One field per set (per rarity for a big one), holding only what is in hand.
            foreach (var set in ItemCatalog.Sets)
                foreach (var (label, section) in ItemCatalog.Sections(set.Key))
                {
                    var lines = section.Where(i => Count(i.Key) > 0).Select(i => $"{i.Emoji} {i.Name} ×{Count(i.Key)}").ToList();
                    if (lines.Count > 0)
                        embed.AddField($"{set.Name}{(label.Length > 0 ? $" ({label})" : "")}", string.Join("\n", lines), inline: true);
                }

            var discovered = ItemCatalog.Collectibles.Count(i => byKey.ContainsKey(i.Key));
            embed.AddField("Collection",
                $"{discovered}/{ItemCatalog.Collectibles.Count()} objets découverts · {setsCompleted}/{ItemCatalog.Sets.Count} collections complètes");
        }
        else if (page == InventoryPage.Produce)
        {
            // What the garden brought in, in catalogue order; a sale is `/inventory sell`.
            // One field per kind of plot, in units: « 🥕 16 kg de carottes · 1 caillou le kg »; a list past
            // 1024 goes on in « (suite) » fields (FieldChunks). Everything held with every icon uploaded
            // (92 crops) is past 6000: then the plain emoji replace the icons, and past that the prices go.
            List<(string Name, string Value)> Fields(bool icons, bool prices)
            {
                var fields = new List<(string Name, string Value)>();
                foreach (var type in GardenCatalog.Types.OrderBy(t => t.UnlockLevel))
                {
                    var lines = GardenCatalog.Products.Where(p => p.Types[0] == type.Key && Count(p.Key) > 0)
                        .Select(p => (icons ? ItemCatalog.Amount(ItemCatalog.ByKey(p.Key)!, Count(p.Key))
                                              : $"{p.Emoji} {GardenText.Amount(p, Count(p.Key))}")
                                     + (prices ? $" · {GardenText.PriceLabel(p)}" : ""))
                        .ToList();
                    if (lines.Count == 0) continue;
                    var chunks = FieldChunks.Split(lines);
                    for (var c = 0; c < chunks.Count; c++)
                        fields.Add((c == 0 ? $"{type.Emoji} {type.Name}" : $"{type.Name} (suite)", chunks[c]));
                }
                return fields;
            }
            static int Length(List<(string Name, string Value)> f) => f.Sum(x => x.Name.Length + x.Value.Length);
            var produce = Fields(icons: true, prices: true);
            if (Length(produce) > WardrobeBudget) produce = Fields(icons: false, prices: true);
            if (Length(produce) > WardrobeBudget) produce = Fields(icons: false, prices: false);
            foreach (var (name, value) in produce) embed.AddField(name, value);
            var any = produce.Count > 0;
            embed.WithDescription(any
                ? "Ce que ton potager a donné. Pour vendre : `/inventory sell`."
                : "Aucune récolte en main pour l'instant. Le potager : `/garden view`.");
        }
        else
        {
            var pageSlots = page == InventoryPage.Wardrobe ? WardrobeSlots : Wardrobe2Slots;
            var owned = CosmeticCatalog.SlotOrder
                .Where(pageSlots.Contains)
                .Select(slot => (Slot: slot, Items: CosmeticCatalog.InSlot(slot).Where(c => Count(c.Key) > 0).ToList()))
                .Where(s => s.Items.Count > 0)
                .ToList();
            var description = owned.Count > 0
                ? "Pour les essayer et habiller ton Plynling : `/inventory cosmetics`."
                : CosmeticCatalog.All.Any(c => Count(c.Key) > 0)
                    ? "Rien de ce côté-ci de la garde-robe. La boutique : `/inventory cosmetics`."
                    : "Aucun cosmétique pour l'instant. La boutique : `/inventory cosmetics`.";
            // One line for the collections, not a tag per item, on the second page only.
            var collections = page == InventoryPage.Wardrobe2 ? CosmeticCollections.Progress(key => Count(key) > 0) : null;

            // What is held, one field per slot, cut into « (suite) » fields past 1024. A wardrobe too big
            // for one embed even so (every icon uploaded, ~100 cosmetics) keeps the icons, drops the names.
            List<(string Name, string Value)> Fields(bool names) => owned
                .SelectMany(s => WardrobeFields(CosmeticCatalog.SlotPlural(s.Slot),
                    s.Items.Select(c => names ? $"{c.Emoji} {CosmeticCatalog.ShortName(c)}" : c.Emoji), names ? " · " : " "))
                .ToList();
            var fields = Fields(names: true);
            var length = description.Length + fields.Sum(f => f.Name.Length + f.Value.Length)
                         + (collections is null ? 0 : "Collections".Length + collections.Length);
            if (length > WardrobeBudget) fields = Fields(names: false);

            foreach (var (name, value) in fields) embed.AddField(name, value);
            embed.WithDescription(description);
            if (collections is not null) embed.AddField("Collections", collections);
        }

        var components = new ComponentBuilder()
            .WithButton("🎒 Objets", $"inv:page:{InventoryPage.Items}", page == InventoryPage.Items ? ButtonStyle.Primary : ButtonStyle.Secondary,
                disabled: page == InventoryPage.Items)
            .WithButton("👗 Thèmes, titres, auras", $"inv:page:{InventoryPage.Wardrobe}", page == InventoryPage.Wardrobe ? ButtonStyle.Primary : ButtonStyle.Secondary,
                disabled: page == InventoryPage.Wardrobe)
            .WithButton("🎀 Accessoires, cadres", $"inv:page:{InventoryPage.Wardrobe2}", page == InventoryPage.Wardrobe2 ? ButtonStyle.Primary : ButtonStyle.Secondary,
                disabled: page == InventoryPage.Wardrobe2)
            .WithButton("🧺 Récoltes", $"inv:page:{InventoryPage.Produce}", page == InventoryPage.Produce ? ButtonStyle.Primary : ButtonStyle.Secondary,
                disabled: page == InventoryPage.Produce)
            .Build();
        return (embed.Build(), components);
    }

    // Which slots each garde-robe page lists; together, every slot of CosmeticCatalog.SlotOrder.
    private static readonly CosmeticSlot[] WardrobeSlots = { CosmeticSlot.Theme, CosmeticSlot.Title, CosmeticSlot.Aura };
    private static readonly CosmeticSlot[] Wardrobe2Slots = { CosmeticSlot.Accessory, CosmeticSlot.Grave };

    // The garde-robe page's room for its fields and description: Discord's 6000 less the title and
    // the footer (« Ton inventaire — garde-robe », the balance), with margin.
    private const int WardrobeBudget = EmbedBuilder.MaxEmbedLength - 200;

    // One slot's entries as fields of at most 1024, the later ones named « titres (suite) ».
    private static IEnumerable<(string Name, string Value)> WardrobeFields(string name, IEnumerable<string> entries, string separator)
    {
        var value = "";
        var first = true;
        foreach (var entry in entries)
        {
            if (value.Length > 0 && value.Length + separator.Length + entry.Length > EmbedFieldBuilder.MaxFieldValueLength)
            {
                yield return (first ? name : $"{name} (suite)", value);
                first = false;
                value = "";
            }
            value = value.Length == 0 ? entry : value + separator + entry;
        }
        if (value.Length > 0) yield return (first ? name : $"{name} (suite)", value);
    }
}
