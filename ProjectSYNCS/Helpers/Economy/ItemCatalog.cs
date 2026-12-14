namespace ProjectSYNCS.Helpers;

// Append-only like the rest: Produce is the garden's harvest (GardenCatalog), sold at its own price.
public enum ItemKind { Food, Collectible, Cosmetic, Care, Produce }

// Never stored (items are stored by key), so the order is free and sorts lists. Collectibles use
// four tiers; Epic and Mythic are cosmetics only (Mythic: the Chefs-d'œuvre, never sold).
public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary, Mythic }

public enum Season { None, Spring, Summer, Autumn, Winter }

// One thing a person can hold. The key is stored on InventoryItem rows, so it is **stable**:
// renaming one orphans every copy already held. Set is the collection it belongs to (null for
// foods); Season restricts when it can be found (None: all year). Emoji is the bot's own
// application emoji when it has one for this item (ItemEmojis), else DefaultEmoji.
public sealed record ItemInfo(
    string Key, ItemKind Kind, string DefaultEmoji, string Name, string? Set, ItemRarity Rarity, Season Season, PlynlingFood? Food)
{
    public string Emoji => ItemEmojis.For(ItemCatalog.PictureKey(Key)) ?? DefaultEmoji;
}

// A collection set. DefaultEmoji is its Unicode; Emoji is its own icon once uploaded (set.<key>).
public sealed record CollectionSet(string Key, string DefaultEmoji, string Name, long Reward)
{
    public string Emoji => ItemEmojis.For(ItemEmojis.SetKey(Key)) ?? DefaultEmoji;
}

/// <summary>
/// Every item there is — foods, collectibles and cosmetics (CosmeticCatalog) — and the
/// draws that find them. Pure: every draw takes the <see cref="Random"/> it should use and the
/// instant it happens (seasons are read on the Paris calendar).
/// </summary>
public static class ItemCatalog
{
    public const double ForageFoodChance = 0.20;

    // The Champignons set is found mostly by foraging: 60 % of a forage's collectibles come from
    // it, against 10 % of every other source's — otherwise its 30 items would crowd out the other
    // sets' 32 in every find.
    public const string MushroomSet = "champignons";
    public const double ForageMushroomShare = 0.60;
    public const double MushroomShareElsewhere = 0.10;

    // The other sources. Half a happy gift's wins stay cailloux, the other half bring an item;
    // a won game finds one 1 time in 5; a good visit, 15 % for each owner.
    public const double GiftCaillouxShare = 0.5;
    public const double PlayFindChance = 0.20;
    public const double VisitFindChance = 0.15;

    // How often a person may send their Plynling foraging (kept on their wallet row).
    public static readonly TimeSpan ForageCooldown = TimeSpan.FromHours(4);

    // /inventory shop's collection packs: PackSize collectibles from DrawCollectible, opened at once.
    // PackKey is the shop select's value, never an item: nothing called a pack is ever held. The price
    // comes from the checks' simulation (section 52): set rewards make a find worth more than it sells for.
    // Packs take the shop's bulk discount like every other line (PackCost).
    public const string PackKey = "pack.collection";
    public const int PackSize = 3;
    public const long PackPrice = 150;
    public static readonly int[] PackQuantities = { 1, 5 };

    public static long PackCost(int quantity) => BulkPrice(PackPrice, quantity);

    public static readonly IReadOnlyList<CollectionSet> Sets = new[]
    {
        new CollectionSet("cailloux", "🪨", "Cailloux", 100),
        new CollectionSet("nature", "🍂", "Nature", 150),
        new CollectionSet("tresors", "💎", "Trésors", 200),
        new CollectionSet("saisons", "❄️", "Saisons", 300),
        new CollectionSet("insectes", "🐞", "Insectes", 250),
        new CollectionSet(MushroomSet, "🍄", "Champignons", 1000),
    };

    public static readonly IReadOnlyList<ItemInfo> All = BuildAll();

    private static readonly Dictionary<string, ItemInfo> ByKeyMap = All.ToDictionary(i => i.Key);

