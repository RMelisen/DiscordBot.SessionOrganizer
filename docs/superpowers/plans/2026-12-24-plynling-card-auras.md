# Auras that fill the place — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On a Plynling's card, its aura fills the place and the place answers, in its light, on its ground or both; everywhere else nothing changes.

**Architecture:** `tools/plynling-art/air.py` draws each aura once for the whole place, one pixel a cell, and works out each light. `export.py air`
writes the 13 loops and one table. For a look with a place, `PlynlingPainter` recolours the place, lays the loop on it, then the finished
Plynling. Without a loop it draws today's aura round the body; without a table it leaves the light alone.

**Tech Stack:** Python 3 + Pillow (art), .NET 10, ImageSharp 3.1.12, `tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-24-plynling-card-auras-design.md`

## Global Constraints

- Read first: `CLAUDE.md`, `docs/agents/plynling/art.md`, `tools/plynling-art/README.md` (*The places*), `tools/plynling-art/VERDICTS.md`.
- Branch `plynling-card-auras`, in the normal checkout (the mock-ups are in its git-ignored `tools/plynling-art/out/mock/`: `auras3.py`, `rain.py`,
  `light.py`, `lightfair.py`). **Commit, push and merge only on the owner's word.** `config.yaml` is not bumped before Task 5. Never add `docs/testing/`.
- Only looks with a `Backdrop` change. A visit, an event, the journal and the stats keep their pictures to the pixel, the rain's clouds included.
- 24 places, 13 auras, 14 shapes. The place is 96×44 cells of 8 px, 16 frames of 125 ms.
- The rain has **no clouds**. Nothing crosses the picture sideways: a falling or rising thing sways by 2 cells at most, and the koï keep to small ovals.
- Nothing passes in front of the Plynling, and it keeps its own colours. What lies still on the ground stays in columns 28 to 68, from row 36 down.
- No flash: the picture's average light moves by 2 % at most from one frame to the next.
- Big particles only at the sides (columns 0 to 14 and 81 to 95), clear of the mood marks at the cap's right.
- No stored key, price, name or wearing rule changes. No migration.
- The checks: `dotnet run --project tests/ProjectSYNCS.Checks -p:NuGetAudit=false`, with `-- only <Class>` for one section.

## Review Focus

- An aura without its loop, a missing or partly broken table, a loop of another length: the card still goes out, wide (Task 3).
- A thème without its place, which stands in the clearing: the clearing's lights, not none (Task 3).
- A lantern in hand at night: its light shows over the darkened place, and still never on the body (Task 3).
- A frozen or sick Plynling that owns an aura: the place in its own light, nothing in the air (Task 3).
- An adult in a hat on a visit: the small picture still takes its tall aura, now that no card does (Task 3).

## Files

| File | Change |
|---|---|
| `tools/plynling-art/air.py` | New: the auras of a place, their lights, their checks and sheets |
| `tools/plynling-art/places/*.py` | Each file gains `LIT`: the colours that stay lit in each of its places |
| `tools/plynling-art/export.py` | `air` mode, also run by `layers` |
| `ProjectSYNCS/Assets/Plynlings/air/` | New: 13 loops and `lights.json` |
| `ProjectSYNCS/Helpers/Plynling/PlynlingLights.cs` | New: reads the table |
| `ProjectSYNCS/Helpers/Plynling/PlynlingPainter.cs` | Recolours the place and lays the loop on it |
| `tests/ProjectSYNCS.Checks/AirChecks.cs` | New: section 94, registered in `Program.cs` |
| `tests/ProjectSYNCS.Checks/BackdropChecks.cs`, `BigItemChecks.cs` | The two checks that expect the aura last |

---

### Task 1: The light

**Files:** Create `tools/plynling-art/air.py`; modify `places/*.py`, `places/__init__.py`.

**Interfaces, produced:**
- `places.LIT: dict[str, tuple[RGB, ...]]`, one entry per place, `()` when it has no light.
- `air.LIGHT: dict[str, RGB]` for the 8 auras that change it: `lucioles` and `etoiles_filantes` (night), `averse` (grey), `eclairs` (storm), `koi` (water),
  `flocons` (cold), `feuilles` (gold), `coeurs` (rose). First values: `LIGHTS` in `out/mock/lightcheck.py`.
- `air.TAKES: dict[(place, aura), float]`, the exceptions. The usual share is `min(1, max(0, (average light − 62) / 50))`, the average over frame 0.
- `air.multipliers(place, aura) -> (r, g, b)`: `round(256 * (1 − share + share * colour / 255))`, each 0 to 256.
- `air.relit(im, place, aura) -> Image`: every cell `v * m >> 8`, a colour of `LIT[place]` left as it is. **The bot uses the same integers.**

