using System.Text.RegularExpressions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using SixLabors.ImageSharp.PixelFormats;
using static PaintChecks;

// 92. The place a Plynling stands in on its card (PlynlingLook.Backdrop, PlynlingPainter): look names
// round-trip with one, the picture lies over it untouched, every face, a grave and nobody at all fit in it,
// an unknown place is the clearing, every thème has its own, and the card and the shop open with it.
public static class BackdropChecks
{
    private static Action<string> _fail = _ => { };

    private static void Expect(bool ok, string what)
    {
        if (!ok) _fail("backdrop: " + what);
    }

    // The place in pixels, and the strip of ground under a sprite's foot (tools/plynling-art/backdrops.py).
    private const int W = 768, H = 352, Foot = 24;

    public static void Run(Action<string> fail)
    {
        _fail = fail;
        NamesRoundTrip();
        ThePlaceGoesUnder();
        EveryFaceStands();
        UnknownPlaceIsTheClearing();
        ClickedTwiceDrawnOnce();
        EmptyPlace();
        EveryMemorialHasItsLayer();
        EveryThemeHasItsPlace();
        NoPlaceIsHeavy();
        TheCardOpensWithIt();
        TheShopShowsItEmpty();
    }

    private static string PlacePath(string key) => Path.Combine(PlynlingPainter.AssetsRoot, "backdrop", key + ".webp");

    private static PlynlingLook Bare(string shape, string face = "content", bool dirty = false) =>
        new(shape, face, dirty, null, null, null, Backdrop: PlynlingPainter.DefaultBackdrop);

    private static bool SameTicks(List<Rgba32[]> a, List<Rgba32[]> b) =>
        a.Count == b.Count && a.Zip(b).All(p => p.First.AsSpan().SequenceEqual(p.Second));

    private static void NamesRoundTrip()
    {
        var look = new PlynlingLook("amanite_baby", "content", true, new("cos.accessory.noeud", "rose_droite"), null, "bulles", Backdrop: "foret");
        Expect(look.FileName == "pl__amanite_baby__content__dirty__bg-foret__noeud-rose_droite__aura-bulles.webp", look.FileName);
        Expect(PlynlingLook.Grave("cepe", 3, "foret").FileName == "pl__memorial_cepe_3__tomb__bg-foret.webp", "a grave's name");
        Expect(PlynlingLook.Empty("foret").FileName == "pl__vide__vide__bg-foret.webp", "an empty place's name");
        foreach (var l in new[] { look, look with { First = null, Aura = null, Dirty = false }, PlynlingLook.Grave("cepe", 3, "foret"), PlynlingLook.Empty("foret") })
            Expect(PlynlingLook.Parse(l.FileName) == l, $"{l.FileName} doesn't round-trip");
        foreach (var junk in new[] { "pl__cepe__content__noeud-rose_gauche__bg-foret.webp", "pl__cepe__content__bg-.webp", "pl__cepe__content__bg-foret__bg-foret.webp" })
            Expect(PlynlingLook.Parse(junk) is null, $"{junk} is a look");

        var log = PlynlingPainter.Log;
        PlynlingPainter.Log = _ => { };                 // the refusals are expected
        try
        {
            Expect(PlynlingPainter.Draw(look with { Visit = true }) is null, "a visit picture in a place draws");
            Expect(PlynlingPainter.Draw(PlynlingLook.Empty("foret") with { Backdrop = null }) is null, "nobody, nowhere, draws");
        }
        finally { PlynlingPainter.Log = log; }
    }

