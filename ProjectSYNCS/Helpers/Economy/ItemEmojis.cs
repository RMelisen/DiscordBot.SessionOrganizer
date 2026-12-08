using System.Collections.Concurrent;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// The custom emoji markup of items, sets, cosmetics and Plynling traits pictured by the bot's own
/// application emojis — the Champignons (Assets/Mushrooms, a third-party pack) and every other icon
/// (Assets/Icons, drawn by tools/item-art) — by icon key. Filled once the gateway is ready by
/// <see cref="Services.ApplicationEmojiService"/>; until then, and for any key missing from it,
/// each caller falls back to its catalog's Unicode emoji.
/// </summary>
/// <remarks>
/// Static like the catalog it decorates: <see cref="ItemCatalog"/> is a static table read from
/// everywhere, and threading a service through every place that prints an item would buy
/// nothing. In memory only; it is rebuilt from Discord on every start.
/// </remarks>
public static class ItemEmojis
{
    // A mushroom's emoji is named after its sprite file, which is named after its key:
    // Assets/Mushrooms/girolle.png is col.girolle and the emoji shroom_girolle.
    public const string MushroomPrefix = "shroom_";

    public static string MushroomDirectory => Path.Combine(AppContext.BaseDirectory, "Assets", "Mushrooms");
    public static string IconDirectory => Path.Combine(AppContext.BaseDirectory, "Assets", "Icons");

    // Sets, traits and set badges are not items, so their icon keys get a prefix of their own. A
    // badge joins its set and tier with « _ », not « . »: everything after the prefix becomes the
    // emoji name, where a dot is refused (b_champignons_diamond).
    public static string SetKey(string setKey) => "set." + setKey;
    public static string TraitKey(string traitKey) => "trait." + traitKey;
    public static string BadgeKey(string setKey, CollectionTier tier) => $"badge.{setKey}_{tier.ToString().ToLowerInvariant()}";

    // Every other icon is Assets/Icons/<icon key>.png, and its emoji name swaps the key's prefix for
    // a short one: Discord allows [A-Za-z0-9_] and 32 characters, and « cos.accessory. » alone would
    // eat 14 of them. The longest today is ac_collier_coquillages (22).
    // Redrawing a whole family changes its prefix: an uploaded emoji is never replaced, so new names
    // are what make the bot upload the new pictures. tr2_ is the 22×22 traits; the old tr_ emojis
    // are stale (StaleNames, add the old prefix to RetiredPrefixes) and deleted on start. pb_ is the
    // Plynling badges' rosettes (plbadge.<palier>_<tier>, BadgeInfo.IconKey), apart from the members' b_.
    private static readonly (string Key, string Emoji)[] Prefixes =
    {
        ("col.", "c_"), ("set.", "s_"), ("cos.theme.", "th_"), ("cos.title.", "ti_"),
        ("cos.accessory.", "ac_"), ("cos.grave.", "gr_"), ("cos.aura.", "au_"), ("trait.", "tr2_"), ("badge.", "b_"),
        ("plbadge.", "pb_"), ("ui.", "ui_"),
    };

    // Redrawing one picture gives it a revision instead: « _v2 » after its name, so the new picture
    // uploads under a new name without touching the family's other emojis. The old emoji is then
    // stale and deleted on start. Bump a key's number on each redraw. A set's icon is
    // also its five badges' subject: redrawing one means revising all six (the checks hold this).
    private static readonly Dictionary<string, int> Revisions = new(StringComparer.Ordinal)
    {
        ["col.abeille"] = 3, ["col.agate"] = 3, ["col.amethyste"] = 2, ["col.bague"] = 2,
        ["col.bille"] = 2, ["col.bouton"] = 3, ["col.caillou_plat"] = 2, ["col.carte_tresor"] = 3,
        ["col.cerise"] = 2, ["col.chataigne"] = 3, ["col.chenille"] = 2, ["col.citrouille"] = 2,
        ["col.cle_rouillee"] = 3, ["col.coccinelle"] = 2, ["col.coquelicot"] = 3, ["col.coquillage"] = 3,
        ["col.coquille_escargot"] = 2, ["col.couronne"] = 2, ["col.cristal_givre"] = 2, ["col.feuille_chene"] = 2,
        ["col.flocon"] = 2, ["col.fourmi"] = 2, ["col.galet"] = 2, ["col.gland"] = 2,
        ["col.grillon"] = 3, ["col.meteorite"] = 3, ["col.morpho_bleu"] = 2, ["col.mouche"] = 3,
        ["col.moustique"] = 3, ["col.opale"] = 2, ["col.piece_ancienne"] = 2, ["col.plume"] = 2,
        ["col.plume_doree"] = 2, ["col.pomme_pin"] = 2, ["col.primevere"] = 2, ["col.silex"] = 3,
        ["cos.accessory.collier_coquillages"] = 2, ["cos.accessory.moufles"] = 2, ["cos.accessory.casquette"] = 2,
        ["cos.accessory.lunettes"] = 2, ["cos.accessory.haut_de_forme"] = 2,
        ["cos.grave.aura_doree"] = 2, ["cos.grave.clair_de_lune"] = 2, ["cos.grave.lanternes"] = 2,
        ["cos.grave.galets"] = 2, ["cos.theme.plage"] = 2, ["cos.theme.aurore_boreale"] = 2,
        ["cos.theme.caverne_tresors"] = 2, ["cos.theme.foret"] = 2, ["cos.theme.royal"] = 2, ["cos.grave.feuilles"] = 2,
        ["cos.title.aventurier"] = 2, ["cos.title.champion"] = 2, ["cos.title.gourmet"] = 2,
        ["cos.title.chercheur_tresors"] = 2, ["cos.title.reveur"] = 2, ["cos.title.mysterieux"] = 2,
        ["trait.callous"] = 2, ["trait.diligent"] = 2, ["trait.improvident"] = 2, ["trait.profligate"] = 2,
        ["trait.shy"] = 2, ["trait.temperate"] = 2, ["trait.greedy"] = 2, ["trait.eccentric"] = 2,
        ["badge.generous"] = 2, ["badge.weathervane"] = 2, ["badge.quoicoubeh"] = 2, ["badge.tron"] = 2,
        ["badge.threat"] = 2, ["badge.night_owl"] = 2, ["badge.glitch"] = 2,
        ["badge.voice_bronze"] = 2, ["badge.voice_silver"] = 2, ["badge.voice_gold"] = 2,
        ["badge.voice_platinum"] = 2, ["badge.voice_diamond"] = 2,
    };

