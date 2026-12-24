# A bigger bow, flower and kanzashi — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** On a Plynling's card, the bow, the flower and the kanzashi are the bigger drawings the owner settled on, on the edge of the cap; everywhere else nothing changes.

**Architecture:** They join the bigger hats and held items of 9.12.0: drawings in Python, one still per shape and look in `big/`, moved by the
existing `motion.json`. The painter learns two things: an item on the cap follows the hat's row, and a black half-clear pixel is a shadow.

**Tech Stack:** Python 3 + Pillow (art), .NET 10, ImageSharp 3.1.12, `tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-24-plynling-bigger-head-items-design.md`

## Global Constraints

- Read first: `CLAUDE.md`, `docs/agents/plynling/art.md` (*Bigger on the card*), `tools/plynling-art/README.md`, `tools/plynling-art/VERDICTS.md`.
- Branch `plynling-bigger-head-items`, in the normal checkout (the settled drawings are in its git-ignored `tools/plynling-art/out/mock/settled.py`).
  **Commit, merge and push only on the owner's word.** `config.yaml` is not bumped before Task 3. Never add `docs/testing/`.
- Only looks with a `Backdrop` change. A visit, an event, the journal and the stats keep their pictures to the pixel.
- The drawings are the owner's pick: **transcribed by a script, never by eye or from memory**. A pixel that has to change is shown to the owner.
- 3 items × 4 colours × 2 sides = 24 looks; × 14 shapes = 336 stills; 1,498 in `big/` in all. Canvas 56×41 cells, 448×328 px.
- No stored key, price, name, style or wearing rule changes. No migration.
- The checks: `dotnet run --project tests/ProjectSYNCS.Checks -p:NuGetAudit=false`, with `-- only <Class>` for one section. If the shared `bin` is
  locked, build with `--artifacts-path tools/plynling-art/out/build` and check that the build succeeded before running its exe.

## Review Focus

- A frozen Plynling: the item takes the ice's tint, its shadow stays black, the frost star stays readable over it (Task 2).
- The adult Coprin when hungry, starving, sad, sick, asleep or frozen: its cap has another shape, and nothing moves sideways (Tasks 1 and 2).
- A lantern and a bow on the same card: light stays off the body while the shadow falls on it (Task 2).
- A hat, two items on the cap and an aura together, on the widest and the narrowest shape (Task 2).
- An adult with a bow and no hat, without a place: still the ordinary aura, not the tall one (Task 2).

## Files

| File | Change |
|---|---|
| `tools/plynling-art/big_head.py` | New: the three items' drawings, colours and places on the cap |
| `tools/plynling-art/big.py` | Takes them in: drawing, checks, sheets, the shadow |
| `ProjectSYNCS/Assets/Plynlings/big/` | 336 more stills |
| `ProjectSYNCS/Helpers/Plynling/PlynlingPainter.cs` | The hat's row for what is on the cap; the shadow |
| `tests/ProjectSYNCS.Checks/BigItemChecks.cs` | Section 93 |
| Notes, version | Task 3 |

---

### Task 1: The drawings

**Files:** Create `tools/plynling-art/big_head.py`; modify `tools/plynling-art/big.py`.

**Interfaces, produced:**
- `big_head.HEAD: dict[acc, dict[(size, side), (rows, (cx, cy))]]`, `size` « large » or « small », `side` « gauche » or « droite », (cx, cy) the cell laid on
  the cap's spot. The kanzashi has the same drawing under both sizes.
- `big_head.TONES: dict[acc, dict[colour, dict[letter, RGB]]]`: each item has its own letters, apart from `accessories.INKS`.
- `big_head.spot(content, acc, side) -> (x, y)`, from the **content** face's `Body`: `x` is the cap's edge **on row `y`, before the lift**, moved in by `INSET` (2; Mystique and Coprin 3, their babies 1, added after the review;
  Russule and Doré 4); `y` is `top + round((bottom - top) * 0.45)`, top and bottom over every cell of the cap, not `Body.cap_top`, which reads the
  middle only; minus `LIFT[("russule", "baby", "noeud")] = 2`.
- `big_head.small(sp, stage) -> bool`: a baby, or a Mystique, Coprin or Russule.
- `big_head.SHADOW = 71`: the alpha of the black cells one below, and one below and right of, each cell of the item that isn't the item's own.
- In `big.py`: `ON_CAP = HATS and HEAD together`, what follows the hat's row; `big_looks()` returns 107 looks.

- [ ] **Step 1:** In `big.py`, let `problems()` ask for the family `cap` too, and add two faults for these items, on the 8 faces and 16 frames:
  `over the face` (a solid cell in columns 12 to 19 and rows `eye` to `eye + 6` of that frame) and `off the cap` (under 40 % of its solid cells over the body).
- [ ] **Step 2:** `python big.py --check noeud fleur kanzashi`. Expected: exit 1, three lines `no drawing`.
- [ ] **Step 3:** Write a throwaway script that prints `HEAD` and `TONES` from `out/mock/settled.py` (`item(...)` for the bow and flower, `parts(side=…, edge=1, pin=1)` for
  the kanzashi), and paste its output into `big_head.py`. Then `spot`, `small`, and `_head` in `big.py`: its row is `spot`'s, plus how far that face's
  `rest.cap_top` is below the content face's. Read the content face once per shape (`lru_cache`): `_head` runs for every frame.
