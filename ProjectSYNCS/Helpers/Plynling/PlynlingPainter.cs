using System.Diagnostics;
using Discord;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using Image = SixLabors.ImageSharp.Image;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// Draws a Plynling (its accessories, its aura, the place its card shows it in) from the layers tools/plynling-art exports into
/// Assets/Plynlings (`python export.py layers`), as the 8× animated lossless WebP the bare
/// pictures are. A singleton by being static: one
/// bounded, lock-guarded cache of encoded pictures keyed by the look, reset on restart.
/// </summary>
/// <remarks>
/// Every layer is a loop on the shared 125 ms tick (motion.py FRAME_MS). The encoder merges identical
/// consecutive frames, so a layer may have fewer frames than the loop (a still is one frame): frames
/// are expanded to ticks by their delay, composed tick by tick, and merged back on encode. Each frame
/// is written whole (Source blending, RestoreToBackground disposal), so a pixel going transparent stays so.
/// The largest canvas in play wins (an adult in a hat: the 320 px hat canvas) and every layer sits at
/// its foot. Back to front: the base, the accessories (their pixels replace what's under them), the
/// mood marks repainted over an accessory (only with a right-hand or a big item, which may cover them), then
/// the aura, whose particles land only where the picture is nearly empty (auras.py SHADOW_ALPHA). The
/// place, when the look has one, goes under that finished picture. In a place, a hat, a held item or one
/// on the cap is its bigger still (big/), moved with the body by <see cref="PlynlingMotion"/>; an item without one shows its small
/// drawing. There the aura isn't the layer round the body but one loop for the whole place (air/), laid on it in the
/// light <see cref="PlynlingLights"/> gives it, under the Plynling: so nothing passes in front of it, and one
/// drawing serves every shape and every hat. An aura without a usable loop is today's, round the body.
/// </remarks>
public static class PlynlingPainter
{
    private const int Tick = 125;
    private const byte ShadowAlpha = 90;
    private const int CacheSize = 256;                  // 50 to 70 KB each in a place: some 15 MB when full
    private const int SlowDrawMs = 500;
    private const string AccessoryPrefix = "cos.accessory.";

    /// <summary>The place of a Plynling without a thème, and of a thème whose place has no file.</summary>
    public const string DefaultBackdrop = "clairiere";

    /// <summary>The layers' root: base/, acc/, big/, aura/, air/, marks/, backdrop/, memorial/. The checks point it at the repo copy.</summary>
    public static string AssetsRoot { get; set; } = Path.Combine(AppContext.BaseDirectory, "Assets", "Plynlings");

    /// <summary>Where a failed draw is reported, once per look (the checks capture it).</summary>
    public static Action<string> Log { get; set; } = m => Console.Error.WriteLine(m);

    private static readonly BoundedMap<PlynlingLook, byte[]> Cache = new(CacheSize);
    // Failures aren't cached (the art may appear after a redeploy); this only keeps the log quiet.
    private static readonly BoundedSet<PlynlingLook> Reported = new(CacheSize);
    private static readonly BoundedSet<string> BadLoops = new(CacheSize);
    // One picture at a time: two clicks on one card draw it once, and a picture in a place takes about
    // 90 MB of frames while it is drawn, which the Pi shouldn't pay several times over.
    private static readonly Lock Drawing = new();

    /// <summary>
    /// The look as an animated WebP, from the cache or drawn now; null when a layer is missing or
    /// anything throws (logged once per look). The array is shared: never write to it.
    /// </summary>
    public static byte[]? Draw(PlynlingLook look)
    {
        if (Cache.TryGet(look, out var hit)) return hit;
        lock (Drawing) return Cache.TryGet(look, out hit) ? hit : DrawNow(look);
    }