    public static IEnumerable<ItemInfo> Collectibles => All.Where(i => i.Kind == ItemKind.Collectible);

    public static IEnumerable<ItemInfo> Produce => All.Where(i => i.Kind == ItemKind.Produce);

    public static ItemInfo? ByKey(string key) => ByKeyMap.GetValueOrDefault(key);

    // The four foods wear their collectible twin's picture: one sprite, one uploaded emoji, two
    // items. Shiitake is the one name shared by a food and a collectible — see ClearName.
    public static readonly IReadOnlyDictionary<string, string> SharedPictures = new Dictionary<string, string>
    {
        ["food.mushroom"] = "col.champignon_paris",
        ["food.shiitake"] = "col.lentin_chene",
        ["food.morel"] = "col.morille_conique",
        ["food.truffle"] = "col.truffe_noire",
    };

    // Whose emoji an item shows: its twin's for a food, its own otherwise.
    public static string PictureKey(string key) => SharedPictures.GetValueOrDefault(key, key);

    // The name to print where a food and a collectible could be confused — autocomplete, gifts,
    // trades, sales: the same name with the same picture would be two identical lines. Only a name
    // that two items share gets a suffix (today: Shiitake); every other item reads as it is. The
    // pantry and the book need none, since their headings already say which kind they list.
    public static string ClearName(ItemInfo item) =>
        SharedNames.Contains(item.Name) ? $"{item.Name} ({(item.Kind == ItemKind.Food ? "nourriture" : "collection")})" : item.Name;

    private static readonly HashSet<string> SharedNames = All.GroupBy(i => i.Name).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();

    // A garden food's key is its produce item's; the mushrooms' is « food.<name> ».
    public static string FoodKey(PlynlingFood food) =>
        PlynlingCatalog.Info(food).ItemKey ?? $"food.{food.ToString().ToLowerInvariant()}";

    public static IEnumerable<ItemInfo> InSet(string setKey) => All.Where(i => i.Set == setKey);

    // What may carry an icon: any item, or a set by its « set.<key> » icon key.
    public static bool IsIconKey(string key) =>
        ByKey(key) is not null || Sets.Any(s => ItemEmojis.SetKey(s.Key) == key);

    public static long SellPrice(ItemRarity rarity) => rarity switch
    {
        ItemRarity.Common => 2,
        ItemRarity.Uncommon => 5,
        ItemRarity.Rare => 15,
        _ => 50,    // légendaire; épique and mythique are cosmetics, which never sell
    };

    // What one unit sells for: a product its own price, everything else by rarity.
    public static long UnitSellPrice(ItemInfo item) =>
        item.Kind == ItemKind.Produce && GardenCatalog.Product(item.Key) is { } product ? product.Price : SellPrice(item.Rarity);

    // A held amount as she prints it: produce in its unit (« 🥚 3 boîtes d'œufs »), anything else « 🪨 Galet ×3 ».
    public static string Amount(ItemInfo item, long n) =>
        item.Kind == ItemKind.Produce && GardenCatalog.Product(item.Key) is { } product
            ? $"{item.Emoji} {GardenText.Amount(product, n)}"
            : $"{item.Emoji} {item.Name} ×{n}";

    // An amount in a sentence (selling, gifts, trades): « 3 × 🪨 Galet », produce « 🥕 16 kg de carottes ».
    public static string QuantityLabel(ItemInfo item, long n) =>
        item.Kind == ItemKind.Produce && GardenCatalog.Product(item.Key) is { } product
            ? $"{item.Emoji} {GardenText.Amount(product, n)}"
            : $"{n} × {item.Emoji} {ClearName(item)}";

    // How many someone holds, short: produce in its unit (« 16 kg », « 1 boîte »), a piece or anything
    // else a bare number (the name is already on the line).
    public static string CountLabel(ItemInfo item, long n) =>
        item.Kind == ItemKind.Produce && GardenCatalog.Product(item.Key) is { Unit.IsPiece: false } product
            ? $"{LevelCardUi.Xp(n)} {(n == 1 ? product.Unit.One : product.Unit.Many)}"
            : n.ToString();

