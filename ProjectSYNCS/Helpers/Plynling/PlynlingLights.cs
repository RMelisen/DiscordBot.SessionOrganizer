using System.Text.Json;
using SixLabors.ImageSharp.PixelFormats;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// What an aura does to the light of the place its Plynling stands in (<c>air/lights.json</c>, written with the
/// auras by tools/plynling-art's `python export.py air`): by place, the colours that stay lit (a moon, a flame, a
/// window), and for each aura that changes the light what the others are multiplied by.
/// </summary>
internal sealed record PlynlingLights(IReadOnlyDictionary<string, PlynlingLights.Place> Places)
{
    internal sealed record Place(IReadOnlySet<Rgba32> Lit, IReadOnlyDictionary<string, int[]> Lights);

    /// <summary>One place in one aura's light: red, green and blue over 256, but for the lit colours.</summary>
    internal sealed record Light(IReadOnlySet<Rgba32> Lit, int[] By)
    {
        /// <summary>Rounded as the drawings' own (relit in air.py), whose readability is what was checked.</summary>
        internal Rgba32 On(Rgba32 c) => Lit.Contains(c) ? c : new Rgba32((byte)(c.R * By[0] >> 8), (byte)(c.G * By[1] >> 8), (byte)(c.B * By[2] >> 8), c.A);
    }

    // As read: anything may be missing.
    private sealed record Table(Dictionary<string, Row?>? Places);
    private sealed record Row(string[]? Lit, Dictionary<string, int[]?>? Lights);

    private sealed record Loaded(string Root, PlynlingLights? Lights);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static Loaded? _last;

    /// <summary>
    /// The table under <paramref name="root"/>, read once; null when it is missing, unreadable or not whole, said
    /// once in the painter's log: a place then keeps its own light, whatever the aura.
    /// </summary>
    internal static PlynlingLights? Load(string root)
    {
        if (_last is { } last && last.Root == root) return last.Lights;
        PlynlingLights? lights = null;
        try
        {
            var table = JsonSerializer.Deserialize<Table>(File.ReadAllText(Path.Combine(root, "air", "lights.json")), Json);
            if (table is not { Places: { Count: > 0 } places }) throw new InvalidDataException("lights.json has no places");
            lights = new PlynlingLights(places.ToDictionary(p => p.Key, p => Whole(p.Key, p.Value)));
        }
        catch (Exception ex)
        {
            PlynlingPainter.Log($"[PlynlingPainter] no aura changes the light: {ex.GetType().Name}: {ex.Message}");
        }
        _last = new Loaded(root, lights);
        return lights;
    }

    private static Place Whole(string key, Row? row)
    {
        if (row is not { Lit: { } lit, Lights: { } lights } || lights.Values.Any(by => by is not { Length: 3 } || by.Any(n => n is < 0 or > 256)))
            throw new InvalidDataException($"lights.json isn't whole for {key}");
        return new Place(lit.Select(c => Rgba32.ParseHex(c)).ToHashSet(), lights!);
    }

    /// <summary>Null when the aura leaves that place's light alone.</summary>
    internal Light? Of(string place, string aura) =>
        Places.TryGetValue(place, out var p) && p.Lights.TryGetValue(aura, out var by) ? new Light(p.Lit, by) : null;
}
