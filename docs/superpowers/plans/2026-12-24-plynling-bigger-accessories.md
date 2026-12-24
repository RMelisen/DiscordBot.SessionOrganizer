# Bigger hats and held items — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On a Plynling's card, hats and held items are drawn bigger, each at the size that suits it; everywhere else nothing changes.

**Architecture:** `tools/plynling-art/big.py` draws each item once per shape, at rest, and lists how each face moves it up and down.
`export.py big` writes those stills and one table. For a look that has a place, `PlynlingPainter` uses the still, moved by the table;
without one, or without a still, it uses today's layer.

**Tech Stack:** Python 3 + Pillow (art), .NET 10, ImageSharp 3.1.12, `tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-24-plynling-bigger-accessories-design.md`

## Global Constraints

- Read first: `CLAUDE.md`, `docs/agents/plynling/art.md`, `docs/agents/economy/cosmetics.md`, `tools/plynling-art/README.md`, both `VERDICTS.md`.
- Branch `plynling-bigger-accessories`, in the normal checkout (the mock-ups are in its git-ignored `tools/plynling-art/out/mock/`).
  **Commit, push and merge only on the owner's word.** `config.yaml` is not bumped before Task 5. Never add `docs/testing/`.
- Only looks with a `Backdrop` change. A visit, an event, the journal and the stats keep their pictures to the pixel.
- 10 hats (not the sugegasa) and 15 held items: 83 looks, on 14 shapes. A hat is at most 10 rows tall and sits two rows into the cap; the large
  size is for an adult whose cap is 24 cells wide or more.
- Sizes are those of the spec's table. What an item is comes from its name in `CosmeticCatalog` and its icon, never from a guess.
- Nothing slides sideways. No stored key, price, style or wearing rule changes. No migration.
- The checks: `dotnet run --project tests/ProjectSYNCS.Checks -p:NuGetAudit=false`, with `-- only <Class>` for one section.

## Review Focus

- A starving Plynling in a hat: the hat follows the cap that sags (Task 3).
- A frozen one holding something: the item takes the ice's tint, like today (Task 3).
- Two held items, a hat and an aura, on the widest and the narrowest shape: everything shows, nothing fails (Task 3).
- An item without a still, or a build without the table: the small item, and the card still goes out (Task 3).
- A baby in a hat with an aura: it has no tall aura layer (Task 3).

## Files

| File | Change |
|---|---|
| `tools/plynling-art/big.py` | New: the big drawings, where they sit, their checks and sheets |
| `tools/plynling-art/export.py` | `big` mode, also run by `layers` |
| `ProjectSYNCS/Assets/Plynlings/big/` | New: 1,162 stills and `motion.json` |
| `ProjectSYNCS/ProjectSYNCS.csproj` | Copies `Assets\**\*.json` too |
| `ProjectSYNCS/Helpers/Plynling/PlynlingMotion.cs` | New: reads the table |
| `ProjectSYNCS/Helpers/Plynling/PlynlingPainter.cs` | Picks, moves and tints the stills |
| `tests/ProjectSYNCS.Checks/BigItemChecks.cs` | New: section 93, registered in `Program.cs` |
| `tests/ProjectSYNCS.Checks/BackdropChecks.cs` | `ThePlaceGoesUnder`: its crowned Amanite wears an écharpe instead |

---

### Task 1: Where a big item sits

**Files:** Create `tools/plynling-art/big.py`.

**Interfaces — produces:**

```python
CANVAS, AT = (56, 41), (12, 9)                                  # cells; where the 32x32 sprite sits on it
HATS: dict[str, tuple[list[str], list[str]]]                    # large, small
HELD: dict[str, tuple[list[str], tuple[int, int]]]              # the left hand's drawing and its grip
def big_looks() -> list[tuple[str, str]]                        # (accessory, style), in catalogue order
def still(sp, stage, acc, style) -> Image                       # RGBA, CANVAS, the content face at rest
def framed(sp, stage, state, acc, style, f) -> Image            # the same item placed from that very frame's own Body
def offsets(sp, stage, state) -> tuple[list[int], list[int]]    # held, hat: 16 rows each, positive is down
def problems(accs=None) -> list[str]                            # empty when it may ship
```

