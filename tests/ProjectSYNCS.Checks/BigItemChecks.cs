using System.Text.Json;
using ProjectSYNCS.Helpers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using static PaintChecks;

// 93. The bigger hats, held items and cap items of a card (tools/plynling-art/big.py, Assets/Plynlings/big): each one the bot can
// ask for is drawn for every shape, as a still the painter moves with the body, and nothing else is.
public static class BigItemChecks
{
    private static Action<string> _fail = _ => { };

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("big item: " + what);
    }

    // The stills' canvas in pixels (CANVAS in big.py, 56x41 cells).
    private const int W = 448, H = 328;

    public static void Run(Action<string> fail)
    {
        _fail = fail;
        EveryBigItemIsDrawn();
        TheTableIsWhole();
        ItMovesWithTheBody();
        OnlyOnTheCard();
        NoStillIsTheSmallOne();
        LightStaysOffTheBody();
        AShadowFallsOnTheCap();
        MarksShowOverIt();
        MittensHoldIt();
        EverythingAtOnce();
        TwoOnACapBothShow();
        TheAuraFitsTheHat();
    }

    private static string Folder => Path.Combine(PlynlingPainter.AssetsRoot, "big");

    private static IEnumerable<string> Shapes() =>
        PlynlingArt.StagedSpecies.SelectMany(s => new[] { PlynlingArt.Key(s), PlynlingArt.Key(s) + "_baby" });

    // The hats, what is held and what is on the cap, but the sugegasa: its small drawing is already cut to each cap.
    private static IEnumerable<(string Key, string? Style)> Looks() =>
        from c in CosmeticCatalog.All
        where c.Slot == CosmeticSlot.Accessory && c.Key != "cos.accessory.sugegasa"
              && AccessoryFit.Category(c.Key) is AccessoryCategory.Hat or AccessoryCategory.Held or AccessoryCategory.Head
        from style in AccessoryArtChecks.StylesOf(c.Key)
        select (c.Key, style);

    private static string StillOf(string shape, string key, string? style) =>
        $"{shape}_{key["cos.accessory.".Length..]}{(style is null ? "" : "_" + style)}";

    private static void EveryBigItemIsDrawn()
    {
        var wanted = (from shape in Shapes() from look in Looks() select StillOf(shape, look.Key, look.Style)).ToHashSet();
        var drawn = Directory.Exists(Folder)
            ? Directory.GetFiles(Folder, "*.webp").Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet()
            : new HashSet<string>();
        var missing = wanted.Except(drawn).OrderBy(n => n).ToList();
        var stray = drawn.Except(wanted).OrderBy(n => n).ToList();
        Expect(wanted.Count == 107 * 14, $"{wanted.Count} big stills wanted");
        Expect(missing.Count == 0, $"{missing.Count} big still(s) missing, e.g. {string.Join(", ", missing.Take(3))}");
        Expect(stray.Count == 0, $"{stray.Count} still(s) nothing asks for, e.g. {string.Join(", ", stray.Take(3))}");
        Expect(File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", "Plynlings", "big", "motion.json")), "motion.json isn't copied into the build");
        var odd = drawn.AsParallel().Where(n => Image.Identify(Path.Combine(Folder, n + ".webp")) is var i
                                                && (i.Width != W || i.Height != H || i.FrameMetadataCollection.Count > 1)).Order().ToList();
        Expect(odd.Count == 0, $"{odd.Count} still(s) aren't one {W}x{H} picture, e.g. {string.Join(", ", odd.Take(3))}");
    }

    // The faces a card shows (STATES in big.py).
    private static readonly string[] Faces = ["happy", "content", "sad", "hungry", "starving", "frozen", "sleeping", "sick"];

    // Every shape and face has its two rows, one step a tick, none further than a body ever moves.
    private static void TheTableIsWhole()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, "motion.json")));
        var table = doc.RootElement.GetProperty("faces");
        var wanted = (from shape in Shapes() from face in Faces select $"{shape}_{face}").ToHashSet();
        var stray = table.EnumerateObject().Select(p => p.Name).Except(wanted).ToList();
        Expect(wanted.Count == 112 && stray.Count == 0, $"{wanted.Count} faces wanted, and {stray.Count} the table alone knows");
        foreach (var name in wanted)
        foreach (var row in new[] { "held", "hat" })
            Expect(table.TryGetProperty(name, out var face) && face.TryGetProperty(row, out var steps) && steps.ValueKind == JsonValueKind.Array
                   && steps.GetArrayLength() == 16 && steps.EnumerateArray().All(e => e.TryGetInt32(out var n) && n is >= -6 and <= 6),
                $"motion.json: {name} has no whole \"{row}\" row");
    }

    // ---- on the card ------------------------------------------------------------------------

    // The wide picture, where a sprite's 256 px layer and a still sit on it, and one cell.
    private const int WideW = 768, WideH = 352, SpriteX = 256, SpriteY = 72, StillX = 160, Cell = 8;

    private static readonly WornAccessory Crown = new("cos.accessory.couronne", null), Cup = new("cos.accessory.cafe", "gauche"),
        Lantern = new("cos.accessory.lanterne", "ambree_gauche"), TopHat = new("cos.accessory.haut_de_forme", "rouge"),
        Katana = new("cos.accessory.katana", "gauche"), Balloon = new("cos.accessory.ballon", "rouge_droite"),
        Bow = new("cos.accessory.noeud", "rose_gauche"), Flower = new("cos.accessory.fleur", "blanche_droite"),
        Pin = new("cos.accessory.kanzashi", "sakura_droite");

    private static PlynlingLook Card(string shape, string face, params WornAccessory[] items) =>
        new(shape, face, false, items.ElementAtOrDefault(0), items.ElementAtOrDefault(1), null, items.ElementAtOrDefault(2), Backdrop: "clairiere");

    private static Rgba32[] Still(string shape, WornAccessory item) => Decode(Path.Combine(Folder, StillOf(shape, item.Key, item.Style) + ".webp")).Ticks[0];

    // How many rows lower a face carries what is on its head or in its hand, tick by tick (motion.json read apart from the painter).
    private static int[] Rows(string shape, string face, WornAccessory item)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, "motion.json")));
        return doc.RootElement.GetProperty("faces").GetProperty($"{shape}_{face}")
            .GetProperty(AccessoryFit.Category(item.Key) == AccessoryCategory.Held ? "held" : "hat").EnumerateArray().Select(e => e.GetInt32()).ToArray();
    }

    // The ice's tint (accessories.py: 45 % of the way to 176, 226, 255), rounded as common.lerp does.
    private static Rgba32 Iced(Rgba32 c)
    {
        static byte Mix(byte from, int to) => (byte)(int)(from + (to - from) * 0.45);
        return new Rgba32(Mix(c.R, 176), Mix(c.G, 226), Mix(c.B, 255), c.A);
    }

    /// <summary>The part of a still's solid pixels a card shows where its face's motion puts them, all ticks together.</summary>
    private static double Shown(PlynlingLook look, WornAccessory item)
    {
        if (PlynlingPainter.Draw(look) is not { } bytes) return 0;
        var wide = Decode(bytes).Ticks;
        var still = Still(look.Shape, item);
        var rows = Rows(look.Shape, look.Face, item);
        long there = 0, all = 0;
        for (var t = 0; t < rows.Length; t++)
        for (var y = 0; y < H; y++)
        for (var x = 0; x < W; x++)
        {
            var s = still[y * W + x];
            if (s.A != 255) continue;
            all++;
            var at = y + rows[t] * Cell;
            if (at is >= 0 and < WideH && At(wide, t)[at * WideW + StillX + x] == (look.Face == "frozen" ? Iced(s) : s)) there++;
        }
        return (double)there / all;
    }

    private static void ItMovesWithTheBody()
    {
        foreach (var (look, item) in new[]
                 {
                     (Card("amanite", "content", Crown), Crown), (Card("amanite", "happy", Crown), Crown), (Card("cepe", "starving", Crown), Crown),
                     (Card("coprin_baby", "sleeping", TopHat), TopHat), (Card("cepe", "content", Cup), Cup), (Card("dore_baby", "happy", Lantern), Lantern),
                     (Card("mystique", "content", Balloon), Balloon),       // happy, the heart lies over it
                     (Card("cepe", "starving", Bow), Bow), (Card("coprin", "sick", Bow), Bow), (Card("dore", "content", Pin), Pin),
                     (Card("russule_baby", "happy", Pin with { Style = "sakura_gauche" }), Pin with { Style = "sakura_gauche" }),
                 })
            Expect(Shown(look, item) > 0.995, $"{look.FileName} shows {Shown(look, item):P1} of its big {item.Key}");
        // On ice, the frost star lies over a part of them.
        foreach (var item in new[] { Crown, Cup, Bow })
            Expect(Shown(Card("cepe", "frozen", item), item) > 0.9, $"on ice, {item.Key} shows {Shown(Card("cepe", "frozen", item), item):P1} of itself, tinted");
        Expect(Rows("cepe", "starving", Crown)[0] == Rows("cepe", "starving", Cup)[0] + 1, "a starving cap doesn't take its hat down");
    }

    private static bool SameTicks(List<Rgba32[]> a, List<Rgba32[]> b) => a.Count == b.Count && a.Zip(b).All(p => p.First.AsSpan().SequenceEqual(p.Second));

    // Without a place, and on a visit, the small drawings: what Compose gives from acc/, to the pixel.
    private static void OnlyOnTheCard()
    {
        SmallWithoutAPlace(Card("cepe", "content", Crown, Lantern), "couronne", "lanterne_ambree_gauche");
        SmallWithoutAPlace(Card("cepe", "content", Bow, Flower), "fleur_blanche_droite", "noeud_rose_gauche");
    }

    private static void SmallWithoutAPlace(PlynlingLook look, params string[] layers)
    {
        string Layer(string folder, string name) => Path.Combine(PlynlingPainter.AssetsRoot, folder, name + ".webp");
        look = look with { Backdrop = null };
        var small = Decode(PlynlingPainter.Compose(Layer("base", "cepe_content"), layers.Select(l => Layer("acc", "cepe_content_" + l)).ToArray(), null, null)).Ticks;
        Expect(PlynlingPainter.Draw(look) is { } bytes && SameTicks(Decode(bytes).Ticks, small), $"{look.FileName}: a picture without a place changed");
        static List<uint> Colours(Rgba32[] tick) => tick.Where(p => p.A != 0).Select(p => p.PackedValue).Order().ToList();
        Expect(PlynlingPainter.Draw(look with { Visit = true }) is { } visit && Decode(visit).Ticks is var ticks && ticks.Count == small.Count
               && ticks.Zip(small).All(p => Colours(p.First).SequenceEqual(Colours(p.Second))), $"{look.FileName}: a visit picture changed");
    }

    // The small picture laid on a place: its solid pixels are all there.
    private static bool IsSmallOn(byte[]? wideBytes, byte[]? smallBytes)
    {
        if (wideBytes is null || smallBytes is null) return false;
        var wide = Decode(wideBytes).Ticks;
        var (w, h, small) = Decode(smallBytes);
        int ox = (WideW - w) / 2, oy = SpriteY + 256 - h;
        for (var t = 0; t < wide.Count; t++)
        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
            if (At(small, t)[y * w + x] is { A: 255 } s && wide[t][(y + oy) * WideW + ox + x] != s) return false;
        return true;
    }

    // An item without a still, or a build whose table is missing or broken: the small one, and the card still goes out.
    private static void NoStillIsTheSmallOne()
    {
        var straw = Card("cepe", "content", new WornAccessory("cos.accessory.sugegasa", null));
        Expect(IsSmallOn(PlynlingPainter.Draw(straw), PlynlingPainter.Draw(straw with { Backdrop = null })), "a sugegasa on the card isn't its small drawing");

        var small = PlynlingPainter.Draw(Card("amanite", "content", Crown) with { Backdrop = null });
        const string head = """{"tint": [176, 226, 255], "share": 0.45""";
        const string row = "[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0]";
        foreach (var (place, table) in new (string, string?)[]
                 {
                     ("sanstable", null), ("tablecoupee", head), ("sansfaces", head + "}"), ("facenulle", head + """, "faces": {"amanite_content": null}}"""),
                     ("sanschapeau", $$"""{{head}}, "faces": {"amanite_content": {"held": {{row}} } } }"""),
                     ("tropcourte", $$"""{{head}}, "faces": {"amanite_content": {"held": {{row}} , "hat": [0, 0]} } }"""),
                     ("sansteinte", $$"""{"share": 0.45, "faces": {"amanite_content": {"held": {{row}} , "hat": {{row}} } } }"""),
                 })
            Without(place, table, small);
    }

    // The crowned Amanite drawn from a folder of its own, with this table; the painter's cache knows the clearing's, so the place has a name of its own.
    private static void Without(string place, string? table, byte[]? small)
    {
        var (root, log) = (PlynlingPainter.AssetsRoot, PlynlingPainter.Log);
        var bare = Directory.CreateTempSubdirectory("big-items").FullName;
        try
        {
            foreach (var (from, to) in new[] { ("base/amanite_content", "base/amanite_content"), ("acc/amanite_content_couronne", "acc/amanite_content_couronne"),
                                               ("big/amanite_couronne", "big/amanite_couronne"), ("backdrop/clairiere", "backdrop/" + place) })
            {
                Directory.CreateDirectory(Path.Combine(bare, Path.GetDirectoryName(to)!));
                File.Copy(Path.Combine(root, from + ".webp"), Path.Combine(bare, to + ".webp"));
            }
            if (table is not null) File.WriteAllText(Path.Combine(bare, "big", "motion.json"), table);
            var logged = new List<string>();
            (PlynlingPainter.AssetsRoot, PlynlingPainter.Log) = (bare, logged.Add);
            Expect(IsSmallOn(PlynlingPainter.Draw(Card("amanite", "content", Crown) with { Backdrop = place }), small), $"{place}: a crowned card isn't the small crown");
            Expect(logged.Count(l => l.Contains("no big hats")) == 1 && logged.Count(l => l.Contains("could not")) == 0,
                $"{place}: a table that can't be used is said as {string.Join(" | ", logged)}");
        }
        finally
        {
            (PlynlingPainter.AssetsRoot, PlynlingPainter.Log) = (root, log);
            Directory.Delete(bare, true);
        }
    }

    // The lantern lights the place around it, never the Plynling.
    private static void LightStaysOffTheBody()
    {
        if (PlynlingPainter.Draw(Card("cepe", "content", Lantern)) is not { } litBytes || PlynlingPainter.Draw(Card("cepe", "content")) is not { } bareBytes)
        {
            Expect(false, "a Cèpe with a lantern doesn't draw");
            return;
        }
        var (lit, bare) = (Decode(litBytes).Ticks, Decode(bareBytes).Ticks);
        var body = Decode(Path.Combine(PlynlingPainter.AssetsRoot, "base", "cepe_content.webp")).Ticks;
        var still = Still("cepe", Lantern);
        var rows = Rows("cepe", "content", Lantern);
        int onBody = 0, around = 0;
        for (var t = 0; t < rows.Length; t++)
        for (var y = 0; y < H; y++)
        for (var x = 0; x < W; x++)
        {
            var at = y + rows[t] * Cell;
            if (still[y * W + x].A is 0 or 255 || at is < 0 or >= H) continue;
            int px = StillX + x, i = at * WideW + px;
            var sprite = px is >= SpriteX and < SpriteX + 256 && at >= SpriteY ? At(body, t)[(at - SpriteY) * 256 + px - SpriteX] : default;
            if (At(lit, t)[i] == At(bare, t)[i]) continue;
            if (sprite.A >= 90) onBody++;
            else around++;
        }
        Expect(onBody == 0, $"the lantern lights {onBody} px of the Plynling");
        Expect(around > 50_000, $"the lantern lights only {around} px around it");
    }

    // What lies on the cap darkens the Plynling under its edge, on ice too, and nothing else: neither the place nor a lantern's light.
    private static void AShadowFallsOnTheCap()
    {
        foreach (var (face, others) in new[] { ("content", Array.Empty<WornAccessory>()), ("starving", []), ("frozen", []), ("content", [Lantern]) })
        {
            if (PlynlingPainter.Draw(Card("cepe", face, [Bow, .. others])) is not { } withBytes || PlynlingPainter.Draw(Card("cepe", face, others)) is not { } withoutBytes)
            {
                Expect(false, $"a {face} Cèpe with a bow doesn't draw");
                continue;
            }
            var (with, without) = (Decode(withBytes).Ticks, Decode(withoutBytes).Ticks);
            var body = Decode(Path.Combine(PlynlingPainter.AssetsRoot, "base", $"cepe_{face}.webp")).Ticks;
            var marksFile = Path.Combine(PlynlingPainter.AssetsRoot, "marks", $"cepe_{face}.webp");
            var marks = File.Exists(marksFile) ? Decode(marksFile).Ticks : null;
            var still = Still("cepe", Bow);
            var rows = Rows("cepe", face, Bow);
            int dark = 0, wrong = 0, elsewhere = 0;
            for (var t = 0; t < rows.Length; t++)
            for (var y = 0; y < WideH; y++)
            for (var x = 0; x < WideW; x++)
            {
                int i = y * WideW + x, sy = y - rows[t] * Cell, sx = x - StillX;
                var s = sx is >= 0 and < W && sy is >= 0 and < H ? still[sy * W + sx] : default;
                int cell = x is >= SpriteX and < SpriteX + 256 && y is >= SpriteY and < SpriteY + 256 ? (y - SpriteY) * 256 + x - SpriteX : -1;
                if (s.A == 255 || (cell >= 0 && marks is not null && At(marks, t)[cell].A != 0)) continue;
                var (now, before) = (At(with, t)[i], At(without, t)[i]);
                if (s.A != 0 && cell >= 0 && At(body, t)[cell].A == 255)
                {
                    byte Under(byte c) => (byte)Math.Round(c * (1 - s.A / 255.0));
                    dark++;
                    if (s is not { R: 0, G: 0, B: 0 } || now != new Rgba32(Under(before.R), Under(before.G), Under(before.B))) wrong++;
                }
                else if (now != before) elsewhere++;
            }
            var name = $"{face}{(others.Length > 0 ? " with a lantern" : "")}";
            Expect(dark > 5_000 && wrong == 0, $"{name}: {wrong} of the {dark} px in the bow's shadow aren't the Cèpe's own, darker");
            Expect(elsewhere == 0, $"{name}: the bow changes {elsewhere} px outside itself and its shadow");
        }
    }

    // The frost star over a big crown, the cold sweat over what the left hand holds: the mood stays readable.
    private static void MarksShowOverIt()
    {
        foreach (var (shape, face, item) in new[] { ("amanite", "frozen", Crown), ("cepe", "starving", Cup), ("rose", "sleeping", TopHat), ("rose", "happy", Pin), ("cepe", "frozen", Flower) })
        {
            if (PlynlingPainter.Draw(Card(shape, face, item)) is not { } bytes) { Expect(false, $"{shape} {face} with {item.Key} doesn't draw"); continue; }
            var wide = Decode(bytes).Ticks;
            var marks = Decode(Path.Combine(PlynlingPainter.AssetsRoot, "marks", $"{shape}_{face}.webp")).Ticks;
            var hidden = 0;
            for (var t = 0; t < wide.Count; t++)
            for (var i = 0; i < 256 * 256; i++)
                if (At(marks, t)[i] is { A: 255 } m && wide[t][(SpriteY + i / 256) * WideW + SpriteX + i % 256] != m) hidden++;
            Expect(hidden == 0, $"{shape} {face}: {item.Key} hides {hidden} px of its mood marks");
        }
    }

    // Mittens go round what a hand holds: none of a mitten is under the item or its fingers.
    private static void MittensHoldIt()
    {
        var mittens = new WornAccessory("cos.accessory.moufles", "rouges");
        WornAccessory cane = new("cos.accessory.canne", "gauche"), tulip = new("cos.accessory.tulipe", "jaune_droite");
        foreach (var look in new[]
                 {
                     Card("cepe", "content", mittens, cane, tulip), Card("amanite", "content", Katana, mittens), Card("mystique_baby", "sad", mittens, Cup),
                     Card("dore", "content", mittens, Lantern, Balloon),
                 })
        {
            if (PlynlingPainter.Draw(look) is not { } bytes) { Expect(false, $"{look.FileName} doesn't draw"); continue; }
            var wide = Decode(bytes).Ticks;
            var worn = Decode(Path.Combine(PlynlingPainter.AssetsRoot, "acc", $"{look.Shape}_{look.Face}_moufles_rouges.webp")).Ticks;
            int hidden = 0, all = 0;
            for (var t = 0; t < 16; t++)
            for (var i = 0; i < 256 * 256; i++)
            {
                if (At(worn, t)[i] is not { A: 255 } m) continue;
                all++;
                if (At(wide, t)[(SpriteY + i / 256) * WideW + SpriteX + i % 256] != m) hidden++;
            }
            Expect(hidden == 0, $"{look.FileName} hides {hidden} of its mittens' {all} px");
        }
    }

    // Three items and an aura, on the widest shape and the narrowest; and a baby, which has no tall aura, in a hat.
    private static void EverythingAtOnce()
    {
        foreach (var shape in new[] { "cepe", "coprin_baby" })
        {
            var look = Card(shape, "happy", TopHat, Katana, Balloon) with { Aura = "bulles" };
            foreach (var item in new[] { TopHat, Katana, Balloon })
                Expect(Shown(look, item) > 0.8, $"{look.FileName} shows {Shown(look, item):P0} of its {item.Key}");
            // The bow is drawn last of the three, and covers what it meets.
            var capped = Card(shape, "happy", TopHat, Bow, Pin) with { Aura = "bulles" };
            foreach (var (item, least) in new[] { (TopHat, 0.3), (Bow, 0.99), (Pin, 0.75) })
                Expect(Shown(capped, item) > least, $"{capped.FileName} shows {Shown(capped, item):P0} of its {item.Key}");
        }
    }

    // One on each side of the cap, as they are worn: the one drawn last leaves most of the other to be seen, on the narrowest cap too.
    private static void TwoOnACapBothShow()
    {
        WornAccessory left = Flower with { Style = "blanche_gauche" };
        foreach (var shape in Shapes())
        foreach (var (under, over) in new[] { (Flower, Bow), (Pin, Bow), (left, Pin) })
        {
            var (below, above) = (Still(shape, under), Still(shape, over));
            int all = 0, seen = 0;
            for (var i = 0; i < below.Length; i++)
            {
                if (below[i].A != 255) continue;
                all++;
                if (above[i].A != 255) seen++;
            }
            Expect(seen >= 0.75 * all, $"{shape}: {over.Key} leaves {(double)seen / all:P0} of {under.Key} to be seen");
        }
    }

    // Only an adult in a hat has the tall aura: what an aura adds round a body (where no place shows it) all comes from the layer that shape and outfit call for.
    private static void TheAuraFitsTheHat()
    {
        foreach (var (look, layer) in new[]
                 {
                     (Card("amanite_baby", "content", Crown), "amanite_baby_content_bulles"), (Card("amanite", "content", Crown), "amanite_content_bulles_tall"),
                     (Card("amanite", "content", Cup), "amanite_content_bulles"), (Card("amanite", "content", Bow), "amanite_content_bulles"),
                 })
        {
            if (PlynlingPainter.Draw(look with { Aura = "bulles", Backdrop = null }) is not { } withIt || PlynlingPainter.Draw(look with { Backdrop = null }) is not { } without)
            {
                Expect(false, $"{look.FileName} doesn't draw with an aura");
                continue;
            }
            var ((wide, high, on), off) = (Decode(withIt), Decode(without).Ticks);
            var (w, h, aura) = Decode(Path.Combine(PlynlingPainter.AssetsRoot, "aura", layer + ".webp"));
            Expect(wide * high == off[0].Length, $"{look.FileName}: an aura changes its size without a place");
            int ox = (wide - w) / 2, oy = high - h, added = 0, elsewhere = 0;
            for (var t = 0; t < 16; t++)
            for (var i = 0; i < Math.Min(on[0].Length, off[0].Length); i++)
            {
                if (At(on, t)[i] == At(off, t)[i]) continue;
                added++;
                int x = i % wide - ox, y = i / wide - oy;
                if (x < 0 || x >= w || y < 0 || y >= h || At(aura, t)[y * w + x].A == 0) elsewhere++;
            }
            Expect(added > 1000 && elsewhere == 0, $"{look.FileName}: {elsewhere} of its aura's {added} px aren't {layer}'s");
        }
    }
}
