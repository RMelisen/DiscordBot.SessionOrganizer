using System.Text.Json;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using static PaintChecks;

// 94. The auras that fill the place on a card (tools/plynling-art/air.py, Assets/Plynlings/air): one loop per aura, and the
// light it puts on each place.
public static class AirChecks
{
    private static Action<string> _fail = _ => { };

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("air: " + what);
    }

    // A loop's canvas: one pixel for each of the place's cells.
    private const int W = 96, H = 44, Ticks = 16;

    public static void Run(Action<string> fail)
    {
        _fail = fail;
        EveryAuraHasItsAir();
        TheTableIsWhole();
        ItsOwnCardCarriesIt();
        ThePlaceAnswers();
        NothingInFront();
        NoLoopIsTodaysAura();
        NoTableIsItsOwnLight();
        AnUnknownPlaceIsLitLikeTheClearing();
        TheLanternLightsTheNight();
        NoAuraInIceOrSickness();
        OnlyOnTheCard();
    }

    private static string Folder => Path.Combine(PlynlingPainter.AssetsRoot, "air");

    private static void EveryAuraHasItsAir()
    {
        var wanted = CosmeticCatalog.InSlot(CosmeticSlot.Aura).Select(a => a.Key["cos.aura.".Length..]).ToHashSet();
        var files = Directory.Exists(Folder) ? Directory.GetFiles(Folder).Select(f => Path.GetFileName(f)).ToHashSet() : [];
        var missing = wanted.Where(a => !files.Contains(a + ".webp")).Order().ToList();
        var stray = files.Except(wanted.Select(a => a + ".webp").Append("lights.json")).Order().ToList();
        Expect(wanted.Count == 13, $"{wanted.Count} auras in the shop");
        Expect(missing.Count == 0, $"{missing.Count} aura(s) without their loop: {string.Join(", ", missing)}");
        Expect(stray.Count == 0, $"{stray.Count} file(s) nothing asks for: {string.Join(", ", stray)}");
        foreach (var aura in wanted.Except(missing))
        {
            var (w, h, ticks) = Decode(Path.Combine(Folder, aura + ".webp"));
            Expect(w == W && h == H && ticks.Count == Ticks, $"{aura} is {w}x{h} over {ticks.Count} ticks");
            Expect(ticks.Any(t => t.Any(p => p.A > 0)), $"{aura} is empty");
        }
    }

    // The auras that change the light (LIGHT in air.py).
    private static readonly string[] Lights = ["lucioles", "etoiles_filantes", "averse", "eclairs", "koi", "flocons", "feuilles", "coeurs"];

    private static void TheTableIsWhole()
    {
        var file = Path.Combine(Folder, "lights.json");
        if (!File.Exists(file)) { Expect(false, "no lights.json"); return; }
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var table = doc.RootElement.GetProperty("places").EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
        var places = Directory.GetFiles(Path.Combine(PlynlingPainter.AssetsRoot, "backdrop"), "*.webp").Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet();
        Expect(places.Count == 24 && places.SetEquals(table.Keys), $"{table.Count} place(s) in the table for {places.Count} drawn");
        foreach (var (place, entry) in table)
        {
            Expect(entry.GetProperty("lit").EnumerateArray().All(c => Rgba32.TryParseHex(c.GetString()!, out _) && c.GetString()!.Length == 6), $"{place}: a lit colour isn't rrggbb");
            var lights = entry.GetProperty("lights").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(n => n.GetInt32()).ToArray());
            Expect(lights.Keys.ToHashSet().SetEquals(Lights), $"{place} knows the light of {string.Join(", ", lights.Keys)}");
            Expect(lights.Values.All(m => m.Length == 3 && m.All(n => n is >= 0 and <= 256)), $"{place}: a light isn't three numbers from 0 to 256");
        }
    }

    // ---- on the card ------------------------------------------------------------------------

    // The wide picture, one cell, and the rows under a sprite's foot.
    private const int WideW = 768, WideH = 352, Cell = 8, Foot = 24;

    private static readonly WornAccessory Crown = new("cos.accessory.couronne", null), Cup = new("cos.accessory.cafe", "gauche"),
        Lantern = new("cos.accessory.lanterne", "ambree_gauche"), Balloon = new("cos.accessory.ballon", "rouge_droite");

    private static PlynlingLook Card(string shape, string? aura, string place = PlynlingPainter.DefaultBackdrop, params WornAccessory[] items) =>
        new(shape, "content", false, items.ElementAtOrDefault(0), items.ElementAtOrDefault(1), aura, items.ElementAtOrDefault(2), Backdrop: place);

    private static string Layer(string folder, string name) => Path.Combine(PlynlingPainter.AssetsRoot, folder, name + ".webp");

    // One place's colours that stay lit and what a light multiplies the others by, read apart from the painter.
    private static (HashSet<Rgba32> Lit, int[]? By) Light(string place, string aura)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, "lights.json")));
        var entry = doc.RootElement.GetProperty("places").GetProperty(place);
        return (entry.GetProperty("lit").EnumerateArray().Select(c => Rgba32.ParseHex(c.GetString()!)).ToHashSet(),
            entry.GetProperty("lights").TryGetProperty(aura, out var by) ? by.EnumerateArray().Select(n => n.GetInt32()).ToArray() : null);
    }

    // Source over an opaque destination, rounded as the painter does.
    private static Rgba32 Over(Rgba32 s, Rgba32 d)
    {
        if (s.A is 0) return d;
        var a = s.A / 255f;
        byte C(byte from, byte to) => (byte)Math.Round(from * a + to * (1 - a));
        return s.A == 255 ? s : new Rgba32(C(s.R, d.R), C(s.G, d.G), C(s.B, d.B));
    }

    private static bool Near(Rgba32 a, Rgba32 b) => Math.Abs(a.R - b.R) <= 1 && Math.Abs(a.G - b.G) <= 1 && Math.Abs(a.B - b.B) <= 1;

    /// <summary>What stands behind a Plynling: the place's own file in the aura's light (its own without `lights`), then the aura's.</summary>
    private static List<Rgba32[]> Behind(string place, string aura, bool lights = true)
    {
        var bare = Decode(Layer("backdrop", place)).Ticks;
        var loop = Decode(Path.Combine(Folder, aura + ".webp")).Ticks;
        var (lit, by) = Light(place, aura);
        return Enumerable.Range(0, Ticks).Select(t => Enumerable.Range(0, WideW * WideH).Select(i =>
        {
            var c = At(bare, t)[i];
            if (lights && by is not null && !lit.Contains(c)) c = new Rgba32((byte)(c.R * by[0] >> 8), (byte)(c.G * by[1] >> 8), (byte)(c.B * by[2] >> 8));
            return Over(At(loop, t)[i / WideW / Cell * W + i % WideW / Cell], c);
        }).ToArray()).ToList();
    }

    /// <summary>How many pixels of a card, where its Plynling's own picture is empty, aren't what should be behind it.</summary>
    private static int Off(PlynlingLook look, List<Rgba32[]> behind)
    {
        if (PlynlingPainter.Draw(look) is not { } wideBytes || PlynlingPainter.Draw(look with { Backdrop = null, Aura = null }) is not { } smallBytes) return -1;
        var wide = Decode(wideBytes).Ticks;
        var (w, h, small) = Decode(smallBytes);
        int ox = (WideW - w) / 2, oy = WideH - Foot - h, off = 0;
        for (var t = 0; t < Ticks; t++)
        for (var i = 0; i < WideW * WideH; i++)
        {
            int x = i % WideW - ox, y = i / WideW - oy;
            if (x >= 0 && x < w && y >= 0 && y < h && At(small, t)[y * w + x].A != 0) continue;
            if (!Near(At(wide, t)[i], behind[t][i])) off++;
        }
        return off;
    }

    // Rebuilt from the files: the place in the aura's light, its lamps left lit, then the aura's own cells.
    private static void ThePlaceAnswers()
    {
        foreach (var look in new[] { Card("cepe", "lucioles", "foret"), Card("amanite_baby", "averse", "jardin_bambou"), Card("rose", "bulles", "plage") })
            Expect(Off(look, Behind(look.Backdrop!, look.Aura!)) is var off && off == 0, $"{look.FileName}: {off} px aren't the place's in its aura's light");
        var (lit, _) = Light("jardin_bambou", "averse");
        var bare = Decode(Layer("backdrop", "jardin_bambou")).Ticks[0];
        var rain = Decode(Path.Combine(Folder, "averse.webp")).Ticks[0];
        var lamp = Enumerable.Range(0, WideW * WideH).Where(i => lit.Contains(bare[i]) && rain[i / WideW / Cell * W + i % WideW / Cell].A == 0).ToList();
        Expect(lamp.Count > 200 && PlynlingPainter.Draw(Card("amanite_baby", "averse", "jardin_bambou")) is { } bytes
               && Decode(bytes).Ticks[0] is var shown && lamp.All(i => shown[i] == bare[i]), $"the stone lantern doesn't stay lit ({lamp.Count} px)");
    }

    // The Plynling and all it wears are the same with the aura and without, but for what is half clear (its shadow, a light).
    private static void NothingInFront()
    {
        var dressed = new[] { Crown, Cup, Balloon };
        foreach (var look in new[] { Card("cepe", "averse", "prairie", dressed), Card("coprin_baby", "petales", "royal", dressed), Card("russule", "lucioles", "ciel") })
        {
            if (PlynlingPainter.Draw(look) is not { } with || PlynlingPainter.Draw(look with { Aura = null }) is not { } without) { Expect(false, $"{look.FileName} doesn't draw"); continue; }
            var (on, off, bare) = (Decode(with).Ticks, Decode(without).Ticks, Decode(Layer("backdrop", look.Backdrop!)).Ticks);
            int body = 0, touched = 0;
            // What stands there: not the place's colour without the aura, so either the Plynling or half-clear light. Only the solid part must not move.
            for (var t = 0; t < Ticks; t++)
            for (var i = 0; i < WideW * WideH; i++)
            {
                if (At(off, t)[i] == At(bare, t)[i] || !Solid(look, t, i)) continue;
                body++;
                if (At(on, t)[i] != At(off, t)[i]) touched++;
            }
            Expect(body > 100_000 && touched == 0, $"{look.FileName}: its aura changes {touched} of the Plynling's {body} px");
        }
    }

    // A pixel of the sprite or of a big still that hides what is behind it, read from their files.
    private static bool Solid(PlynlingLook look, int t, int i)
    {
        if (_solid.Look != look)
        {
            var solid = Enumerable.Range(0, Ticks).Select(_ => new bool[WideW * WideH]).ToList();
            var body = Decode(Layer("base", $"{look.Shape}_{look.Face}")).Ticks;
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(PlynlingPainter.AssetsRoot, "big", "motion.json")));
            var face = doc.RootElement.GetProperty("faces").GetProperty($"{look.Shape}_{look.Face}");
            var stills = look.Items.Select(item => (Decode(Layer("big", $"{look.Shape}_{item.Key["cos.accessory.".Length..]}{(item.Style is null ? "" : "_" + item.Style)}")),
                face.GetProperty(AccessoryFit.Category(item.Key) == AccessoryCategory.Hat ? "hat" : "held").EnumerateArray().Select(n => n.GetInt32()).ToArray())).ToList();
            void Mark(int tick, int w, int h, Rgba32[] px, int down)
            {
                int ox = (WideW - w) / 2, oy = WideH - Foot - h + down;
                for (var p = 0; p < px.Length; p++)
                    if (px[p].A == 255 && p / w + oy is >= 0 and < WideH) solid[tick][(p / w + oy) * WideW + p % w + ox] = true;
            }
            for (var tick = 0; tick < Ticks; tick++)
            {
                Mark(tick, 256, 256, At(body, tick), 0);
                foreach (var ((w, h, ticks), rows) in stills) Mark(tick, w, h, ticks[0], rows[tick] * Cell);
            }
            _solid = (look, solid);
        }
        return _solid.Ticks[t][i];
    }

    private static (PlynlingLook? Look, List<bool[]> Ticks) _solid = (null, []);

    /// <summary>
    /// Draws a bare Cèpe with fireflies from a folder of its own, where `change` breaks what it likes: the picture, and what the painter
    /// said, but for how long a slow draw took (a busy machine).
    /// </summary>
    private static (byte[]? Drawn, List<string> Said) Without(string place, Action<string> change)
    {
        var (root, log) = (PlynlingPainter.AssetsRoot, PlynlingPainter.Log);
        var bare = Directory.CreateTempSubdirectory("air").FullName;
        try
        {
            foreach (var (from, to) in new[] { ("base/cepe_content.webp", "base/cepe_content.webp"), ("aura/cepe_content_lucioles.webp", "aura/cepe_content_lucioles.webp"),
                                               ("backdrop/foret.webp", $"backdrop/{place}.webp"), ("air/lucioles.webp", "air/lucioles.webp"), ("air/lights.json", "air/lights.json") })
            {
                Directory.CreateDirectory(Path.Combine(bare, Path.GetDirectoryName(to)!));
                File.Copy(Path.Combine(root, from), Path.Combine(bare, to));
            }
            var table = Path.Combine(bare, "air", "lights.json");
            File.WriteAllText(table, File.ReadAllText(table).Replace("\"foret\"", $"\"{place}\""));         // the painter's cache knows the forest: a name of its own each time
            change(bare);
            var said = new List<string>();
            (PlynlingPainter.AssetsRoot, PlynlingPainter.Log) = (bare, s => { if (!s.Contains("] drew ")) said.Add(s); });
            return (PlynlingPainter.Draw(Card("cepe", "lucioles", place)), said);
        }
        finally
        {
            (PlynlingPainter.AssetsRoot, PlynlingPainter.Log) = (root, log);
            Directory.Delete(bare, true);
        }
    }

    // A build without an aura's loop, or with one that can't be used: today's aura round the body, on the place as it is.
    private static void NoLoopIsTodaysAura()
    {
        var small = Decode(PlynlingPainter.Compose(Layer("base", "cepe_content"), [], null, Layer("aura", "cepe_content_lucioles"))).Ticks;
        var forest = Decode(Layer("backdrop", "foret")).Ticks;
        void OtherLoop(string root, int w, int ticks)
        {
            using var img = new SixLabors.ImageSharp.Image<Rgba32>(w, H);
            for (var t = 1; t < ticks; t++)
            {
                using var next = new SixLabors.ImageSharp.Image<Rgba32>(w, H, new Rgba32((byte)t, 200, 90));
                img.Frames.AddFrame(next.Frames.RootFrame);
            }
            foreach (var f in img.Frames) f.Metadata.GetWebpMetadata().FrameDelay = 125;
            using var file = File.Create(Path.Combine(root, "air", "lucioles.webp"));
            img.Save(file, new SixLabors.ImageSharp.Formats.Webp.WebpEncoder { FileFormat = SixLabors.ImageSharp.Formats.Webp.WebpFileFormatType.Lossless });
        }
        foreach (var (place, change) in new (string, Action<string>)[]
                 {
                     ("sansair", r => File.Delete(Path.Combine(r, "air", "lucioles.webp"))), ("airabime", r => File.WriteAllText(Path.Combine(r, "air", "lucioles.webp"), "RIFF")),
                     ("airetroit", r => OtherLoop(r, 64, Ticks)), ("aircourt", r => OtherLoop(r, W, 5)),
                 })
        {
            var (drawn, said) = Without(place, change);
            if (drawn is null) { Expect(false, $"{place}: no card at all: {string.Join(" | ", said)}"); continue; }
            var (w, h, wide) = Decode(drawn);
            var off = 0;
            for (var t = 0; t < Ticks; t++)
            for (var i = 0; i < WideW * WideH; i++)
            {
                int x = i % WideW - (WideW - 256) / 2, y = i / WideW - (WideH - Foot - 256);
                var s = x is >= 0 and < 256 && y is >= 0 and < 256 ? At(small, t)[y * 256 + x] : default;
                if (s.A is 0 or 255 && At(wide, t)[i] != (s.A == 0 ? At(forest, t)[i] : s)) off++;
            }
            Expect(w == WideW && h == WideH && off == 0, $"{place}: {off} px aren't today's aura in the place's own light");
            Expect(said.Count(s => s.Contains("fills its place")) == (place == "sansair" ? 0 : 1) && !said.Any(s => s.Contains("could not")), $"{place}: said {string.Join(" | ", said)}");
        }
    }

    // A table missing, cut short or partly wrong: the aura still fills the place, in the place's own light, and it is said once.
    private static void NoTableIsItsOwnLight()
    {
        var behind = Behind("foret", "lucioles", lights: false);
        foreach (var (place, change) in new (string, Func<string, string?>)[]
                 {
                     ("sanslumieres", _ => null), ("lumierescoupees", t => t[..(t.Length / 2)]), ("sanslieux", _ => """{"places": {}}"""), ("lieunul", t => t.Replace("\"royal\": {\"lit\"", "\"royal\": null, \"royal2\": {\"lit\"")),
                     ("deuxnombres", t => new System.Text.RegularExpressions.Regex(@"\[(\d+), (\d+), (\d+)\]").Replace(t, "[$1, $2]", 1)),
                     ("tropclair", t => new System.Text.RegularExpressions.Regex(@"\[(\d+), (\d+), (\d+)\]").Replace(t, "[$1, 300, $3]", 1)),
                     ("maucouleur", t => t.Replace("fffde2", "jaune!")),
                 })
        {
            var (drawn, said) = Without(place, root =>
            {
                var file = Path.Combine(root, "air", "lights.json");
                var was = File.ReadAllText(file);
                if (change(was) is { } now) File.WriteAllText(file, now);
                else File.Delete(file);
                Expect(!File.Exists(file) || File.ReadAllText(file) != was, $"{place}: the table wasn't changed");
            });
            if (drawn is null) { Expect(false, $"{place}: no card at all: {string.Join(" | ", said)}"); continue; }
            var wide = Decode(drawn).Ticks;
            var body = Decode(Layer("base", "cepe_content")).Ticks;
            var off = 0;
            for (var t = 0; t < Ticks; t++)
            for (var i = 0; i < WideW * WideH; i++)
            {
                int x = i % WideW - (WideW - 256) / 2, y = i / WideW - (WideH - Foot - 256);
                if (x is >= 0 and < 256 && y is >= 0 and < 256 && At(body, t)[y * 256 + x].A != 0) continue;
                if (!Near(At(wide, t)[i], behind[t][i])) off++;
            }
            Expect(off == 0, $"{place}: {off} px aren't the aura in the place's own light");
            Expect(said.Count(s => s.Contains("no aura changes the light")) == 1 && said.Count == 1, $"{place}: said {string.Join(" | ", said)}");
        }
    }

    // A thème whose place has no file stands in the clearing: in the clearing's light.
    private static void AnUnknownPlaceIsLitLikeTheClearing()
    {
        Expect(PlynlingPainter.Draw(Card("cepe", "lucioles", "nullepart")) is { } there && PlynlingPainter.Draw(Card("cepe", "lucioles")) is { } here && there.AsSpan().SequenceEqual(here),
            "a place that isn't drawn isn't the clearing at night");
        Expect(Off(Card("cepe", "lucioles", "nullepart"), Behind(PlynlingPainter.DefaultBackdrop, "lucioles")) == 0, "the clearing isn't in the night's light");
    }

    // At night a lantern in hand lights the place round it, never its Plynling.
    private static void TheLanternLightsTheNight()
    {
        if (PlynlingPainter.Draw(Card("cepe", "lucioles", "foret", Lantern)) is not { } lit || PlynlingPainter.Draw(Card("cepe", "lucioles", "foret")) is not { } dark)
        {
            Expect(false, "a Cèpe with a lantern and fireflies doesn't draw");
            return;
        }
        var (on, off, body) = (Decode(lit).Ticks, Decode(dark).Ticks, Decode(Layer("base", "cepe_content")).Ticks);
        var still = Decode(Layer("big", "cepe_lanterne_ambree_gauche"));
        int around = 0, onBody = 0;
        for (var t = 0; t < Ticks; t++)
        for (var i = 0; i < WideW * WideH; i++)
        {
            var (a, b) = (At(on, t)[i], At(off, t)[i]);
            if (a == b) continue;
            int x = i % WideW - (WideW - 256) / 2, y = i / WideW - (WideH - Foot - 256);
            if (x is >= 0 and < 256 && y is >= 0 and < 256 && At(body, t)[y * 256 + x].A == 255)
            {
                if (!Solid(Card("cepe", "lucioles", "foret", Lantern) with { First = Lantern }, t, i)) onBody++;
            }
            else if (a.R + a.G + a.B > b.R + b.G + b.B) around++;
        }
        Expect(around > 50_000, $"at night the lantern lights only {around} px round it");
        Expect(onBody == 0, $"at night the lantern lights {onBody} px of the Plynling");
        Expect(still.Ticks.Count == 1, "the lantern isn't a still");
    }

    // From the row to the card: the aura it wears or tries on is in the picture's name, so in the picture; not while it is
    // frozen or sick, nor on its grave.
    private static void ItsOwnCardCarriesIt()
    {
        var now = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
        Plynling Wearing(string? aura, Action<Plynling>? change = null)
        {
            var p = AccessoryArtChecks.Shaped(PlynlingSpecies.Amanite, baby: false, dirty: false, now);
            (p.AuraKey, p.ThemeKey) = (aura, "cos.theme.foret");
            change?.Invoke(p);
            return p;
        }
        string Card(Plynling p) => string.Join(" ", AccessoryArtChecks.Media(PlynlingCards.BuildCard(p, now, null).Components));
        string TryOn(Plynling p, string picked) => string.Join(" ", AccessoryArtChecks.Media(CosmeticCards.Build(
            new CosmeticView(CosmeticTab.Craft, CosmeticSlot.Aura, picked), new CosmeticScreenData(p, new Dictionary<string, int>(), 0), now, null).Components));
        void Shows(string shown, string pattern, string what) =>
            Expect(System.Text.RegularExpressions.Regex.IsMatch(shown, pattern), $"{what} shows {shown}");

        const string Without = @"^attachment://pl__amanite__[a-z]+__bg-foret\.webp$";
        Shows(Card(Wearing("cos.aura.bulles")), @"^attachment://pl__amanite__[a-z]+__bg-foret__aura-bulles\.webp$", "the card of one with bubbles");
        Shows(Card(Wearing(null)), Without, "the card of one without an aura");
        Shows(Card(Wearing("cos.aura.bulles", p => PlynlingLife.Freeze(p, now, byStaff: true))), Without, "the card of a frozen one with bubbles");
        Shows(Card(Wearing("cos.aura.bulles", p => p.SickSince = now.AddDays(-1))), Without, "the card of a sick one with bubbles");
        Shows(Card(Wearing("cos.aura.bulles", p => p.DiedAt = now)), @"^attachment://pl__memorial_amanite_\d__tomb__bg-foret\.webp$", "the grave of one with bubbles");
        Shows(TryOn(Wearing("cos.aura.bulles"), "cos.aura.petales"), @"^attachment://pl__amanite__[a-z]+__bg-foret__aura-petales\.webp$", "petals tried on over bubbles");
    }

    // Frozen or sick, it has no aura (ItsOwnCardCarriesIt): its card is the place in its own light. A dead one's and nobody's too.
    private static void NoAuraInIceOrSickness()
    {
        foreach (var look in new[] { Card("rose", null, "desert") with { Face = "frozen" }, Card("cepe", null, "foret") with { Face = "sick" } })
        {
            var bare = Decode(Layer("backdrop", look.Backdrop!)).Ticks;
            Expect(Off(look, Enumerable.Range(0, Ticks).Select(t => At(bare, t)).ToList()) is var off && off == 0, $"{look.FileName}: {off} px aren't the place's own");
        }
    }

    // Without a place, and on a visit, today's aura round the body, the tall one for an adult in a hat: what Compose gives, to the pixel.
    private static void OnlyOnTheCard()
    {
        var look = Card("cepe", "averse", items: [Crown]) with { Backdrop = null };
        var small = Decode(PlynlingPainter.Compose(Layer("base", "cepe_content"), [Layer("acc", "cepe_content_couronne")], null, Layer("aura", "cepe_content_averse_tall"))).Ticks;
        Expect(PlynlingPainter.Draw(look) is { } bytes && Decode(bytes).Ticks is var ticks && ticks.Count == small.Count && ticks.Zip(small).All(p => p.First.AsSpan().SequenceEqual(p.Second)),
            "a picture without a place lost today's aura");
        static List<uint> Colours(Rgba32[] tick) => tick.Where(p => p.A != 0).Select(p => p.PackedValue).Order().ToList();
        Expect(PlynlingPainter.Draw(look with { Visit = true }) is { } visit && Decode(visit).Ticks is var seen && seen.Count == small.Count
               && seen.Zip(small).All(p => Colours(p.First).SequenceEqual(Colours(p.Second))), "a visit picture lost today's aura");
    }
}
