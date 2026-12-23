using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>An accessory as worn: its full cosmetic key and its style, already resolved.</summary>
public sealed record WornAccessory(string Key, string? Style);

/// <summary>
/// Everything a dressed Plynling picture depends on, and the attachment name it travels under.
/// <see cref="Shape"/> is the art key with « _baby » for a baby (« amanite_baby »), <see cref="Face"/>
/// the lowercase mood, <see cref="Aura"/> the aura key without « cos.aura. ». <see cref="Visit"/> puts
/// the picture on the larger visit canvas (<see cref="PlynlingArt.VisitSprite"/>), for the side-by-side
/// galleries. <see cref="Backdrop"/> is the place it stands in on its card, by its thème's short key
/// (« foret »), and never goes with <see cref="Visit"/>. A grave (<see cref="Grave"/>) and a place with nobody in it
/// (<see cref="Empty"/>) are looks too. The record is the painter's cache key (<see cref="PlynlingPainter"/>).
/// </summary>
public sealed partial record PlynlingLook(string Shape, string Face, bool Dirty, WornAccessory? First, WornAccessory? Second, string? Aura,
    WornAccessory? Third = null, bool Visit = false, string? Backdrop = null)
{
    private const string Prefix = "pl", Extension = ".webp", AccessoryPrefix = "cos.accessory.", AuraTag = "aura-", VisitTag = "visit",
        BackdropTag = "bg-", GraveShape = "memorial_", GraveFace = "tomb", Nobody = "vide";

    /// <summary>The memorial of <paramref name="tier"/> (1 to 5) for a species' art key, in a place.</summary>
    public static PlynlingLook Grave(string species, int tier, string backdrop) =>
        new($"{GraveShape}{species}_{tier}", GraveFace, false, null, null, null, Backdrop: backdrop);

    /// <summary>A place with nobody in it: a thème tried on by someone without a Plynling.</summary>
    public static PlynlingLook Empty(string backdrop) => new(Nobody, Nobody, false, null, null, null, Backdrop: backdrop);

    /// <summary>« cepe_3 » for the grave of a Cèpe at tier 3; null for a living look.</summary>
    public string? Memorial => Face == GraveFace && Shape.StartsWith(GraveShape, StringComparison.Ordinal) ? Shape[GraveShape.Length..] : null;

    public bool IsEmpty => Shape == Nobody;

    /// <summary>
    /// The attachment name: « pl__amanite_baby__content__dirty__bg-foret__noeud-rose_droite__ballon-rouge__aura-bulles.webp »
    /// (« visit » where « bg-… » is, for a visit picture).
    /// Segments are joined by « __ »; each item is its key without « cos.accessory. », then « -style »
    /// when it has one, in draw order. A look with a gap (a second item and no first) isn't canonical:
    /// it names the items as if the gap were closed.
    /// </summary>
    public string FileName
    {
        get
        {
            var parts = new List<string> { Prefix, Shape, Face };
            if (Dirty) parts.Add("dirty");
            if (Visit) parts.Add(VisitTag);
            if (Backdrop is not null) parts.Add(BackdropTag + Backdrop);
            foreach (var item in Items) parts.Add(ItemSegment(item));
            if (Aura is not null) parts.Add(AuraTag + Aura);
            return string.Join("__", parts) + Extension;
        }
    }

    /// <summary>The worn items, first to third, empties skipped.</summary>
    public IReadOnlyList<WornAccessory> Items => new[] { First, Second, Third }.OfType<WornAccessory>().ToList();

    private static string ItemSegment(WornAccessory item)
    {
        var name = item.Key.StartsWith(AccessoryPrefix, StringComparison.Ordinal) ? item.Key[AccessoryPrefix.Length..] : item.Key;
        return item.Style is null ? name : $"{name}-{item.Style}";
    }

    // One name part: letters and digits in runs joined by single « _ » (no dots, no dashes, no slashes).
    [GeneratedRegex("^[A-Za-z0-9]+(?:_[A-Za-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex Token();

    /// <summary>Whether <paramref name="s"/> is safe as one part of a look's name and of a layer's path.</summary>
    public static bool IsToken(string? s) => s is not null && Token().IsMatch(s);

    /// <summary>The look <paramref name="fileName"/> names (the inverse of <see cref="FileName"/>); null for anything else.</summary>
    public static PlynlingLook? Parse(string? fileName)
    {
        if (fileName is null || !fileName.EndsWith(Extension, StringComparison.Ordinal)) return null;
        var parts = fileName[..^Extension.Length].Split("__");
        if (parts.Length < 3 || parts[0] != Prefix || !IsToken(parts[1]) || !IsToken(parts[2])) return null;
        var i = 3;
        var dirty = i < parts.Length && parts[i] == "dirty";
        if (dirty) i++;
        var visit = i < parts.Length && parts[i] == VisitTag;
        if (visit) i++;
        string? backdrop = null;
        if (i < parts.Length && parts[i].StartsWith(BackdropTag, StringComparison.Ordinal))
        {
            backdrop = parts[i++][BackdropTag.Length..];
            if (!IsToken(backdrop)) return null;
        }
        string? aura = null;
        if (parts[^1].StartsWith(AuraTag, StringComparison.Ordinal))
        {
            aura = parts[^1][AuraTag.Length..];
            if (!IsToken(aura)) return null;
        }
        var end = parts.Length - (aura is null ? 0 : 1);
        var items = new List<WornAccessory>();
        for (; i < end; i++)
        {
            if (parts[i].StartsWith(AuraTag, StringComparison.Ordinal)) return null;     // an aura is last, never an item
            if (parts[i].StartsWith(BackdropTag, StringComparison.Ordinal)) return null; // a place comes before the items
            var dash = parts[i].IndexOf('-');
            var (key, style) = dash < 0 ? (parts[i], null) : (parts[i][..dash], parts[i][(dash + 1)..]);
            if (!IsToken(key) || (style is not null && !IsToken(style))) return null;
            items.Add(new WornAccessory(AccessoryPrefix + key, style));
        }
        if (items.Count > AccessoryFit.MaxWorn) return null;
        var look = new PlynlingLook(parts[1], parts[2], dirty, items.ElementAtOrDefault(0), items.ElementAtOrDefault(1), aura, items.ElementAtOrDefault(2), visit, backdrop);
        // Only the canonical spelling: anything else (an aura before an item, a stray segment) is not a look.
        return look.FileName == fileName ? look : null;
    }
}