- [ ] **Step 1:** `air.py --check` with three faults, run over a pool of processes:
  - `no lights declared`: a place missing from `LIT`; `never used`: a colour of `LIT` in none of its 16 frames;
  - `lost in the light`: more than 15 % of a shape's outline lost, for the 24 places × 8 lights × 14 shapes, on frames 0 and 8. An edge is lost when neither it nor
    the cell just inside it is ΔE 20 or more from what is behind (`lost` in `out/mock/lightfair.py`).
- [ ] **Step 2:** Run it. Expected: exit 1, `no lights declared` for the 24 places.
- [ ] **Step 3:** Declare `LIT` in each place's file, reading its drawing: moon, sun, stars, flames, lamps, windows, the aurora, glowing mushrooms. Never sand, petals or leaves.
- [ ] **Step 4:** Run it. Expected: only `lost in the light`, on about 15 pairs of place and light (the desert, the velvet stage and the undergrowth first).
- [ ] **Step 5:** Tune `LIGHT`, then `TAKES` for what remains. Expected: exit 0. A share under 0.4 means the light's colour is wrong for that place: say so in the ledger.
- [ ] **Step 6:** `python air.py --lights <file>` draws the 24 places in the 8 lights. Look at all of them: lamps lit, places recognisable.

---

### Task 2: Four auras, exported

**Files:** Modify `air.py`, `export.py`; create `tests/ProjectSYNCS.Checks/AirChecks.cs`; modify `Program.cs` (section 94).

**Interfaces, produced:**
- `air.AIR: dict[str, Callable[[Air, int], None]]`, by the aura's key; `Air` is a transparent 96×44 canvas with `put(x, y, colour, alpha=255)` and `stamp(rows, x, y, inks, alpha=255)`.
- `air.falling(columns, copies, size, sway, rise=False)`: particles that close over 16 frames; refuses a sway over 2.
- `air/<aura>.webp` (96×44, lossless, 16 frames of 125 ms) and `air/lights.json`:
  `{"places": {"foret": {"lit": ["ffe9a0"], "lights": {"lucioles": [104, 118, 177]}}}}`.

- [ ] **Step 1: Failing checks** in `AirChecks`:
  - `EveryAuraHasItsAir`: every aura of `CosmeticCatalog.InSlot(CosmeticSlot.Aura)` has its file, 96×44, 16 ticks; no other file but `lights.json`.
  - `TheTableIsWhole`: exactly the 24 places; each with the same 8 lights; three multipliers of 0 to 256 each; `lit` all six-digit hex.
- [ ] **Step 2:** `-- only AirChecks`. Expected: both fail, on 13 files and the table.
- [ ] **Step 3:** Four more faults in `air.py --check`: `doesn't loop` (frame 16 differs from frame 0), `lies outside the middle` (a cell of alpha 128 or more, the
  same on all 16 frames, outside columns 28 to 68 or above row 36), `flashes` (over 2 % between two frames, on any place), `no drawing`.
- [ ] **Step 4:** Draw `bulles`, `petales`, `lucioles`, `averse` properly, from `auras3.py` and `rain.py`. To fix from the mock-up: bubbles on the ground that look like flowers,
  petals that hide the path, rain drops all alike.
- [ ] **Step 5:** `export.py air`: empties `air/`, writes the loops and the table; `export_layers()` calls it.
- [ ] **Step 6:** Run both checks. Expected: only the nine other auras missing.

---

### Task 3: The painter — **owner's look at the four**

**Files:** Create `PlynlingLights.cs`; modify `PlynlingPainter.cs`, `AirChecks.cs`, `BackdropChecks.cs`, `BigItemChecks.cs`.

**Interfaces, produced:**

```csharp
internal sealed record PlynlingLights(IReadOnlyDictionary<string, PlynlingLights.Place> Places)
{
    internal sealed record Place(IReadOnlySet<Rgba32> Lit, IReadOnlyDictionary<string, int[]> Lights);
    internal static PlynlingLights? Load(string root);   // kept for the last root; null when missing or not whole, said once in the painter's Log
}
```