    // A line in an item picker (sell, give, trade): « 🥕 carotte · 16 kg », otherwise « 🪨 Galet ×3 ».
    public static string HeldLine(ItemInfo item, long n) =>
        item.Kind == ItemKind.Produce && GardenCatalog.Product(item.Key) is { Unit.IsPiece: false }
            ? $"{TextEmoji(item)}{ClearName(item)} · {CountLabel(item, n)}"
            : $"{TextEmoji(item)}{ClearName(item)} ×{n}";

    public static string RarityLabel(ItemRarity rarity) => rarity switch
    {
        ItemRarity.Common => "commun",
        ItemRarity.Uncommon => "peu commun",
        ItemRarity.Rare => "rare",
        ItemRarity.Epic => "épique",
        ItemRarity.Legendary => "légendaire",
        _ => "mythique",
    };

    public static string SeasonLabel(Season season) => season switch
    {
        Season.Spring => "🌸 printemps",
        Season.Summer => "☀️ été",
        Season.Autumn => "🍁 automne",
        Season.Winter => "❄️ hiver",
        _ => "toute l'année",
    };

    // 10 % off from 5, on every shop line, packs included.
    public static long BulkPrice(long unit, int quantity)
    {
        var full = unit * quantity;
        return quantity >= 5 ? (long)Math.Round(full * 0.9, MidpointRounding.AwayFromZero) : full;
    }

    // The care items: bought in /inventory shop, held in the pantry, used from the card. Their keys
    // are stored, so they are never renamed. The medicine is « Soigner » while sick; the soap is
    // « Laver » while the free bath waits out its cooldown.
    public const string MedicineKey = "care.medicine";
    public const long MedicinePrice = 30;
    public const string SoapKey = "care.soap";
    public const long SoapPrice = 20;

    // What /inventory shop sells, in its order: the four foods at their menu price, then the care items.
    public static readonly IReadOnlyList<(ItemInfo Item, long Price)> Shop =
        PlynlingCatalog.Foods.Where(f => !f.PantryOnly).Select(f => (ByKey(FoodKey(f.Food))!, f.Price))
            .Append((ByKey(SoapKey)!, SoapPrice))
            .Append((ByKey(MedicineKey)!, MedicinePrice))
            .ToList();

    public static long? ShopUnitPrice(string key) =>
        Shop.FirstOrDefault(s => s.Item.Key == key) is { Item: not null } line ? line.Price : null;

    // Paris calendar: spring March–May, summer June–August, autumn September–November, winter the rest.
    public static Season SeasonAt(DateTimeOffset now) => AppTime.ToZoned(now).Month switch
    {
        3 or 4 or 5 => Season.Spring,
        6 or 7 or 8 => Season.Summer,
        9 or 10 or 11 => Season.Autumn,
        _ => Season.Winter,
    };

    public static bool Findable(ItemInfo item, DateTimeOffset now) =>
        item.Kind == ItemKind.Collectible && (item.Season == Season.None || item.Season == SeasonAt(now));

    /// <summary>
    /// A collectible find: a rarity (commun 60 %, peu commun 28 %, rare 10 %, légendaire 2 %),
    /// then an item of that rarity among what is findable now — a rarity with nothing findable
    /// falls back to commun.
    /// </summary>
    public static ItemInfo DrawCollectible(Random rng, DateTimeOffset now) =>
        DrawFrom(rng, now, mushroom: rng.NextDouble() < MushroomShareElsewhere);

    // First which half — the Champignons or everything else — then the rarity, then the item.
    private static ItemInfo DrawFrom(Random rng, DateTimeOffset now, bool mushroom) =>
        DrawAmong(rng, Collectibles.Where(i => (i.Set == MushroomSet) == mushroom && Findable(i, now)).ToList());

