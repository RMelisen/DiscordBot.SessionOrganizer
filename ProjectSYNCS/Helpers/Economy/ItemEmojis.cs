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
    // stale and deleted on start. Bump a key's number on each redraw; a key's first
    // picture needs none. A set's badges keep a drawing of their own (icons.py, SET_BADGE_SUBJECTS),
    // so a redrawn set icon revises only itself.
    private static readonly Dictionary<string, int> Revisions = new(StringComparer.Ordinal)
    {
        ["col.abeille"] = 4, ["col.agate"] = 4, ["col.amethyste"] = 3, ["col.bague"] = 3,
        ["col.bille"] = 3, ["col.boussole"] = 2, ["col.bouton"] = 4, ["col.caillou_plat"] = 3, ["col.carte_tresor"] = 4,
        ["col.cerise"] = 3, ["col.chataigne"] = 4, ["col.chenille"] = 3, ["col.citrouille"] = 3,
        ["col.cle_rouillee"] = 4, ["col.coccinelle"] = 3, ["col.coquelicot"] = 4, ["col.coquillage"] = 4,
        ["col.coquille_escargot"] = 3, ["col.couronne"] = 3, ["col.cristal_givre"] = 3, ["col.feuille_chene"] = 3,
        ["col.flocon"] = 3, ["col.fourmi"] = 3, ["col.galet"] = 3, ["col.gland"] = 3,
        ["col.grillon"] = 4, ["col.meteorite"] = 4, ["col.morpho_bleu"] = 3, ["col.mouche"] = 4,
        ["col.moustique"] = 4, ["col.opale"] = 3, ["col.piece_ancienne"] = 3, ["col.plume"] = 3,
        ["col.plume_doree"] = 3, ["col.pomme_pin"] = 3, ["col.primevere"] = 3, ["col.quartz"] = 2, ["col.silex"] = 4,
        ["col.trefle"] = 2, ["col.trefle_quatre"] = 2,
        ["set.cailloux"] = 2, ["set.nature"] = 2, ["set.tresors"] = 2,
        ["set.saisons"] = 2, ["set.insectes"] = 2, ["set.champignons"] = 2,
        ["cos.accessory.collier_coquillages"] = 3, ["cos.accessory.moufles"] = 3, ["cos.accessory.casquette"] = 3,
        ["cos.accessory.lunettes"] = 3, ["cos.accessory.haut_de_forme"] = 3,
        ["cos.accessory.noeud_papillon"] = 2, ["cos.accessory.monocle"] = 2, ["cos.accessory.canne"] = 2,
        ["cos.accessory.montre_gousset"] = 2, ["cos.accessory.lunettes_rondes"] = 2, ["cos.accessory.cache_oeil"] = 2,
        ["cos.accessory.bonnet"] = 2, ["cos.accessory.bonnet_nuit"] = 2, ["cos.accessory.chapeau_paille"] = 2,
        ["cos.accessory.chapeau_champignon"] = 2, ["cos.accessory.couronne"] = 2, ["cos.accessory.couronne_fleurs"] = 2,
        ["cos.accessory.aureole"] = 2,
        ["cos.accessory.glace"] = 2, ["cos.accessory.sucette"] = 2, ["cos.accessory.cafe"] = 2,
        ["cos.accessory.onigiri"] = 2, ["cos.accessory.ballon"] = 2, ["cos.accessory.doudou"] = 2,
        ["cos.accessory.lanterne"] = 2, ["cos.accessory.bocal"] = 2,
        ["cos.accessory.noeud"] = 2, ["cos.accessory.echarpe"] = 2, ["cos.accessory.fleur"] = 2,
        ["cos.accessory.tulipe"] = 2, ["cos.accessory.plume_doree"] = 2, ["cos.accessory.medaillon"] = 2,
        ["cos.accessory.chapeau_chinois"] = 2, ["cos.accessory.sugegasa"] = 2, ["cos.accessory.kanzashi"] = 2,
        ["cos.accessory.eventail"] = 2, ["cos.accessory.katana"] = 2, ["cos.accessory.lunettes_coeur"] = 2,
        ["cos.accessory.canne_peche"] = 2,
        ["cos.aura.scintillements"] = 2, ["cos.aura.bulles"] = 2, ["cos.aura.petales"] = 2,
        ["cos.aura.flocons"] = 2, ["cos.aura.feuilles"] = 2, ["cos.aura.lucioles"] = 2,
        ["cos.aura.mouches"] = 2,
        ["cos.aura.confettis"] = 2, ["cos.aura.eclairs"] = 2, ["cos.aura.etoiles_filantes"] = 2,
        ["cos.aura.koi"] = 2, ["cos.aura.coeurs"] = 2, ["cos.aura.averse"] = 2,
        ["cos.grave.bougies"] = 2, ["cos.grave.paquerettes"] = 2, ["cos.grave.couronne_fleurs"] = 2,
        ["cos.grave.ble"] = 2, ["cos.grave.etoiles"] = 2,
        ["cos.grave.colombes"] = 2, ["cos.grave.papillons"] = 2, ["cos.grave.cristaux"] = 2,
        ["cos.grave.cercle_fees"] = 2,
        ["cos.grave.roses"] = 2, ["cos.grave.bambous"] = 2, ["cos.grave.lucioles"] = 2,
        ["cos.grave.glands"] = 2, ["cos.grave.plumes"] = 2, ["cos.grave.nuages"] = 2,
        ["cos.grave.coquillages"] = 2,
        ["cos.grave.bulles_savon"] = 2, ["cos.grave.coeurs"] = 2, ["cos.grave.notes_musique"] = 2,
        ["cos.grave.bonhomme_neige"] = 2, ["cos.grave.mousse"] = 2, ["cos.grave.roseaux"] = 2,
        ["cos.grave.aura_doree"] = 3, ["cos.grave.clair_de_lune"] = 3, ["cos.grave.lanternes"] = 3,
        ["cos.theme.prairie"] = 2, ["cos.theme.ciel"] = 2, ["cos.theme.aurore"] = 2,
        ["cos.theme.ocean"] = 2, ["cos.theme.braises"] = 2, ["cos.theme.lavande"] = 2,
        ["cos.theme.desert"] = 2,
        ["cos.theme.arc_en_ciel"] = 2, ["cos.theme.nuit_etoilee"] = 2, ["cos.theme.velours"] = 2,
        ["cos.theme.cerisiers"] = 2, ["cos.theme.feuilles_mortes"] = 2,
        ["cos.theme.flocons"] = 2, ["cos.theme.champignonniere"] = 2, ["cos.theme.riviere"] = 2,
        ["cos.theme.sous_bois"] = 2, ["cos.theme.jardin_bambou"] = 2, ["cos.theme.torii"] = 2,
        ["cos.grave.galets"] = 3, ["cos.theme.plage"] = 3, ["cos.theme.aurore_boreale"] = 3,
        ["cos.theme.caverne_tresors"] = 3, ["cos.theme.foret"] = 3, ["cos.theme.royal"] = 3, ["cos.grave.feuilles"] = 3,
        ["cos.title.petit"] = 2, ["cos.title.curieux"] = 2, ["cos.title.dormeur"] = 2,
        ["cos.title.farceur"] = 2,
        ["cos.title.sage"] = 2, ["cos.title.legendaire"] = 2, ["cos.title.botaniste"] = 2,
        ["cos.title.aventurier"] = 3, ["cos.title.champion"] = 3, ["cos.title.gourmet"] = 3,
        ["cos.title.chercheur_tresors"] = 3, ["cos.title.reveur"] = 3, ["cos.title.mysterieux"] = 3,
        ["trait.callous"] = 3, ["trait.diligent"] = 3, ["trait.improvident"] = 3, ["trait.profligate"] = 3,
        ["trait.shy"] = 3, ["trait.temperate"] = 3, ["trait.greedy"] = 3, ["trait.eccentric"] = 3,
        ["trait.comfort_eater"] = 2, ["trait.inappetetic"] = 2, ["trait.contrite"] = 2, ["trait.reclusive"] = 2,
        ["trait.irritable"] = 2, ["trait.confider"] = 2, ["trait.journaller"] = 2, ["trait.athletic"] = 2,
        ["trait.trusting"] = 2, ["trait.paranoid"] = 2, ["trait.zealous"] = 2, ["trait.compassionate"] = 2,
        ["trait.sadistic"] = 2,
        ["trait.vengeful"] = 2, ["trait.honest"] = 2, ["trait.deceitful"] = 2, ["trait.humble"] = 2,
        ["trait.arrogant"] = 2, ["trait.just"] = 2, ["trait.arbitrary"] = 2, ["trait.patient"] = 2,
        ["trait.impatient"] = 2, ["trait.gluttonous"] = 2,
        ["trait.forgiving"] = 2, ["trait.generous"] = 2, ["trait.gregarious"] = 2,
        ["trait.charming"] = 2, ["trait.chaste"] = 2, ["trait.lustful"] = 2, ["trait.content"] = 2,
        ["trait.ambitious"] = 2, ["trait.lazy"] = 2, ["trait.stubborn"] = 2, ["trait.fickle"] = 2,
        ["trait.bossy"] = 2, ["trait.curious"] = 2, ["trait.pensive"] = 2, ["trait.rowdy"] = 2,
        ["trait.brave"] = 2, ["trait.craven"] = 2, ["trait.calm"] = 2, ["trait.wrathful"] = 2,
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
