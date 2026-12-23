# Plynling décors — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Plynling's card opens with a wide picture of it standing in a place: a forest clearing by
default, its thème's own place otherwise.

**Architecture:** `tools/plynling-art/backdrops.py` draws 24 places, exported as one layer each.
`PlynlingPainter` composes the Plynling as today, then lays the place under the finished picture.
`PlynlingCards.CardHead` shows it in a media gallery and falls back to today's thumbnail.

**Tech Stack:** Python 3 + Pillow (art), .NET 10, ImageSharp 3.1.12, Discord.Net 3.20.1 (Components V2),
`tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-23-plynling-decors-design.md`

## Global Constraints

- Read first: `CLAUDE.md`, `docs/agents/plynling.md`, `docs/agents/plynling/art.md`,
  `docs/agents/economy/cosmetics.md`, `tools/plynling-art/README.md`, `tools/item-art/VERDICTS.md`.
- **The owner commits by hand.** No task commits. Each ends with files ready and a suggested message.
- Task 1 is done on `main`. Everything after it happens on the branch `plynling-decors`, in the normal
  checkout (the mock-up lives in its git-ignored `tools/plynling-art/out/mock/`). `config.yaml` is not bumped before Task 11.
- Every place moves visibly, up, down or in place (the owner's wish, 2026-12-23).
- Every place has depth: `tools/plynling-art/README.md`, *The places* (the owner on the first green ones: "They feel flat").
- Code says `Backdrop`, French says « décor ». « Scene » already means the visit stories.
- The Plynlings stay 32×32. Nothing slides sideways, in a place either.
- A place is 96×44 cells, exported ×8 (768×352), fully opaque, on the 16 × 125 ms loop. The Plynling's 32×32
  picture sits at column 32, row 9. The ground covers columns 28–68 from row 36 down.
- No stored key, price, tier, recipe or rotation changes. No migration.
- Bare pictures are GitHub links to `main`: on the branch, small pictures whose version changed (Task 6)
  look broken on the dev guild until the merge. That is expected.

## Review Focus

- Two people click the same card at once: it is drawn once, not twice (Task 3).
- A Plynling wears a thème the catalogue no longer has: it stands in the clearing (Task 4).
- A species with no art, alive or dead: today's small picture, and the card still goes out (Task 4).
- Any face, dirty, or wearing a hat: the whole Plynling is in the picture, nothing cut off (Task 3).
- Someone without a Plynling tries on a thème: they see the empty place, not a blank (Task 4).

## Files

| File | Change |
|---|---|
| `tools/plynling-art/backdrops.py` | New: the places, their preview sheets, their checks |
| `tools/plynling-art/VERDICTS.md` | New: what was judged and why |
| `tools/plynling-art/export.py`, `sprites.py` | `backdrops` mode; the content mouth |
| `ProjectSYNCS/Assets/Plynlings/backdrop/`, `memorial/` | New layers: 24 and 35 files |
| `ProjectSYNCS/Helpers/Plynling/PlynlingLook.cs`, `PlynlingPainter.cs`, `PlynlingArt.cs` | The backdrop in a look, under a picture, chosen for a Plynling |
| `ProjectSYNCS/Commands/Plynling/PlynlingCards.cs`, `Commands/Economy/CosmeticCards.cs` | The two card heads |
| `ProjectSYNCS/Helpers/Economy/CosmeticCatalog.cs` | `Banner` goes; the slot's description |
| `tests/ProjectSYNCS.Checks/BackdropChecks.cs` | New: section 92 |

---

### Task 1: Time the Pi (on `main`, version 9.10.3)

Images reach the Pi only from a push to `main`, so this small release comes first. A place takes about
2.3 times as long as today's hatted picture.

**Files:** Modify `ProjectSYNCS/Helpers/Plynling/PlynlingPainter.cs` (`WarmUp`), `ProjectSYNCS/config.yaml`,
`ProjectSYNCS/CHANGELOG.md`. Test: `tests/ProjectSYNCS.Checks/PaintChecks.cs`.

- [x] **Step 1: Failing check** `WarmUpSaysHowLong` in `PaintChecks`, with `Log` captured as in `MissingArtIsNull`:

```csharp
PlynlingPainter.WarmUp();
Expect(logged.Count(l => Regex.IsMatch(l, @"^\[PlynlingPainter\] warm: 320x320 in \d+ ms$")) == 1,
    "the warm-up doesn't say how long a picture takes: " + string.Join(" | ", logged));
```

- [x] **Step 2:** `dotnet run --project tests/ProjectSYNCS.Checks -p:NuGetAudit=false -- only PaintChecks`. Expected: that failure.
- [x] **Step 3:** After its first draw, `WarmUp` times a second `Paint` of the same look, bypassing the cache, and logs that line.
- [x] **Step 4:** Same command. Expected: no failure.
- [x] **Step 5:** Version `9.10.3`; changelog: "The bot logs how long it takes to draw a Plynling." Suggested
  message: `Plynling: log how long a picture takes to draw (9.10.3)`.
- [ ] **Step 6: Owner.** Commit, push, update the Pi, and report the `warm:` line from the add-on's log.
  - The owner's PC logs 80 ms (five fresh starts, 79 to 81).
  - **Under 350 ms** (800 ÷ 2.3): carry on.
  - **350 ms or more:** before Task 3, add to it: compose in cells (one pixel per 8×8 block) and enlarge ×6, so 576×264.
  - Tasks 2 and 5 don't depend on the answer. Don't wait for it to start them.

---

### Task 2: The clearing, the memorials and their export

**Files:** Create `tools/plynling-art/backdrops.py`. Modify `export.py`, `tools/plynling-art/README.md`.

**Interfaces — produces:**

```python
W, H, AT = 96, 44, (32, 9)
PLACES: dict[str, Callable[[int], Image]]   # key -> the place at frame f, RGBA, opaque; "clairiere" first
def frames(key) -> list[Image]              # its 16 frames
def stand(im, key, f=0) -> Image            # a 32- or 40-cell picture in the place, centred, foot on row 40
def problems(key) -> list[str]              # empty when it may ship
```

- [x] **Step 1:** Create the branch: `git switch -c plynling-decors`.
- [x] **Step 2:** Write `problems(key)`, one line per fault: a frame that isn't 96×44; not 16 frames; a pixel that isn't
  opaque; and for each of the 14 shapes (content face), "`<shape>`: `<n>` % of its outline blends in" when over **15 %** of the
  edges between an opaque and a non-opaque cell are within ΔE 20 (`palette.lab`, `palette.distance`) of the place
  behind. `out/mock/contrast.py` already computes that share: the mock-up scores 0 % on all 14.
- [x] **Step 3:** Add `clairiere` from `scene()` in `out/mock/scene.py`, with the magic colours named. Motion: two or three
  leaf glints blinking in place.
- [x] **Step 4:** Command line: `python backdrops.py <outdir> [key…]` writes, per place, `<key>_card.png` (an adult Cèpe and a
  baby Amanite, 448 px wide, Discord's size), `<key>_shapes.png` (all 14 shapes) and `<key>_loop.webp`;
  `python backdrops.py --check [key…]` prints the problems and exits 1 on any; `python backdrops.py --blind <keys>` writes
  the empty places shuffled and numbered, answers in a separate file, as `item-art/blind.py` does.
- [x] **Step 5:** `python backdrops.py --check`. Expected: exit 0. Look at the three pictures.
- [x] **Step 6:** `export.py backdrops` writes `backdrop/<key>.webp` (`save_layer`) and
  `memorial/<species>_<tier>.webp` for tiers 1–5, after emptying those two folders only. `export_layers()` calls
  it too, since it deletes the whole layers folder.
- [x] **Step 7:** `python export.py backdrops`. Expected: 1 + 35 files; `backdrop/clairiere.webp` is 768×352, 16 frames or fewer.
- [x] **Step 8:** README: the new file, mode and drawing rules. Suggested message: `Art: a place for the Plynlings to stand in`.

---

### Task 3: The painter lays a place under the picture

**Files:** Modify `PlynlingLook.cs`, `PlynlingPainter.cs`. Create `tests/ProjectSYNCS.Checks/BackdropChecks.cs`,
registered in `Program.cs` as section 92. In `PaintChecks`, make `Decode`, `At` and `Faces` internal.

**Interfaces — produces:**

```csharp
record PlynlingLook(…, bool Visit = false, string? Backdrop = null)   // file name segment « bg-<key> », after visit, before the items
static PlynlingLook Grave(string species, int tier, string backdrop)  // shape « memorial_<species>_<tier> », face « tomb »
static PlynlingLook Empty(string backdrop)                            // shape « vide », face « vide »
public const string PlynlingPainter.DefaultBackdrop = "clairiere"
```

- [x] **Step 1: Failing checks.**

```csharp
// NamesRoundTrip
var look = new PlynlingLook("amanite_baby", "content", true, new("cos.accessory.noeud", "rose_droite"), null, "bulles", Backdrop: "foret");
Expect(look.FileName == "pl__amanite_baby__content__dirty__bg-foret__noeud-rose_droite__aura-bulles.webp", look.FileName);
Expect(PlynlingLook.Grave("cepe", 3, "foret").FileName == "pl__memorial_cepe_3__tomb__bg-foret.webp", "a grave's name");
Expect(PlynlingLook.Empty("foret").FileName == "pl__vide__vide__bg-foret.webp", "an empty place's name");
foreach (var l in new[] { look, look with { First = null, Aura = null, Dirty = false }, PlynlingLook.Grave("cepe", 3, "foret"), PlynlingLook.Empty("foret") })
    Expect(PlynlingLook.Parse(l.FileName) == l, $"{l.FileName} doesn't round-trip");
Expect(PlynlingLook.Parse("pl__cepe__content__noeud-rose_gauche__bg-foret.webp") is null, "a place after an item is a look");
Expect(PlynlingPainter.Draw(look with { Visit = true }) is null, "a visit picture in a place draws");
```

  - `ThePlaceGoesUnder`, on `clairiere`, for a bare adult Cèpe, an adult Amanite with `couronne` and the aura `bulles`, a dirty
    `coprin_baby`, a frozen Rosé, and `Grave("cepe", 5, …)`. Draw each with and without its backdrop (`with { Backdrop = null }`) and
    compare tick by tick, the small picture's top-left at `((768 - w) / 2, 352 - 24 - h)`:
    the wide picture is 768×352 and every pixel is opaque; where the small one is opaque, the two are equal; where it is fully
    transparent, or outside it, the wide one equals the place's own layer at that tick.
  - `EveryFaceStands`: `amanite` and `coprin_baby` × every face, plus dirty where `base/` has the file: `Draw` isn't null in `clairiere`.
  - `UnknownPlaceIsTheClearing`: a bare Cèpe with `Backdrop: "inconnu"` decodes to the same pixels as with `clairiere`.
  - `ClickedTwiceDrawnOnce`: four parallel `Draw` calls of one look no other check uses return the same array (`ReferenceEquals`).
  - `EmptyPlace`: `Draw(PlynlingLook.Empty("clairiere"))` decodes to the layer itself.
  - `EveryMemorialHasItsLayer`: each `PlynlingArt.StagedSpecies` × tiers 1–5.
  - `EveryThemeHasItsPlace`: for each thème in `CosmeticCatalog.All`, `backdrop/<key>.webp` exists **or** the key is in
    `private static readonly string[] NotDrawnYet` (all 23 to start with), never both, so the list can't go stale. Each
    existing file is 768×352, opaque, and 1 or 16 ticks.

- [x] **Step 2:** `dotnet run --project tests/ProjectSYNCS.Checks -p:NuGetAudit=false -- only BackdropChecks`. Expected: it doesn't compile.
- [x] **Step 3: `PlynlingLook`:** the field, the segment, the two factories, `IsGrave` and `IsEmpty`. `Parse` refuses a `bg-` segment anywhere else.
- [x] **Step 4: `PlynlingPainter.Paint`:** a grave's base is `memorial/<species>_<tier>`; an empty place returns its layer's bytes as they are;
  `Visit` with `Backdrop` throws, like the other malformed looks. A backdrop with no file is replaced by `DefaultBackdrop`.
- [x] **Step 5:** `private static Picture OnBackdrop(Picture p, Frames place)`, called after `Compose`. Expand `p`'s delays to ticks, run to the longer
  of the two loops (each is 1 tick or the full length, else throw), lay each pixel with `Over(picture, place)`, and merge identical
  consecutive ticks as `Compose` does. It comes last because an aura only lands where the picture is still empty.
- [x] **Step 6:** `Draw` paints under one lock and looks in the cache again once inside. A wide picture is about 17 MB of frames
  while it is drawn, so one at a time also bounds the Pi's memory.
- [x] **Step 7:** `WarmUp` draws its crowned Amanite in the clearing, and the timed line becomes `warm: 768x352 in N ms`. Update Task 1's check.
- [x] **Step 8:** `… -- only BackdropChecks,PaintChecks,AccessoryArtChecks,AuraChecks`. Expected: no failure.
  Suggested message: `Plynling: the painter can stand a Plynling in a place`.

---

### Task 4: The card shows it

**Files:** Modify `PlynlingArt.cs`, `PlynlingCards.cs` (`CardHead`), `CosmeticCards.cs` (`Head`), `CosmeticCatalog.cs:26-29,153`.
Test: `BackdropChecks.cs`, `AccessoryArtChecks.cs` (make `Media` internal).

**Interfaces — consumes** Task 3's `PlynlingLook` and `DefaultBackdrop`. **Produces**, in `PlynlingArt`:

```csharp
public static string BackdropOf(CosmeticInfo? theme)      // the thème's key without « cos.theme. », or the default
public static string? PlaceOf(Plynling p, DateTimeOffset now, Outfit? outfit = null)   // attachment://…, alive or dead; null when it can't be drawn
public static string? EmptyPlace(CosmeticInfo? theme)     // the same for no Plynling
```

- [x] **Step 1: Failing checks**, in `BackdropChecks`, on `AccessoryArtChecks.Shaped(…)` (`Log` captured: the sunflowers' failed draws are expected):

```csharp
string Pics(Plynling p) => string.Join(" ", AccessoryArtChecks.Media(PlynlingCards.BuildCard(p, Now, null).Components));
int Size(Plynling p) => PlynlingCards.BuildCard(p, Now, null).Components.Sum(StatsChecks.Count);
```

  | A Plynling that… | `Pics` |
  |---|---|
  | wears no thème | starts with `attachment://pl__amanite__`, contains `__bg-clairiere` |
  | wears `cos.theme.foret` | contains `__bg-foret` |
  | wears `cos.theme.disparu` (unknown) | contains `__bg-clairiere` |
  | is dead (`DiedAt` set), wearing `cos.theme.foret` | matches `pl__memorial_amanite_\d__tomb__bg-foret` |
  | is a `Tournesol` (no art), alive then dead | the link `Sprite` or `Memorial` gives, no `attachment://` |

  - `Size` is the same with and without a thème, and 1 less than today's card without one. (Print it before the change.)
  - The shop with `Picked: "cos.theme.prairie"` and no Plynling shows `attachment://pl__vide__vide__bg-prairie.webp`, and `FilesFor` attaches it.
  - In `AccessoryArtChecks.CardsAttachTheirPicture`, « a bare card » and « a bare Garde-robe » become `expectFile: true`.

- [x] **Step 2:** `… -- only BackdropChecks,AccessoryArtChecks`. Expected: these fail.
- [x] **Step 3:** `PlynlingArt`: split the look-building out of `LookOf`, which keeps returning null for a Plynling with nothing on, so
  every small picture stays as it is. `PlaceOf` uses it with the backdrop. Like `SpriteOf`, it draws before handing out the name.
- [x] **Step 4:** `CardHead`: with a place, a gallery of one item, then the heading as a text of its own. Alt text:
  `"{info.Name} · {theme.Name}"`, « Clairière » without a thème. Without a place: today's section and thumbnail. No banner in either.
- [x] **Step 5:** `CosmeticCards.Head` without a Plynling: a gallery of `EmptyPlace(picked)` when a thème is picked, nothing otherwise.
  Remove `CosmeticInfo.Banner`. The slot's description becomes « la couleur et le décor de sa carte ».
- [x] **Step 6:** Run all the checks, timing them before and after: more cards now draw a picture. Expected: no failure, and « cosmetics screen at
  worst » prints 37 (39 before). If the run grew by more than 20 s, tell the owner; don't thin the checks.
  Suggested message: `Plynling: the card shows it standing in its place`.

---

### Task 5: The first four places and the mouth — **owner's decision**

**Files:** Modify `backdrops.py`, `BackdropChecks.cs` (`NotDrawnYet`). Create `tools/plynling-art/VERDICTS.md`.

**Produces:** the batch procedure, reused by Tasks 7 to 10.

**The batch procedure.** For each place of the batch, from its line in the spec's table and its thème icon:

1. Draw it in `backdrops.py`, on a different layout from the places already accepted.
2. `python backdrops.py out/review <key>` and **look at the pictures**, the card first. Fix, look again.
3. `python backdrops.py --check <key>` exits 0.
4. `--blind` on the batch, read by a fresh reader told only "backgrounds for a pet's card" and not to open another file. A place it can't
   name is redrawn.
5. Send the owner the card and shapes pictures. **Wait for the verdict on each**, and redraw what is refused.
6. Write the verdict and its lesson in `VERDICTS.md`, newest first.
7. `python export.py backdrops`; take the keys out of `NotDrawnYet`; `… -- only BackdropChecks`. Expected: no failure.

- [x] **Step 1:** Procedure, steps 1–4, for `ocean`, `nuit_etoilee`, `royal`.
- [x] **Step 2:** Draw three content mouths, each on an adult Cèpe and a baby Amanite in the clearing at card size, beside today's and
  beside sick and starving: `(14,23) (15,24) (16,24) (17,23)`; the same one cell wider on each side; and a flat « ω » with one bump.
- [ ] **Step 3: Owner's decision**, all at once (places kept and mouth C chosen on 2026-12-23; the card on a desktop and a phone still to see):
  - the four places, the clearing included, and the mouth;
  - the card itself on the dev guild, **on a desktop and on a phone**: is the taller card right? This is the last cheap moment to change the format.
- [x] **Step 4:** Procedure, steps 6–7. Suggested message: `Art: the sea, the starry night and the throne room`.

---

### Task 6: The new content mouth

**Files:** Modify `tools/plynling-art/sprites.py:119-125`, `export.py` (`REDRAWN`), `PlynlingArt.cs` (`Redrawn`), README.

- [x] **Step 1:** Put the chosen mouth in the `content` branch of `face`.
- [x] **Step 2:** `REDRAWN` and `Redrawn`: **all seven species at 8**, `ART_VERSION` staying at 7. A bump would delete the v7 files, which the
  Pi's running version and posted messages still link.
- [x] **Step 3:** `python export.py redraw <species>` for each of the seven, then `python export.py layers` in the background.
  Expected: 280 new `_v8` files, no v7 file removed.
- [x] **Step 4:** `python lint.py cepe content`, then `… -- only PaintChecks,AccessoryArtChecks,AuraChecks,BackdropChecks`. Expected: no failure;
  `git status` shows no deletion under `assets/`. Suggested message: `Art: a real smile for the everyday face`.

---

### Tasks 7 to 10: The other twenty places

One task per batch, each following Task 5's procedure in full, **the owner's verdict included**.

- [x] **Task 7:** `foret`, `sous_bois`, `champignonniere`, `prairie`, `jardin_bambou`. The blind sheet also holds `clairiere`: a reader who
  gives the same name to it and to `foret` or `sous_bois` means a redraw. Message: `Art: the green places`.
- [x] **Task 8:** `ciel`, `aurore`, `arc_en_ciel`, `lavande`, `desert`. Message: `Art: the open skies`.
- [ ] **Task 9:** `aurore_boreale`, `flocons`, `braises`, `velours`, `caverne_tresors`. Message: `Art: the cold, the dark and the stage`.
- [ ] **Task 10:** `cerisiers`, `plage`, `feuilles_mortes`, `riviere`, `torii`. `NotDrawnYet` ends empty: remove it and its half of the
  check. Message: `Art: the last places`.

---

### Task 11: Texts, version and release

**Files:** `README.md:629-630`, `guide/cailloux.md:234`, `guide/plynlings/soins.md:225`, `docs/agents/plynling/art.md`,
`docs/agents/economy/cosmetics.md`, `docs/agents/economy/inventory.md:150`, `ProjectSYNCS/config.yaml`, `ProjectSYNCS/CHANGELOG.md`.

- [ ] **Step 1:** Players' texts:
  - README: "a **thème** that recolours its card and gives it a place to stand in (a beach, a throne room, a starry hill; without one, a forest clearing)".
  - `cailloux.md`, after « Il y a cinq sortes de cosmétiques… »: « Le **thème** donne la couleur de sa carte et le décor où il se tient : une
    plage, une salle du trône, une colline étoilée. Sans thème, il vit dans une clairière. »
  - `soins.md`: « thème de carte » becomes « thème (la couleur et le décor de sa carte) ».
  - `/help` and `/plynling help` never mention the banner: nothing to change.
- [ ] **Step 2:** Agents' notes: how a place is drawn, chosen and falls back (`art.md`); a thème costs no component any more, and a new thème needs
  its place first (`cosmetics.md`); `Banner` gone (`inventory.md`).
- [ ] **Step 3:** Version `9.11.0` and its changelog entry: the places, the default clearing, graves, the smile.
- [ ] **Step 4:** `dotnet build`, then all the checks. Expected: no warning, no failure.
- [ ] **Step 5: Owner.** On the dev guild, desktop and phone: a card, a grave, a try-on, the shop without a Plynling. Then commit, merge, update the
  Pi, and read `warm: 768x352 in N ms`. Above 800, apply the ×6 fallback of Task 1 as a patch.