    /// <summary>
    /// The one rarity roll (commun 60 %, peu commun 28 %, rare 10 %, légendaire 2 %), then an item
    /// of that rarity among <paramref name="findable"/> — falling back to its communs when the rarity
    /// has none. Shared by every draw, aimed forages included (ForagePlaces), so the odds live here only.
    /// </summary>
    public static ItemInfo DrawAmong(Random rng, IReadOnlyList<ItemInfo> findable)
    {
        var roll = rng.NextDouble();
        var rarity = roll < 0.60 ? ItemRarity.Common : roll < 0.88 ? ItemRarity.Uncommon : roll < 0.98 ? ItemRarity.Rare : ItemRarity.Legendary;
        var pool = findable.Where(i => i.Rarity == rarity).ToList();
        if (pool.Count == 0) pool = findable.Where(i => i.Rarity == ItemRarity.Common).ToList();
        return pool[rng.Next(pool.Count)];
    }

    // How a set is laid out in the book and the inventory: in one block, or — past 10 items,
    // where 30 lines of emoji markup would overflow an embed field's 1024 — one block per rarity.
    public static IReadOnlyList<(string Label, IReadOnlyList<ItemInfo> Items)> Sections(string setKey)
    {
        var items = InSet(setKey).ToList();
        if (items.Count <= 10) return new[] { ("", (IReadOnlyList<ItemInfo>)items) };
        return items.GroupBy(i => i.Rarity).OrderBy(g => g.Key)
            .Select(g => (RarityPlural(g.Key), (IReadOnlyList<ItemInfo>)g.ToList())).ToList();
    }

    public static string RarityPlural(ItemRarity rarity) => rarity switch
    {
        ItemRarity.Common => "communs",
        ItemRarity.Uncommon => "peu communs",
        ItemRarity.Rare => "rares",
        ItemRarity.Epic => "épiques",
        ItemRarity.Legendary => "légendaires",
        _ => "mythiques",
    };

    // The emoji for plain-text places — autocomplete suggestions — where custom emoji markup
    // would show as raw « <:name:id> ». Empty for a custom one.
    public static string TextEmoji(ItemInfo item) => item.Emoji.StartsWith('<') ? "" : item.Emoji + " ";

    /// <summary>What a forage brings back: 1 in 5 a food for the pantry, otherwise a collectible.</summary>
    public static ItemInfo DrawForage(Random rng, DateTimeOffset now)
    {
        if (rng.NextDouble() >= ForageFoodChance) return DrawFrom(rng, now, mushroom: rng.NextDouble() < ForageMushroomShare);
        return DrawFood(rng);
    }

    /// <summary>A forage's food: Champignon 60 %, Shiitake 25 %, Morille 10 %, Truffe 5 %.</summary>
    public static ItemInfo DrawFood(Random rng)
    {
        var roll = rng.NextDouble();
        var food = roll < 0.60 ? PlynlingFood.Mushroom : roll < 0.85 ? PlynlingFood.Shiitake : roll < 0.95 ? PlynlingFood.Morel : PlynlingFood.Truffle;
        return ByKey(FoodKey(food))!;
    }