- [x] **Step 1:** `git switch -c plynling-bigger-accessories`.
- [x] **Step 2:** Write `problems()` first, one line per fault, over the 14 shapes, the 8 card faces and both sides:
  - `<shape> <face> <item>: <n> cells cut off` (on any of the 16 frames);
  - `…: over the face` (an opaque cell in columns 12–19, from the eyes' top row to 6 rows below);
  - `…: below the ground` (an opaque cell under row 29 at rest);
  - `…: moves differently` when `still` shifted by `offsets` isn't `framed`, on any frame;
  - `<item>: no drawing` for a look of `accessories.looks()`, family `hat` or `held`, that `big_looks()` lacks (the sugegasa is the one exception).
- [x] **Step 3:** `python big.py --check`. Expected: exit 1, `no drawing` for every item.
- [x] **Step 4:** Move in the mock-ups: 4 hats from `out/mock/bigger.py`, 15 held items from `out/mock/between.py` (`cafe_blanc` is the cup). Rules:
  - fingers take the body's own colours beside the hand; `sided` and `file_style` give sides and style names as in `accessories.py`;
  - on a baby, what would go under the ground is raised, and the cane loses shaft rows instead;
  - the lantern's light: three flat rings, alpha at most 89, squashed 1.15 to 1, never on a cell the sprite fills;
  - `offsets`: `held` is the pose's `bob - hop`; `hat` is the same plus how far that face's cap top is below the content face's.
- [x] **Step 5:** `python big.py --check`. Expected: exit 1, only `no drawing` for `casquette`, `couronne_fleurs`, `chapeau_chinois`, `bonnet_nuit`,
  `chapeau_champignon`, `aureole`. Under a minute: shapes run in parallel, on half the cores.

---

### Task 2: The stills and the table

**Files:** Modify `tools/plynling-art/export.py`, `ProjectSYNCS/ProjectSYNCS.csproj`. Create `tests/ProjectSYNCS.Checks/BigItemChecks.cs`.

**Interfaces — consumes** Task 1. **Produces** `big/<shape>_<accessory>[_<style>].webp` (448×328, one frame, styles spelled as in `acc/`), and:

```json
{"tint": [176, 226, 255], "share": 0.45,
 "faces": {"cepe_starving": {"held": [0,0,0,0,1,0,1,0,0,0,0,0,1,0,1,0], "hat": [1,1,1,1,2,1,2,1,1,1,1,1,2,1,2,1]}}}
```

One entry per shape and card face, 112 in all, dirty faces sharing the clean one's.

- [x] **Step 1: Failing check** `EveryBigItemIsDrawn`: for each of the 14 shapes, every style (`AccessoryArtChecks.StylesOf`, made internal) of every
  accessory whose `AccessoryFit.Category` is `Hat` or `Held`, except `cos.accessory.sugegasa`:

```csharp
Expect(wanted.Count == 83 * 14, $"{wanted.Count} big stills wanted");
Expect(missing.Count == 0, $"{missing.Count} big still(s) missing, e.g. {string.Join(", ", missing.Take(3))}");
Expect(stray.Count == 0, $"{stray.Count} still(s) nothing asks for, e.g. {string.Join(", ", stray.Take(3))}");
Expect(File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", "Plynlings", "big", "motion.json")), "motion.json isn't copied into the build");
```

  and, on one still per item, 448×328 and one frame.
- [x] **Step 2:** `-- only BigItemChecks`. Expected: all of them fail.
- [x] **Step 3:** `export.py big`: empties `big/`, writes both. `export_layers()` calls it, since it deletes the whole layers folder. The six hats without
  a drawing are skipped with a printed line until Task 4. The csproj's `Include` gains `Assets\**\*.json`.
- [x] **Step 4:** Run both. Expected: the check fails only on the missing hats: 10 looks (3 `casquette`, 3 `bonnet_nuit`, one each of the other four) × 14 = 140 stills.
- [x] **Step 5:** `git status --short ProjectSYNCS/Assets`. Expected: only `big/`.

---

### Task 3: The painter uses them on the card

**Files:** Create `PlynlingMotion.cs`. Modify `PlynlingPainter.cs`, `BackdropChecks.cs`, `BigItemChecks.cs`.

**Interfaces — produces:**

```csharp
internal sealed record PlynlingMotion(Rgba32 Tint, double Share, IReadOnlyDictionary<string, PlynlingMotion.Rows> Faces)
{
    internal sealed record Rows(int[] Held, int[] Hat);
    internal static PlynlingMotion? Load(string root);   // kept per root; null when missing or unreadable, said once in the painter's Log
}
```

- [x] **Step 1: Time it as it is.** `tools/plynling-art/out/warm`, Release, five fresh starts: note the median of the crowned pictures.
- [x] **Step 2: Failing checks.** A helper finds the still in the wide picture, tick by tick. It sits at x 160, y 0:

```csharp
// Shows(look, item, rows, iced): every opaque pixel of the still is in the picture, `rows[t]` cells lower, tinted when iced.
Shows(Card("amanite", "content", Crown), Crown, motion.Faces["amanite_content"].Hat, false);
Shows(Card("amanite", "happy", Crown), Crown, motion.Faces["amanite_happy"].Hat, false);
Shows(Card("cepe", "starving", Crown), Crown, motion.Faces["cepe_starving"].Hat, false);
Shows(Card("cepe", "frozen", Cup), Cup, motion.Faces["cepe_frozen"].Held, true);
Expect(motion.Faces["cepe_starving"].Hat[0] == motion.Faces["cepe_starving"].Held[0] + 1, "a starving cap doesn't take its hat down");
```

  - `OnlyOnTheCard`: with a crown and a lantern, the look without a place, and the visit, are tick for tick what `Compose` gives from `acc/`.
  - `NoStillIsTheSmallOne`: a sugegasa in a place is its small picture laid on the place. In a temporary root without `big/`, a crowned card still draws.
  - `LightStaysOffTheBody`: Cèpe, lantern: every pixel the bare picture fills (alpha 90 or more) and the still only lights is the bare card's.
  - `MarksShowOverIt`: frozen Amanite, crown: the marks layer's opaque pixels are in the picture.
  - `EverythingAtOnce`: `cepe` and `coprin_baby`, happy, top hat, katana left, balloon right, aura `bulles`: drawn; and `amanite_baby`, crown, `bulles`.
- [x] **Step 3:** `-- only BigItemChecks`. Expected: they fail (the small crown is on the card).
- [x] **Step 4: The painter.**
  - An accessory layer becomes a private record: its file, its 16 rows or none, whether it is iced. `Compose`'s public form keeps its signature.
  - Big when the look has a `Backdrop`, the still exists and the table knows `<shape>_<face>`. Hats take `Hat`, held items `Held`.
  - Rows are cells: ×8 px. What a shift pushes off the canvas is skipped.
  - Ice: `(int)(c + (tint - c) * share)` per channel, `common.lerp`'s rounding, so big and small match.
  - A pixel of a still with alpha under 255 lands only where the picture is under `ShadowAlpha`.
  - Marks are repainted when any item is big, or right-handed as today.
  - The tall aura is chosen by "an adult wearing a `Hat`", no longer by the canvas's height.
- [x] **Step 5:** `BackdropChecks.ThePlaceGoesUnder`: the crowned Amanite wears `cos.accessory.echarpe`, `rouge_haut`: a neck item is still the same on both.
- [x] **Step 6:** `-- only BigItemChecks,BackdropChecks,PaintChecks,AccessoryArtChecks,AuraChecks`. Expected: no failure but Task 2's missing hats.
- [x] **Step 7: Time it again**, as in step 1. Expected: at most 10 % more. Over: keep only each still's drawn box when it is loaded.

---

### Task 4: The final drawings — **owner's decision**

**Files:** Modify `big.py`, `tools/plynling-art/README.md`, `VERDICTS.md`.

- [x] **Step 1:** Draw the six missing hats, both sizes, looking at each one's icon first. Redraw the feather: broad, a notch, a dark quill, like its icon.
- [x] **Step 2:** Every colour, outline included: the swaps of `accessories.py`, extended with the outline's tone.
- [x] **Step 3:** `python big.py --check`. Expected: exit 0.
- [x] **Step 4:** `python big.py <outdir>` writes three sheets at Discord's size (448 px wide cards): `hats.png` (10 hats on the 14 shapes), `held.png` (15 items, adult and
  baby, today's beside it), `colours.png` (every colour of every item that has some). Each item also on the place where it could vanish:
  what is white on `flocons`, what is red on `torii` and `velours`, the top hat on `nuit_etoilee`.
- [x] **Step 5:** Look at each drawing beside its name and icon. Fix what doesn't match or doesn't read.
- [x] **Step 6: Owner's decision** on the three sheets, all at once. Redraw and show again until kept. Verdicts and lessons go in `VERDICTS.md`.
- [x] **Step 7:** `python export.py big`, then all the checks. Expected: no failure. Look at a real card's frames 0, 6 and 14 (rest, breath, top of the hop).

---

### Task 5: Texts, version and release

- [x] **Step 1:** `art.md` (two drawings per hat and held item, the still, the table, the fallback), `cosmetics.md` (what a new accessory needs),
  `tools/plynling-art/README.md` (`big.py`, its rule of sizes, the `big` mode). No change to `/help`, `README.md` or the guide.
- [x] **Step 2:** Version `9.12.0`, or the next minor if something shipped first, and its changelog entry: "On its card, a Plynling's hats and the things it holds are
  bigger, and its lantern gives light."
- [x] **Step 3:** `dotnet build`, all the checks, `python big.py --check`. Expected: no new warning, no failure.
- [x] **Step 4:** One review of the whole branch by a fresh reviewer; one pass of fixes, each with a check that failed first.
- [ ] **Step 5: Owner.** On the dev guild, desktop and phone: a hat, something in each hand, a baby, a try-on in the shop, a visit (unchanged). Then commit,
  merge, push, update the Pi, and read `warm: 768x352 in N ms`. Above 800: the smaller format of the décors design, as a patch.