    // Tick by tick, the wide picture is the small one laid on the place: its own pixels where it is solid,
    // the place's where it is empty, and nothing of it cut off.
    private static void ThePlaceGoesUnder()
    {
        var place = Decode(PlacePath(PlynlingPainter.DefaultBackdrop)).Ticks;
        var looks = new[]
        {
            Bare("cepe"),
            Bare("amanite") with { First = new("cos.accessory.echarpe", "rouge_haut") },     // a hat is bigger there: section 93; an aura fills it: section 94
            Bare("coprin_baby", dirty: true),
            Bare("rose", "frozen"),
            PlynlingLook.Grave("cepe", 5, PlynlingPainter.DefaultBackdrop),
        };
        foreach (var look in looks)
        {
            if (PlynlingPainter.Draw(look) is not { } wideBytes || PlynlingPainter.Draw(look with { Backdrop = null }) is not { } smallBytes)
            {
                Expect(false, $"{look.FileName} doesn't draw with and without its place");
                continue;
            }
            var (ww, wh, wide) = Decode(wideBytes);
            var (w, h, small) = Decode(smallBytes);
            Expect(ww == W && wh == H, $"{look.FileName} is {ww}x{wh}");
            Expect(wide.Count == Math.Max(small.Count, place.Count), $"{look.FileName} lasts {wide.Count} ticks");
            if (ww != W || wh != H) continue;
            int ox = (W - w) / 2, oy = H - Foot - h, seeThrough = 0, off = 0;
            for (var t = 0; t < wide.Count; t++)
            {
                var (o, s, b) = (wide[t], At(small, t), At(place, t));
                for (var y = 0; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    var i = y * W + x;
                    var over = x >= ox && x < ox + w && y >= oy && y < oy + h ? s[(y - oy) * w + x - ox] : default;
                    if (o[i].A != 255) seeThrough++;
                    if ((over.A == 255 && o[i] != over) || (over.A == 0 && o[i] != b[i])) off++;
                }
            }
            Expect(seeThrough == 0, $"{look.FileName}: {seeThrough} px not opaque");
            Expect(off == 0, $"{look.FileName}: {off} px neither the Plynling's nor the place's");
        }
    }

    private static void EveryFaceStands()
    {
        var looks = from shape in new[] { "amanite", "coprin_baby" }
                    from face in Faces
                    from dirty in new[] { false, true }
                    where !dirty || File.Exists(Path.Combine(PlynlingPainter.AssetsRoot, "base", $"{shape}_{face}_dirty.webp"))
                    select Bare(shape, face, dirty);
        foreach (var look in looks) Expect(PlynlingPainter.Draw(look) is not null, $"{look.FileName} doesn't draw");
    }

    private static void UnknownPlaceIsTheClearing()
    {
        var known = PlynlingPainter.Draw(Bare("cepe"));
        var unknown = PlynlingPainter.Draw(Bare("cepe") with { Backdrop = "inconnu" });
        Expect(known is not null && unknown is not null && SameTicks(Decode(known).Ticks, Decode(unknown).Ticks), "an unknown place isn't the clearing");
    }

    // Two people opening one card at once: the second waits for the first's picture instead of drawing its own.
    private static void ClickedTwiceDrawnOnce()
    {
        var look = Bare("mystique", "happy") with { First = new("cos.accessory.couronne", null), Aura = "petales" };
        var drawn = new byte[]?[4];
        Parallel.For(0, drawn.Length, new ParallelOptions { MaxDegreeOfParallelism = drawn.Length }, i => drawn[i] = PlynlingPainter.Draw(look));
        Expect(drawn[0] is not null && drawn.All(d => ReferenceEquals(d, drawn[0])), "a card clicked by four at once is drawn more than once");
    }

    private static void EmptyPlace()
    {
        var drawn = PlynlingPainter.Draw(PlynlingLook.Empty(PlynlingPainter.DefaultBackdrop));
        Expect(drawn is not null && SameTicks(Decode(drawn).Ticks, Decode(PlacePath(PlynlingPainter.DefaultBackdrop)).Ticks), "the empty clearing isn't the clearing");
    }

    private static void EveryMemorialHasItsLayer()
    {
        foreach (var species in PlynlingArt.StagedSpecies)
            for (var tier = 1; tier <= 5; tier++)
            {
                var name = $"{PlynlingArt.Key(species)}_{tier}.webp";
                Expect(File.Exists(Path.Combine(PlynlingPainter.AssetsRoot, "memorial", name)), $"no layer memorial/{name}");
            }
    }