    public static IEnumerable<string> RevisedKeys => Revisions.Keys;

    private static readonly ConcurrentDictionary<string, string> ByKey = new();

    public static string? For(string itemKey) => ByKey.TryGetValue(itemKey, out var markup) ? markup : null;

    public static void Set(string itemKey, string markup) => ByKey[itemKey] = markup;

    public static int Count => ByKey.Count;

    public static string Markup(string name, ulong id) => $"<:{name}:{id}>";

    /// <summary>The emoji name for an icon in Assets/Icons; null for a key of no known kind.</summary>
    public static string? EmojiName(string iconKey)
    {
        foreach (var (key, emoji) in Prefixes)
            if (iconKey.StartsWith(key, StringComparison.Ordinal))
                return emoji + iconKey[key.Length..] + (Revisions.TryGetValue(iconKey, out var r) ? $"_v{r}" : "");
        return null;
    }

    /// <summary>
    /// Every sprite the bot ships, with its icon key and emoji name — or a null name when the file
    /// matches nothing and must be skipped. Pure apart from listing the two folders, so the check
    /// reads them exactly as the bot does.
    /// </summary>
    public static IEnumerable<IconSource> Sources(string mushroomDir, string iconDir)
    {
        foreach (var file in PngsIn(mushroomDir))
        {
            var slug = Path.GetFileNameWithoutExtension(file);
            var key = $"col.{slug}";
            yield return new IconSource(file, key, ItemCatalog.ByKey(key) is null ? null : MushroomPrefix + slug);
        }
        foreach (var file in PngsIn(iconDir))
        {
            var key = Path.GetFileNameWithoutExtension(file);
            yield return new IconSource(file, key, IsIconKey(key) ? EmojiName(key) : null);
        }
    }

    // Family prefixes the bot named emojis with once and no longer does: a redrawn family's old
    // emojis still carry them. Append when a family gets a new prefix (traits: tr_ → tr2_) or loses
    // its pictures (pr_, the garden's produce: shown by their catalogue emoji since 8.34.5).
    private static readonly string[] RetiredPrefixes = { "tr_", "pr_" };

    /// <summary>
    /// The application emojis the bot made and no longer uses: named with one of its prefixes
    /// (today's or retired) but matching no shipped sprite — a redrawn icon's earlier revision, an
    /// old family prefix, a retired item. Empty when no sprite was found at all, so a publish missing
    /// its assets never wipes the emojis. An emoji named outside the bot's prefixes is never stale.
    /// </summary>
    public static IReadOnlyList<string> StaleNames(IEnumerable<string> existing, IEnumerable<IconSource> sources)
    {
        var current = sources.Select(s => s.EmojiName).OfType<string>().ToHashSet(StringComparer.Ordinal);
        if (current.Count == 0) return Array.Empty<string>();
        var owned = Prefixes.Select(p => p.Emoji).Append(MushroomPrefix).Concat(RetiredPrefixes).ToArray();
        return existing
            .Where(n => !current.Contains(n) && owned.Any(p => n.StartsWith(p, StringComparison.Ordinal)))
            .ToList();
    }

    private static bool IsIconKey(string key) =>
        ItemCatalog.IsIconKey(key)
        || key.StartsWith("trait.", StringComparison.Ordinal) && PlynlingTraits.ByKey(key["trait.".Length..]) is not null
        || CollectionTiers.IsBadgeKey(key)
        || MemberBadges.IsIconKey(key)
        || PlynlingBadges.IsIconKey(key)
        || UiIcons.IsIconKey(key);

    private static string[] PngsIn(string dir) => Directory.Exists(dir) ? Directory.GetFiles(dir, "*.png") : Array.Empty<string>();

    // For the checks only: back to the fallbacks.
    public static void Clear() => ByKey.Clear();
}

/// <summary>A sprite file, the icon key it pictures, and its emoji name (null: skip it).</summary>
public sealed record IconSource(string File, string Key, string? EmojiName);