- [ ] **Step 4:** Throwaway comparison: for the 14 shapes × 24 looks, the solid cells of `still(...)` equal those of `settled.py`'s mock-up on a blank canvas.
  Expected: 0 different, apart from the baby Russule's 8 bows, which are the same two rows higher.
- [ ] **Step 5:** `onto()` follows the bot's rule: a black half-clear cell lands only where the picture is solid, any other only where it is nearly empty. `card()` moves `ON_CAP` by the hat's row.
- [ ] **Step 6:** `python big.py --check`. Expected: `ok`, for the hats and held items as well. A fault on an approved drawing: move it with `INSET` or `LIFT`, note
  which, and show it at the end; don't redraw it.
- [ ] **Step 7:** Sheets: `head.png` (the three on the 14 shapes; then with each of three hats, two at once, and on the 8 faces of the Coprin and the Cèpe). They
  join `colours.png`, with a place for each in `HOME`. Look at both at full size.

### Task 2: The bot

**Files:** Modify `PlynlingPainter.cs`, `BigItemChecks.cs`; create the 336 stills.

**Interfaces, consumed:** the stills of `python export.py big`, named `<shape>_<acc>_<colour>_<side>.webp`.

- [ ] **Step 1:** Section 93, before anything else changes. `Looks()` takes the category `Head`; 107 × 14 stills wanted; `Rows()` reads the `hat` row for it. New:
  - `ItMovesWithTheBody`: the bow on a starving Cèpe, the bow on a sick Coprin, the kanzashi on a hopping Russule baby, shown at more than 99 %; frozen, at more than 90 %, tinted;
  - `AShadowFallsOnTheCap`, for a bow on the Cèpe, content and frozen, against the same card without it: where the still is black and half clear, a solid pixel of the
    body becomes `Over(shadow, body)`, and any other pixel is unchanged; more than 500 px darken in all. Once more with a lantern in the right hand;
  - `MarksShowOverIt`: the kanzashi on a happy Rosé, the flower on a frozen Cèpe, both on the right;
  - `EverythingAtOnce`: top hat, bow on the left, kanzashi on the right, aura `bulles`, on the Cèpe and the Coprin baby;
  - `OnlyOnTheCard`: a bow and a flower without a place, and on a visit;
  - `TheAuraFitsTheHat`: an adult Amanite with a bow uses `amanite_content_bulles`.
- [ ] **Step 2:** `-- only BigItemChecks`. Expected: FAIL, 336 stills missing.
- [ ] **Step 3:** `python export.py big`. Expected: 1,498 stills, 112 faces. `git status` shows 336 new files in `big/` and **no modified one**, `motion.json` included.
- [ ] **Step 4:** `-- only BigItemChecks`. Expected: FAIL on the starving bow (it follows the held row) and on the shadow; not on missing stills.
- [ ] **Step 5:** In `PlynlingPainter`: `OnCap(item)`, category `Hat` or `Head`, picks `rows.Hat`; `IsHat` still picks the tall aura. `Pass.Still`: a half-clear pixel that is exactly
  black lands only where `o[i].A == 255`; any other as today. `Iced` leaves such a pixel black.
- [ ] **Step 6:** `-- only BigItemChecks`. Expected: PASS. Then plant two faults, one at a time (tint the shadow; let it fall on the place): each must fail. Take them out.
- [ ] **Step 7:** `-- only BackdropChecks,AirChecks,AccessoryArtChecks,AccessoryFitChecks`. Expected: PASS.

### Task 3: Speed, notes, version

- [ ] **Step 1:** Speed. `git archive main ProjectSYNCS/Assets/Plynlings` into `out/warm/`, a Release build's `ProjectSYNCS.dll` copied into its `bin`, then `pair.sh` with those two folders
  and the items `noeud-rose_gauche` and `kanzashi-sakura_droite`: 5 starts each, alternating. Expected: the new median at most 10 % above main's.
- [ ] **Step 2:** Notes. `art.md`: the section's title and first lines, 1,498 stills, the cap's row, the shadow rule, why the content face places them. `cosmetics.md`: a new hat,
  held **or cap** item needs its bigger drawing (`big_head.py`). `tools/plynling-art/README.md`: the new file and the counts. `VERDICTS.md`: what was picked and refused, and the lessons
  (two dark marks side by side read as eyes; beads under two petals read as legs; a drawing that works small may be the one to keep). Doc comments in the painter, `PlynlingMotion`,
  `big.py` and `export.py` that say « hats and held items ».
- [ ] **Step 3:** `config.yaml` to the next patch after `main`'s (9.15.1), `CHANGELOG.md`: one bullet.
- [ ] **Step 4:** At the same time: `python big.py --check`, `python air.py --check`, and `dotnet build` with 0 warnings; then the whole checks. Expected: `ok` twice, ALL CHECKS PASSED.
- [ ] **Step 5:** One fresh reviewer on the whole diff, with the spec, this plan and its Review Focus. Fix what is critical or important, test first; list the rest.
- [ ] **Step 6:** Cards drawn by the bot's own painter, sent to the owner: the three items on four caps, a starving, a frozen and a sick one, two at once with a hat. **Stop there**: the
  commit, the merge and the push are theirs to ask for.