    // Clairière, the thème's place, a grave in it; a species without art keeps its small linked picture.
    private static void TheCardOpensWithIt()
    {
        var now = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
        Plynling Of(string? theme, bool dead = false, PlynlingSpecies species = PlynlingSpecies.Amanite)
        {
            var p = AccessoryArtChecks.Shaped(species, baby: false, dirty: false, now);
            p.ThemeKey = theme;
            if (dead) p.DiedAt = now;
            return p;
        }
        string Pics(Plynling p) => string.Join(" ", AccessoryArtChecks.Media(PlynlingCards.BuildCard(p, now, null).Components));
        int Size(Plynling p) => PlynlingCards.BuildCard(p, now, null).Components.Sum(StatsChecks.Count);
        void Shows(Plynling p, string pattern, string what) =>
            Expect(Regex.IsMatch(Pics(p), pattern), $"{what} shows {Pics(p)}");

        Shows(Of(null), "^attachment://pl__amanite__[a-z]+__bg-clairiere\\.webp$", "a Plynling without a thème");
        Shows(Of("cos.theme.foret"), "^attachment://pl__amanite__[a-z]+__bg-foret\\.webp$", "one in the forest");
        Shows(Of("cos.theme.disparu"), "^attachment://pl__amanite__[a-z]+__bg-clairiere\\.webp$", "one whose thème is gone");
        Shows(Of("cos.theme.foret", dead: true), @"^attachment://pl__memorial_amanite_\d__tomb__bg-foret\.webp$", "a grave in the forest");
        Expect(Size(Of("cos.theme.foret")) == Size(Of(null)), $"a thème costs components: {Size(Of("cos.theme.foret"))}, {Size(Of(null))} without");

        var log = PlynlingPainter.Log;
        PlynlingPainter.Log = _ => { };                 // the sunflowers' failed draws are expected
        try
        {
            Shows(Of(null, species: PlynlingSpecies.Tournesol), "^https://.*/plynling_tournesol_[a-z]+_v\\d\\.webp$", "a sunflower (no art)");
            Shows(Of("cos.theme.foret", dead: true, PlynlingSpecies.Tournesol), "^https://.*/memorial_tournesol_\\d_v\\d\\.png$", "a sunflower's grave");
        }
        finally { PlynlingPainter.Log = log; }
    }

    // Someone without a Plynling tries a thème on: its place, with nobody in it, and nothing before they pick one.
    private static void TheShopShowsItEmpty()
    {
        var now = new DateTimeOffset(2026, 7, 15, 12, 0, 0, TimeSpan.Zero);
        Discord.MessageComponent Shop(string? picked) => CosmeticCards.Build(new CosmeticView(CosmeticTab.Shop, Picked: picked),
            new CosmeticScreenData(null, new Dictionary<string, int>(), 0), now, null);
        var card = Shop("cos.theme.prairie");
        var shown = string.Join(" ", AccessoryArtChecks.Media(card.Components));
        Expect(shown == "attachment://pl__vide__vide__bg-prairie.webp", $"a thème tried on by nobody shows {shown}");
        var files = PlynlingPainter.FilesFor(card);
        Expect(files.Count == 1 && files[0].FileName == "pl__vide__vide__bg-prairie.webp", $"it attaches {files.Count} file(s)");
        foreach (var f in files) f.Dispose();
        foreach (var other in new[] { null, "cos.accessory.couronne" })
            Expect(!AccessoryArtChecks.Media(Shop(other).Components).Any(), $"the shop with {other ?? "nothing"} picked shows a picture of nobody");
    }

    // Drawing time goes with the encoded size: at 121 KB, the northern lights took nearly twice as long as any other place,
    // and the start-up line that sizes the pictures for the Pi times an ordinary one. A bare Rosé hides the least of a place.
    private const int Heaviest = 80 * 1024;

    private static void NoPlaceIsHeavy()
    {
        foreach (var path in Directory.GetFiles(Path.Combine(PlynlingPainter.AssetsRoot, "backdrop"), "*.webp"))
        {
            var key = Path.GetFileNameWithoutExtension(path);
            var size = PlynlingPainter.Draw(Bare("rose") with { Backdrop = key })?.Length ?? 0;
            Expect(size is > 0 and <= Heaviest, $"a picture in {key} weighs {size / 1024} KB: slow to draw (at most {Heaviest / 1024})");
        }
    }

    private static void EveryThemeHasItsPlace()
    {
        var themes = CosmeticCatalog.All.Where(c => c.Slot == CosmeticSlot.Theme).Select(c => c.Key["cos.theme.".Length..]).ToList();
        foreach (var key in themes)
            Expect(File.Exists(PlacePath(key)), $"the thème {key} has no place");
        foreach (var path in Directory.GetFiles(Path.Combine(PlynlingPainter.AssetsRoot, "backdrop"), "*.webp"))
        {
            var key = Path.GetFileNameWithoutExtension(path);
            var (w, h, ticks) = Decode(path);
            Expect(key == PlynlingPainter.DefaultBackdrop || themes.Contains(key), $"backdrop/{key} belongs to no thème");
            Expect(w == W && h == H, $"backdrop/{key} is {w}x{h}");
            Expect(ticks.Count is 1 or 16, $"backdrop/{key} lasts {ticks.Count} ticks");
            Expect(ticks.All(t => t.All(p => p.A == 255)), $"backdrop/{key} isn't opaque");
        }
    }
}