    private static byte[]? DrawNow(PlynlingLook look)
    {
        byte[] bytes;
        var timer = Stopwatch.StartNew();
        try
        {
            bytes = Paint(look);
        }
        catch (Exception ex)
        {
            bool first;
            lock (Reported) first = Reported.Add(look);
            if (first) Log($"[PlynlingPainter] could not draw {look.FileName}: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
        // The first draw after a restart JIT-compiles the codec (no ReadyToRun on the Pi): worth a line.
        if (timer.ElapsedMilliseconds > SlowDrawMs) Log($"[PlynlingPainter] drew {look.FileName} in {timer.ElapsedMilliseconds} ms");
        Cache.Set(look, bytes);
        return bytes;
    }

    /// <summary>
    /// One throwaway draw so the codec is compiled before the first real card (the Pi has no
    /// ReadyToRun), then the same picture again, timed: that line says how fast this machine draws, which
    /// sizes the pictures. Never throws: <see cref="Draw"/> reports its own failures, and anything else is logged.
    /// </summary>
    public static void WarmUp()
    {
        try
        {
            var look = new PlynlingLook("amanite", "content", false, new WornAccessory(AccessoryPrefix + "couronne", null), null, null,
                Backdrop: DefaultBackdrop);
            if (Draw(look) is null) return;
            lock (Drawing)
            {
                var timer = Stopwatch.StartNew();
                var bytes = Paint(look);                    // not Draw: the cache would answer
                timer.Stop();
                var size = Image.Identify(bytes);
                Log($"[PlynlingPainter] warm: {size.Width}x{size.Height} in {timer.ElapsedMilliseconds} ms");
            }
        }
        catch (Exception ex)
        {
            Log($"[PlynlingPainter] warm-up failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// The pictures a card shows by <c>attachment://pl__…</c> (thumbnails, galleries, files), drawn or
    /// from the cache, one per name. Fresh streams each call: the caller disposes them. A name that
    /// can't be drawn is left out (logged by <see cref="Draw"/>).
    /// </summary>
    public static IReadOnlyList<FileAttachment> FilesFor(MessageComponent components)
    {
        var files = new List<FileAttachment>();
        foreach (var name in NamesIn(components))
        {
            if (PlynlingLook.Parse(name) is not { } look || Draw(look) is not { } bytes) continue;
            files.Add(new FileAttachment(new MemoryStream(bytes, writable: false), name));
        }
        return files;
    }

    /// <summary>The distinct <c>pl__…</c> picture names a card references by <c>attachment://</c>.</summary>
    public static IReadOnlyList<string> NamesIn(MessageComponent components)
    {
        const string scheme = "attachment://pl__";
        return Urls(components.Components).Distinct(StringComparer.Ordinal)
            .Where(u => u.StartsWith(scheme, StringComparison.Ordinal))
            .Select(u => u["attachment://".Length..]).ToList();
    }

    private static IEnumerable<string> Urls(IEnumerable<IMessageComponent> components)
    {
        foreach (var c in components)
        {
            switch (c)
            {
                case ContainerComponent x:
                    foreach (var u in Urls(x.Components)) yield return u;
                    break;
                case SectionComponent x:
                    foreach (var u in Urls(x.Components)) yield return u;
                    if (x.Accessory is not null)
                        foreach (var u in Urls(new[] { x.Accessory })) yield return u;
                    break;
                case ActionRowComponent x:
                    foreach (var u in Urls(x.Components)) yield return u;
                    break;
                case ThumbnailComponent { Media.Url: { } u }:
                    yield return u;
                    break;
                case MediaGalleryComponent x:
                    foreach (var item in x.Items)
                        if (item.Media.Url is { } u) yield return u;
                    break;
                case FileComponent { File.Url: { } u }:
                    yield return u;
                    break;
            }
        }
    }

    private static string Name(WornAccessory item) =>
        item.Key.StartsWith(AccessoryPrefix, StringComparison.Ordinal) ? item.Key[AccessoryPrefix.Length..] : item.Key;

    // Held in a hand: the only items whose right-hand side covers the mood marks.
    private static bool RightHand(WornAccessory item) =>
        AccessoryFit.Category(item.Key) == AccessoryCategory.Held && item.Style is { } s && (s == "droite" || s.EndsWith("_droite", StringComparison.Ordinal));

    private static bool IsHat(WornAccessory item) => AccessoryFit.Category(item.Key) == AccessoryCategory.Hat;

    // On the cap or over it: it goes down with a starving cap, which sags.
    private static bool OnCap(WornAccessory item) => AccessoryFit.Category(item.Key) is AccessoryCategory.Hat or AccessoryCategory.Head;

    private const string Frozen = "frozen";

    // One accessory of a picture: its layer, a loop of its own; or a big still, with how many cells lower it sits on
    // each tick, and the table whose ice tints it when it is frozen.
    private sealed record Worn(string Path, int[]? Rows = null, PlynlingMotion? Ice = null);

    private static byte[] Paint(PlynlingLook look)
    {
        // Under to over: neck, hands, eyes, hat, head, held (unknown keys last, ties by key).
        var items = AccessoryFit.InDrawOrder(look.Items);
        var names = new[] { look.Shape, look.Face, look.Aura, look.Backdrop }.Concat(items.Select(Name)).Concat(items.Select(i => i.Style));
        if (!PlynlingLook.IsToken(look.Shape) || !PlynlingLook.IsToken(look.Face)
            || names.Any(n => n is not null && !PlynlingLook.IsToken(n)))
            throw new ArgumentException("a part of the look isn't a plain name");
        if (look.Backdrop is not null ? look.Visit : look.IsEmpty)
            throw new ArgumentException("a visit picture has no place, and a picture of nobody needs one");

        string Layer(string folder, string name) => Path.Combine(AssetsRoot, folder, name + ".webp");
        var place = look.Backdrop is null ? null : Layer("backdrop", look.Backdrop);
        if (place is not null && !File.Exists(place)) place = Layer("backdrop", DefaultBackdrop);
        if (look.IsEmpty) return File.ReadAllBytes(place!);
        var shapeFace = $"{look.Shape}_{look.Face}";
        Worn Wear(WornAccessory item)
        {
            var drawing = Name(item) + (item.Style is null ? "" : "_" + item.Style);
            var still = Layer("big", $"{look.Shape}_{drawing}");
            if (look.Backdrop is not null && File.Exists(still)
                && PlynlingMotion.Load(AssetsRoot) is { } motion && motion.Faces.TryGetValue(shapeFace, out var rows))
                return new Worn(still, OnCap(item) ? rows.Hat : rows.Held, look.Face == Frozen ? motion : null);
            return new Worn(Layer("acc", $"{shapeFace}_{drawing}"));
        }
        var worn = items.Select(i => (Category: AccessoryFit.Category(i.Key), Layer: Wear(i))).ToList();
        // A big held item covers the whole hand: mittens close round it instead of vanishing under it.
        if (worn.Any(w => w is { Category: AccessoryCategory.Held, Layer.Rows: not null }))
            worn = worn.OrderBy(w => w.Category == AccessoryCategory.Hands).ToList();
        var accessories = worn.Select(w => w.Layer).ToList();
        // No marks file is normal for a face without mood extras (content, sad).
        var marks = items.Any(RightHand) || accessories.Any(a => a.Rows is not null) ? Layer("marks", shapeFace) : null;
        if (marks is not null && !File.Exists(marks)) marks = null;
        // An adult in a hat has an aura with more room above; a baby's picture already has it.
        var tall = items.Any(IsHat) && !look.Shape.EndsWith("_baby", StringComparison.Ordinal);
        var behind = place is null ? null : Load(place);
        var air = behind is null || look.Aura is null ? null : LoadAir(Layer("air", look.Aura), behind);
        var aura = look.Aura is null || air is not null ? null : Layer("aura", $"{shapeFace}_{look.Aura}{(tall ? "_tall" : "")}");
        var bare = look.Memorial is { } memorial ? Layer("memorial", memorial) : Layer("base", shapeFace + (look.Dirty ? "_dirty" : ""));
        var picture = Compose(bare, accessories, marks, aura);
        if (look.Visit) picture = OnVisitCanvas(picture);
        if (behind is not null)
            picture = OnBackdrop(picture, behind, air, air is null ? null : PlynlingLights.Load(AssetsRoot)?.Of(Path.GetFileNameWithoutExtension(place!), look.Aura!));
        return Encode(picture.W, picture.H, picture.Frames, picture.Delays);
    }

    // The visit canvas, in sprite cells: the 32-cell sprite centred on 40 (VISIT_CANVAS in
    // tools/plynling-art/export.py), so a dressed visit picture sits where the bare one does.
    private const int SpriteCells = 32, VisitCells = 40;

    /// <summary>
    /// The picture moved onto the square visit canvas: centred across, its foot where the bare
    /// sprite's is. A hat that would poke out of the top pushes the whole picture down just enough.
    /// </summary>
    private static Picture OnVisitCanvas(Picture p)
    {
        var size = p.BareW * VisitCells / SpriteCells;
        if (p.W > size) throw new InvalidOperationException($"a {p.W} px picture is wider than the {size} px visit canvas");
        var top = p.H;
        foreach (var f in p.Frames)
            for (var i = 0; i < f.Length && i / p.W < top; i++)
                if (f[i].A != 0) top = i / p.W;
        var foot = Math.Max(size - (size - p.BareH) / 2, p.H - top);
        if (foot > size) throw new InvalidOperationException($"a {p.H - top} px tall picture doesn't fit the {size} px visit canvas");
        int ox = (size - p.W) / 2, oy = foot - p.H;
        var frames = p.Frames.Select(f =>
        {
            var o = new Rgba32[size * size];
            for (var y = top; y < p.H; y++)
                f.AsSpan(y * p.W, p.W).CopyTo(o.AsSpan((y + oy) * size + ox, p.W));
            return o;
        }).ToList();
        return p with { W = size, H = size, Frames = frames };
    }

    // The strip of ground under a sprite's foot in a place: 3 cells (FOOT in tools/plynling-art/backdrops.py).
    private const int GroundUnderFoot = 24;

    private const int LoopTicks = 16;                   // the loop every drawing shares (FRAMES in motion.py)

    // The aura that fills a place, one pixel a cell; null without one, or when it can't be used (said once).
    private static Frames? LoadAir(string path, Frames place)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var air = Load(path);
            if (air.W * CellSize == place.W && air.H * CellSize == place.H && air.Ticks.Count == LoopTicks) return air;
            throw new InvalidDataException($"{air.W}x{air.H} over {air.Ticks.Count} ticks");
        }
        catch (Exception ex)
        {
            bool first;
            lock (BadLoops) first = BadLoops.Add(path);
            if (first) Log($"[PlynlingPainter] no {Path.GetFileNameWithoutExtension(path)} that fills its place: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    /// <summary>A tick of the place in the aura's light, with the aura's cells on it.</summary>
    private static Rgba32[] Filled(Frames place, int t, Frames air, PlynlingLights.Light? light)
    {
        var bare = place.Ticks[place.Ticks.Count == 1 ? 0 : t];
        var cells = air.Ticks[t];
        var o = new Rgba32[bare.Length];
        for (var y = 0; y < air.H; y++)
        {
            var row = o.AsSpan(y * CellSize * place.W, place.W);
            for (var x = 0; x < air.W; x++)
            {
                var c = bare[y * CellSize * place.W + x * CellSize];
                if (light is not null) c = light.On(c);
                if (cells[y * air.W + x] is { A: not 0 } s) c = Over(s, c);
                row.Slice(x * CellSize, CellSize).Fill(c);
            }
            for (var i = 1; i < CellSize; i++) row.CopyTo(o.AsSpan((y * CellSize + i) * place.W, place.W));
        }
        return o;
    }

    /// <summary>The finished picture standing in a place: centred across, its foot on the ground.</summary>
    private static Picture OnBackdrop(Picture p, Frames place, Frames? air, PlynlingLights.Light? light)
    {
        int ox = (place.W - p.W) / 2, oy = place.H - GroundUnderFoot - p.H;
        if (ox < 0 || oy < 0) throw new InvalidOperationException($"a {p.W}x{p.H} px picture doesn't fit a {place.W}x{place.H} px place");
        var ticks = p.Frames.SelectMany((f, i) => Enumerable.Repeat(f, p.Delays[i] / Tick)).ToList();
        var length = Math.Max(Math.Max(ticks.Count, place.Ticks.Count), air?.Ticks.Count ?? 1);
        if (new[] { ticks.Count, place.Ticks.Count }.Any(n => n != length && n != 1))
            throw new InvalidOperationException($"loop lengths differ: {ticks.Count} and {place.Ticks.Count} ticks");

        var frames = new List<Rgba32[]>();
        var delays = new List<int>();
        for (var t = 0; t < length; t++)
        {
            var o = air is null ? (Rgba32[])place.Ticks[place.Ticks.Count == 1 ? 0 : t].Clone() : Filled(place, t, air, light);
            var over = ticks[ticks.Count == 1 ? 0 : t];
            for (var y = 0; y < p.H; y++)
            for (var x = 0; x < p.W; x++)
                if (over[y * p.W + x] is { A: not 0 } s)
                {
                    ref var under = ref o[(y + oy) * place.W + x + ox];
                    under = Over(s, under);
                }
            AddTick(frames, delays, o);
        }
        return p with { W = place.W, H = place.H, Frames = frames, Delays = delays };
    }

    // Identical consecutive ticks become one frame (as Pillow does): false when `o` only lengthened the last one.
    private static bool AddTick(List<Rgba32[]> frames, List<int> delays, Rgba32[] o)
    {
        if (frames.Count > 0 && o.AsSpan().SequenceEqual(frames[^1]))
        {
            delays[^1] += Tick;
            return false;
        }
        frames.Add(o);
        delays.Add(Tick);
        return true;
    }

    /// <summary>
    /// The base with each accessory layer over it in order, the marks repainted where an accessory
    /// covered them, then the aura. Throws on a missing file. The checks use it to draw the marks alone.
    /// </summary>
    public static byte[] Compose(string basePath, IReadOnlyList<string> accessoryPaths, string? marksPath, string? auraPath)
    {
        var p = Compose(basePath, accessoryPaths.Select(a => new Worn(a)).ToList(), marksPath, auraPath);
        return Encode(p.W, p.H, p.Frames, p.Delays);
    }

    // The composed frames before encoding, with the bare sprite's size (the visit canvas is measured from it).
    private sealed record Picture(int W, int H, int BareW, int BareH, List<Rgba32[]> Frames, List<int> Delays);

    private static Picture Compose(string basePath, IReadOnlyList<Worn> worn, string? marksPath, string? auraPath)
    {
        var bare = Load(basePath);
        var accessories = worn.Select(a => a.Ice is { } ice ? Iced(Load(a.Path), ice) : Load(a.Path)).ToList();
        int w = accessories.Select(l => l.W).Append(bare.W).Max(), h = accessories.Select(l => l.H).Append(bare.H).Max();
        var marks = marksPath is null ? null : Load(marksPath);
        var particles = auraPath is null ? null : Load(auraPath);

        var all = accessories.Append(bare).Append(marks).Append(particles).OfType<Frames>().ToList();
        var loops = all.Select(l => l.Ticks.Count).Concat(worn.Select(a => a.Rows?.Length ?? 1)).ToList();
        var length = loops.Max();
        if (loops.Any(n => n != length && n != 1))
            throw new InvalidOperationException($"loop lengths differ: {string.Join(", ", loops)} ticks");
        if (all.Any(l => l.W > w || l.H > h))
            throw new InvalidOperationException("a layer is larger than the canvas");

        // A tick that repeats the last frame leaves its canvas for the next one, as is `covered`.
        var frames = new List<Rgba32[]>();
        var delays = new List<int>();
        var covered = marks is null ? null : new bool[w * h];
        Rgba32[]? o = null;
        for (var t = 0; t < length; t++)
        {
            if (o is null) o = new Rgba32[w * h];
            else Array.Clear(o);                       // the base may not fill a hat canvas
            if (covered is not null) Array.Clear(covered);
            Place(bare, t, w, o, covered, Pass.Base);
            for (var a = 0; a < accessories.Count; a++)
            {
                if (worn[a].Rows is { } rows) Place(accessories[a], t, w, o, covered, Pass.Still, rows[t] * CellSize);
                else Place(accessories[a], t, w, o, covered, Pass.Accessory);
            }
            if (marks is not null) Place(marks, t, w, o, covered, Pass.Marks);
            if (particles is not null) Place(particles, t, w, o, covered, Pass.Aura);
            for (var i = 0; i < o.Length; i++)
                if (o[i].A == 0) o[i] = default;
            if (AddTick(frames, delays, o)) o = null;
        }
        return new Picture(w, h, bare.W, bare.H, frames, delays);
    }

    private enum Pass { Base, Accessory, Still, Marks, Aura }

    private const int CellSize = 8;                     // every layer is exported at 8 px a cell

    // A still's shadow is stored as black, half clear (big_head.py); any other half-clear pixel is light.
    private static bool IsShadow(Rgba32 p) => p is { R: 0, G: 0, B: 0, A: not 0 and not 255 };

    private static Frames Iced(Frames still, PlynlingMotion ice) =>
        still with { Ticks = still.Ticks.Select(t => Array.ConvertAll(t, p => p.A == 0 || IsShadow(p) ? p : ice.Iced(p))).ToList() };

    // Lays the layer's tick `t` (a still: its one frame) at its foot on the canvas `o` (`w` wide), `down` px lower.
    private static void Place(Frames layer, int t, int w, Rgba32[] o, bool[]? covered, Pass pass, int down = 0)
    {
        var px = layer.Ticks[layer.Ticks.Count == 1 ? 0 : t];
        int h = o.Length / w, ox = (w - layer.W) / 2, oy = h - layer.H + down;
        for (var y = Math.Max(0, -oy); y < layer.H && y + oy < h; y++)
        {
            var row = (y + oy) * w + ox;
            if (pass == Pass.Base)
            {
                px.AsSpan(y * layer.W, layer.W).CopyTo(o.AsSpan(row, layer.W));
                continue;
            }
            for (var x = 0; x < layer.W; x++)
            {
                var s = px[y * layer.W + x];
                if (s.A == 0) continue;
                var i = row + x;
                switch (pass)
                {
                    case Pass.Accessory:
                        o[i] = s;
                        if (covered is not null) covered[i] = true;
                        break;
                    // Its half-clear pixels are a shadow, on the Plynling and never on the place, or light, the other way round.
                    case Pass.Still:
                        if (s.A == 255) o[i] = s;
                        else if (IsShadow(s) ? o[i].A == 255 : o[i].A < ShadowAlpha) o[i] = Over(s, o[i]);
                        else break;
                        if (covered is not null) covered[i] = true;
                        break;
                    // Elsewhere the base already carries the mark: repaint only what an accessory covered.
                    case Pass.Marks:
                        if (covered![i]) o[i] = Over(s, o[i]);
                        break;
                    // Each pixel is visited once, so o[i].A is still the picture's own alpha under the aura.
                    case Pass.Aura:
                        if (o[i].A < ShadowAlpha) o[i] = s;
                        break;
                }
            }
        }
    }

    // Source over destination, straight alpha.
    private static Rgba32 Over(Rgba32 s, Rgba32 d)
    {
        if (s.A == 255 || d.A == 0) return s;
        float sa = s.A / 255f, da = d.A / 255f, oa = sa + da * (1 - sa);
        if (oa <= 0) return default;
        byte C(byte sc, byte dc) => (byte)Math.Round((sc * sa + dc * da * (1 - sa)) / oa);
        return new Rgba32(C(s.R, d.R), C(s.G, d.G), C(s.B, d.B), (byte)Math.Round(oa * 255));
    }

    // A loop as one pixel array per tick (a still keeps its single frame). Ticks of one frame share an array.
    private sealed record Frames(int W, int H, List<Rgba32[]> Ticks);

    private static Frames Load(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"no layer {Path.GetRelativePath(AssetsRoot, path)}", path);
        using var img = Image.Load<Rgba32>(path);
        var ticks = new List<Rgba32[]>();
        for (var f = 0; f < img.Frames.Count; f++)
        {
            var delay = (int)img.Frames[f].Metadata.GetWebpMetadata().FrameDelay;
            if (delay % Tick != 0) throw new InvalidDataException($"{Path.GetFileName(path)}: frame delay {delay} ms is not a multiple of {Tick}");
            var px = new Rgba32[img.Width * img.Height];
            img.Frames[f].CopyPixelDataTo(px);
            if (img.Frames.Count == 1) { ticks.Add(px); break; }
            for (var t = 0; t < Math.Max(1, delay / Tick); t++) ticks.Add(px);
        }
        return new Frames(img.Width, img.Height, ticks);
    }

    // The frames with their delays, lossless, looping forever.
    private static byte[] Encode(int w, int h, List<Rgba32[]> frames, List<int> delays)
    {
        using var image = Image.LoadPixelData<Rgba32>(frames[0], w, h);
        for (var f = 1; f < frames.Count; f++) image.Frames.AddFrame(frames[f]);
        for (var f = 0; f < frames.Count; f++)
        {
            var meta = image.Frames[f].Metadata.GetWebpMetadata();
            meta.FrameDelay = (uint)delays[f];
            meta.BlendMethod = WebpBlendMethod.Source;
            meta.DisposalMethod = WebpDisposalMethod.RestoreToBackground;
        }
        image.Metadata.GetWebpMetadata().RepeatCount = 0;
        using var ms = new MemoryStream();
        image.Save(ms, new WebpEncoder { FileFormat = WebpFileFormatType.Lossless, Method = WebpEncodingMethod.Level0, Quality = 100 });
        return ms.ToArray();
    }
}
