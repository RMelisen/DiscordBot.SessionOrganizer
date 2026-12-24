using System.Text.Json;
using SixLabors.ImageSharp.PixelFormats;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// How a card's bigger hats, held items and cap items follow the body (<c>big/motion.json</c>, written with their stills by
/// tools/plynling-art's `python export.py big`): for each shape and face, how many cells lower they sit on each
/// tick; and the ice's tint, so a frozen one takes the same as the small drawings.
/// </summary>
internal sealed record PlynlingMotion(Rgba32 Tint, double Share, IReadOnlyDictionary<string, PlynlingMotion.Rows> Faces)
{
    /// <summary>The rows of one face, one per tick, positive down. A starving cap sags, so what is on it has its own.</summary>
    internal sealed record Rows(int[] Held, int[] Hat);

    private const int Ticks = 16;                       // the loop every drawing shares (FRAMES in motion.py)

    // As read: anything may be missing.
    private sealed record Table(int[]? Tint, double Share, Dictionary<string, Rows?>? Faces);

    private sealed record Loaded(string Root, PlynlingMotion? Motion);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static Loaded? _last;

    /// <summary>
    /// The table under <paramref name="root"/>, read once; null when it is missing, unreadable or not whole, said once
    /// in the painter's log: cards then show the small drawings.
    /// </summary>
    internal static PlynlingMotion? Load(string root)
    {
        if (_last is { } last && last.Root == root) return last.Motion;
        PlynlingMotion? motion = null;
        try
        {
            var table = JsonSerializer.Deserialize<Table>(File.ReadAllText(Path.Combine(root, "big", "motion.json")), Json);
            if (table is not { Tint: [var r, var g, var b], Faces: { Count: > 0 } faces })
                throw new InvalidDataException("motion.json has no tint or no faces");
            if (faces.FirstOrDefault(f => f.Value is not { Held.Length: Ticks, Hat.Length: Ticks }) is { Key: { } face })
                throw new InvalidDataException($"motion.json has no {Ticks} rows for {face}");
            motion = new PlynlingMotion(new Rgba32((byte)r, (byte)g, (byte)b), table.Share, faces!);
        }
        catch (Exception ex)
        {
            PlynlingPainter.Log($"[PlynlingPainter] no big hats, held items or cap items: {ex.GetType().Name}: {ex.Message}");
        }
        _last = new Loaded(root, motion);
        return motion;
    }

    /// <summary>A colour under the ice, rounded as the drawings' own (common.lerp).</summary>
    internal Rgba32 Iced(Rgba32 c)
    {
        byte Mix(byte from, byte to) => (byte)(int)(from + (to - from) * Share);
        return new Rgba32(Mix(c.R, Tint.R), Mix(c.G, Tint.G), Mix(c.B, Tint.B), c.A);
    }
}