    private static List<ItemInfo> BuildAll()
    {
        var items = PlynlingCatalog.Foods
            .Where(f => !f.PantryOnly)      // a garden food is its produce item, added below
            .Select(f => new ItemInfo(FoodKey(f.Food), ItemKind.Food, "🍄", f.Name, null, ItemRarity.Common, Season.None, f.Food))
            .ToList();
        items.Add(new ItemInfo(MedicineKey, ItemKind.Care, "💊", "Médicament", null, ItemRarity.Common, Season.None, null));
        items.Add(new ItemInfo(SoapKey, ItemKind.Care, "🧼", "Savon", null, ItemRarity.Common, Season.None, null));

        void Add(string set, string key, string emoji, string name, ItemRarity rarity, Season season = Season.None) =>
            items.Add(new ItemInfo($"col.{key}", ItemKind.Collectible, emoji, name, set, rarity, season, null));

        Add("cailloux", "galet", "🪨", "Galet", ItemRarity.Common);
        Add("cailloux", "caillou_plat", "🥏", "Caillou plat", ItemRarity.Common);
        Add("cailloux", "silex", "🔪", "Silex", ItemRarity.Common);
        Add("cailloux", "quartz", "🔷", "Quartz", ItemRarity.Uncommon);
        Add("cailloux", "agate", "🟠", "Agate", ItemRarity.Uncommon);
        Add("cailloux", "amethyste", "🟣", "Améthyste", ItemRarity.Rare);
        Add("cailloux", "opale", "🌈", "Opale", ItemRarity.Rare);
        Add("cailloux", "meteorite", "☄️", "Météorite", ItemRarity.Legendary);

        Add("nature", "feuille_chene", "🍂", "Feuille de chêne", ItemRarity.Common);
        Add("nature", "gland", "🌰", "Gland", ItemRarity.Common);
        Add("nature", "plume", "🪶", "Plume", ItemRarity.Common);
        Add("nature", "trefle", "☘️", "Trèfle", ItemRarity.Common);
        Add("nature", "pomme_pin", "🌲", "Pomme de pin", ItemRarity.Uncommon);
        Add("nature", "coquille_escargot", "🐌", "Coquille d'escargot", ItemRarity.Uncommon);
        Add("nature", "trefle_quatre", "🍀", "Trèfle à quatre feuilles", ItemRarity.Rare);
        Add("nature", "plume_doree", "✨", "Plume dorée", ItemRarity.Legendary);

        Add("tresors", "bouton", "🔘", "Bouton", ItemRarity.Common);
        Add("tresors", "bille", "🔮", "Bille", ItemRarity.Common);
        Add("tresors", "cle_rouillee", "🗝️", "Clé rouillée", ItemRarity.Common);
        Add("tresors", "piece_ancienne", "🪙", "Pièce ancienne", ItemRarity.Uncommon);
        Add("tresors", "bague", "💍", "Bague", ItemRarity.Uncommon);
        Add("tresors", "boussole", "🧭", "Boussole", ItemRarity.Rare);
        Add("tresors", "carte_tresor", "🗺️", "Carte au trésor", ItemRarity.Rare);
        Add("tresors", "couronne", "👑", "Couronne", ItemRarity.Legendary);

        Add("saisons", "primevere", "🌼", "Primevère", ItemRarity.Common, Season.Spring);
        // « sauvage » since 9.1.0: the garden's Verger grows a « cerise » and a « châtaigne », and no two items print one name.
        Add("saisons", "cerise", "🍒", "Cerise sauvage", ItemRarity.Rare, Season.Spring);
        Add("saisons", "coquelicot", "🌺", "Coquelicot", ItemRarity.Common, Season.Summer);
        Add("saisons", "coquillage", "🐚", "Coquillage", ItemRarity.Rare, Season.Summer);
        Add("saisons", "chataigne", "🌰", "Châtaigne sauvage", ItemRarity.Common, Season.Autumn);
        Add("saisons", "citrouille", "🎃", "Citrouille", ItemRarity.Rare, Season.Autumn);
        Add("saisons", "flocon", "❄️", "Flocon", ItemRarity.Common, Season.Winter);
        Add("saisons", "cristal_givre", "💎", "Cristal de givre", ItemRarity.Rare, Season.Winter);

        // Insectes — Unicode emoji, found all year like Cailloux and Nature.
        Add("insectes", "fourmi", "🐜", "Fourmi", ItemRarity.Common);
        Add("insectes", "mouche", "🪰", "Mouche", ItemRarity.Common);
        Add("insectes", "moustique", "🦟", "Moustique", ItemRarity.Common);
        Add("insectes", "chenille", "🐛", "Chenille", ItemRarity.Uncommon);
        Add("insectes", "coccinelle", "🐞", "Coccinelle", ItemRarity.Uncommon);
        Add("insectes", "grillon", "🦗", "Grillon", ItemRarity.Rare);
        Add("insectes", "abeille", "🐝", "Abeille", ItemRarity.Rare);
        Add("insectes", "morpho_bleu", "🦋", "Morpho bleu", ItemRarity.Legendary);

        // Champignons — 30, pictured by the bot's own emojis once ApplicationEmojiService has
        // uploaded Assets/Mushrooms/<key>.png (🍄 until then). Names deliberately differ from the
        // four foods, except Shiitake — see ClearName for how the two are told apart.
        Add("champignons", "champignon_paris", "🍄", "Champignon de Paris", ItemRarity.Common);
        Add("champignons", "champignon_paille", "🍄", "Champignon de paille", ItemRarity.Common);
        Add("champignons", "enoki", "🍄", "Énoki", ItemRarity.Common);
        Add("champignons", "shimeji", "🍄", "Shimeji", ItemRarity.Common);
        Add("champignons", "lentin_chene", "🍄", "Shiitake", ItemRarity.Common);   // key kept: it is stored
        Add("champignons", "coulemelle", "🍄", "Coulemelle", ItemRarity.Common);
        Add("champignons", "nonnette_voilee", "🍄", "Nonnette voilée", ItemRarity.Common);
        Add("champignons", "clitocybe", "🍄", "Clitocybe en entonnoir", ItemRarity.Common);
        Add("champignons", "armillaire", "🍄", "Armillaire couleur de miel", ItemRarity.Common);
        Add("champignons", "russule_comestible", "🍄", "Russule comestible", ItemRarity.Common);
        Add("champignons", "petit_gris", "🍄", "Petit-gris", ItemRarity.Common);
        Add("champignons", "coprin_chevelu", "🍄", "Coprin chevelu", ItemRarity.Common);
        Add("champignons", "lactaire_delicieux", "🍄", "Lactaire délicieux", ItemRarity.Uncommon);
        Add("champignons", "bolet_trembles", "🍄", "Bolet des trembles", ItemRarity.Uncommon);
        Add("champignons", "girolle", "🍄", "Girolle", ItemRarity.Uncommon);
        Add("champignons", "russule_doree", "🍄", "Russule dorée", ItemRarity.Uncommon);
        Add("champignons", "polypore_soufre", "🍄", "Polypore soufré", ItemRarity.Uncommon);
        Add("champignons", "coprin_encre", "🍄", "Coprin noir d'encre", ItemRarity.Uncommon);
        Add("champignons", "agaric_bohus", "🍄", "Agaric de Bohus", ItemRarity.Uncommon);
        Add("champignons", "pholiote_doree", "🍄", "Pholiote dorée", ItemRarity.Uncommon);
        Add("champignons", "gomphide", "🍄", "Gomphide glutineux", ItemRarity.Uncommon);
        Add("champignons", "cepe_bordeaux", "🍄", "Cèpe de Bordeaux", ItemRarity.Rare);
        Add("champignons", "trompette_mort", "🍄", "Trompette de la mort", ItemRarity.Rare);
        Add("champignons", "morille_conique", "🍄", "Morille conique", ItemRarity.Rare, Season.Spring);
        Add("champignons", "lactaire_indigo", "🍄", "Lactaire indigo", ItemRarity.Rare);
        Add("champignons", "champignon_homard", "🍄", "Champignon homard", ItemRarity.Rare);
        Add("champignons", "maitake", "🍄", "Maitake", ItemRarity.Rare);
        Add("champignons", "truffe_noire", "🍄", "Truffe noire", ItemRarity.Legendary, Season.Winter);
        Add("champignons", "oronge", "🍄", "Oronge", ItemRarity.Legendary);
        Add("champignons", "matsutake", "🍄", "Matsutaké", ItemRarity.Legendary);
        // The garden's harvest: one item per product, no set, never in the shop.
        foreach (var p in GardenCatalog.Products)
            items.Add(new ItemInfo(p.Key, ItemKind.Produce, p.Emoji, p.Name, null, ItemRarity.Common, Season.None, null));
        // Cosmetics are items too, so gifts, trades and the inventory see them; their slot data
        // lives in CosmeticCatalog. No set: they are not part of the collection book.
        foreach (var c in CosmeticCatalog.All)
            items.Add(new ItemInfo(c.Key, ItemKind.Cosmetic, c.DefaultEmoji, CosmeticCatalog.Label(c), null, c.Rarity, c.Season, null));
        return items;
    }
}