- [ ] **Step 1: Time it as it is**, in Release: `tools/plynling-art/out/warm`, five fresh starts, the four auras on `prairie`, `foret`, `ocean`, `royal`. Note the median.
- [ ] **Step 2: Failing checks** in `AirChecks`, on looks in a place:
  - `ThePlaceAnswers`: rebuilt from the files, apart from the painter, for a Cèpe with `lucioles` in `foret`, a baby Amanite with `averse` in `jardin_bambou`, a Rosé with
    `bulles` in `plage`: every pixel where the Plynling's own picture is empty is the place's, relit, under the loop's. In `jardin_bambou`, some lit cells kept their colour.
  - `NothingInFront`: every solid pixel of the Plynling, hat and held items included, is there.
  - `NoLoopIsTodaysAura` and `NoTableIsItsOwnLight`: from a folder of their own (`Without` in `BigItemChecks`), with a missing, cut and partly wrong table.
  - `AnUnknownPlaceIsLitLikeTheClearing`; `TheLanternLightsTheNight` (more than 50 000 px brighter than without it, none on the body).
  - `OnlyOnTheCard`: without a place, and on a visit, the picture is `Compose` with today's `aura/` layer, the tall one for an adult in a hat.
- [ ] **Step 3:** `-- only AirChecks`. Expected: they fail (today's aura is on the card), `OnlyOnTheCard` passes.
- [ ] **Step 4: The painter.**
  - `Paint`: with a place and an `air/` file, `Compose` gets no aura, and `OnBackdrop` gets the loop, the place's `Lit` and its multipliers.
  - `OnBackdrop`: after copying a tick of the place, for each cell not wholly under the Plynling: `v * m >> 8` unless lit, then `Over` with the loop's pixel, written to its
    8×8 block. Done on the copy, so no second set of frames is held.
  - The place's key is that of the file really used (`DefaultBackdrop` when the thème has none).
- [ ] **Step 5:** `ThePlaceGoesUnder` loses its aura; `TheAuraFitsTheHat` runs on looks without a place.
- [ ] **Step 6:** `-- only AirChecks,BackdropChecks,BigItemChecks,PaintChecks,AuraChecks`. Expected: no failure but the nine missing loops.
- [ ] **Step 7: Time it again**, as in step 1, then every pair of place and aura once, for the ten slowest. Expected: the median at most 10 % more. Over: fewer cells change per frame.
- [ ] **Step 8: Owner's look.** `python air.py <outdir> [aura…]` writes one moving picture per aura: a species in the clearing, one in the place that suits it, a baby in a hard one,
  a dressed one. Send the four. Redraw until kept.

---

### Task 4: The nine others — **owner's look**

**Files:** Modify `air.py`, `VERDICTS.md`.

- [ ] **Step 1:** Draw `scintillements`, `flocons`, `feuilles`, `mouches`, `confettis`, `eclairs`, `etoiles_filantes`, `koi`, `coeurs`, by the spec's table and what the owner said of
  the first four. Look at each aura's shop icon first (`Assets/Icons/cos.aura.<key>.png`).
- [ ] **Step 2:** `python air.py --check`. Expected: exit 0. `eclairs`: one bolt at a time, never over the whole picture.
- [ ] **Step 3:** Look at each one moving, on a place that already has the same thing (`flocons` on `flocons`, `feuilles` on `feuilles_mortes`): it must still be noticed.
- [ ] **Step 4: Owner's look**: the 13 moving pictures and the sheet of lights. Redraw until kept. Verdicts and lessons go in `VERDICTS.md`.
- [ ] **Step 5:** `python export.py air`, then all the checks. Expected: no failure.

---

### Task 5: Texts, version and release

- [ ] **Step 1:** `art.md` (the order on a card, `air/`, the table, the fallbacks), `cosmetics.md` (what a new aura and a new thème need), `tools/plynling-art/README.md` (`air.py`, `LIT`, the
  `air` mode). No change to `/help`, `README.md` or the guide.
- [ ] **Step 2:** Version `9.13.0`, or the next minor if something shipped first, and its changelog entry: "On its card, a Plynling's aura fills the whole place, and the
  place answers: night falls for the fireflies, rain leaves puddles, petals cover the ground."
- [ ] **Step 3:** `dotnet build`, all the checks, `python air.py --check`, `python big.py --check`. Expected: no new warning, no failure.
- [ ] **Step 4:** One review of the whole branch by a fresh reviewer; one pass of fixes, each with a check that failed first.
- [ ] **Step 5: Owner.** On the dev guild, desktop and phone: an aura in the clearing, one on a dark thème, a lantern with the fireflies, a try-on in the shop, a visit
  (unchanged). Then commit, merge, push, update the Pi, and read `warm: 768x352 in N ms`.
