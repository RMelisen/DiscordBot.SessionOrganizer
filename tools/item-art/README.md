# Item icons

The icons of the collectibles, sets and cosmetics, and the traits and badges, drawn as text grids so a
tweak is an edit. **Every icon is 22×22** (the items since 2026-12, the owner's choice); only the
interface marks (`ui.<key>`) are 16×16.
They are exported to `ProjectSYNCS/Assets/Icons/<key>.png` and uploaded by the bot as its own
application emojis at startup (`ApplicationEmojiService`). The Champignons are a separate,
third-party pack in `Assets/Mushrooms/` — these icons are drawn in its palette (Pear36 plus eight of
the pack's colours) to match it.

- `palette.py` — the 47 colours, one character each (`.` transparent, `#` the outline): the pack's 44
  and three violets of our own (`H N Q`).
- `icons.py` — every icon, by key, in `GROUPS` (the batches).
  **22×22** is the size to draw at: at Discord's 22 px inline size that is one art pixel per screen
  pixel, where a 16×16 icon gets stretched unevenly. Only the mushroom pack is fixed at 16×16.
  `outlined()` wraps a fill in the outline; `+` in a fill is a thin line (a
  handle, a leg, a cord) drawn in the outline colour without an outline of its own.
  Plynling traits (`trait.<key>`) are CK3-style tiles: `tile(kind, …)` draws the frame, its rim and
  background giving the kind (enfance gold on wine, personnalité bronze on teal, coping silver on
  slate), and only the symbol is drawn — up to 16×16, in `TRAIT_SYMBOLS`; `TRAITS` lists them by
  batch. The symbol is an object, or an animal drawn as the animal: a face put on a thing is an emoji,
  and the owner doesn't want those (2026-12-23). Badges (`badge.<key>`): `shield(tier, …)` draws a heater shield whose rim and field give the tier (bronze to diamond,
  plus moment and secret), and only the subject is drawn — up to 16×16. A set badge's subject is a
  smaller drawing of the set's icon, in `SET_BADGE_SUBJECTS`. A member badge's subject is in `MEMBER_BADGE_SUBJECTS` under its `MemberBadges` key;
  paliers get all five tiers, moments and secrets one shield each.
  Plynling badges (`plbadge.<palier>_<tier>`, `plbadge.<moment>`) are the creature's, not the
  member's, so they get a frame of their own: `rosette(tier, …)`, a prize rosette with two ribbon
  tails (`ROSETTE`), in the same `SHIELD_TIERS` colours. Their subject is at most 8×8 before its
  outline, so a ring of the medallion shows round it; they are in `PL_BADGE_SUBJECTS`, sheets
  `plynling_badges_paliers` and `plynling_badges_moments`.
- `export.py [group…]` — writes the PNGs and `out/sheet_<group>.html`, which shows each icon at
  8 px per art pixel, at 22 px (Discord's inline emoji size) beside the Unicode it replaces and a
  mushroom. Icons are exported ×4 (88 px, an exact multiple of the 44 px the CDN serves inline
  emojis at), interface marks ×8 (128 px).
- Interface marks (`ui.<key>`, `UiIcons`): 16×16, e.g. the small check drawn small on purpose.
- `check.py` — grid shape, palette, a 1-pixel `#272736` outline wherever the drawing meets air,
  nothing on the frame's edge, and an exact ×4 (or ×8) export.
- `lint.py` — advisory, like the Plynlings' linter: how an icon *reads*, in palette letters and
  grid cells. `python lint.py` is a table of every icon and frame with a finding; name groups,
  keys or patterns (`badges_paliers`, `col.galet`, `'badge.voice_*'`) for each finding's cells,
  `--grid` for the grid with row and column numbers. A badge or trait is linted on its subject
  alone (the cells that differ from its frame); each frame's shape once per family and its
  colours once per tier (`--frames`); a subject drawn the same on several icons is one row
  (`+4 alike`). It flags: more than 7 colours (outline aside); **twins** that touch (`a`/`A`,
  `M`/`n`, `q`/`v`… within ΔE 7, so the line between them vanishes at 22 px); **specks** (not
  glints, `#` holes, diagonal strokes or dot patterns); **crumbs** of 1–2 pixels; **jaggies** on
  all four edges of the silhouette (flat shoulders aside); **thick** 2×2 outline on the
  silhouette (inner doubled lines are separators); **dark** edges, a stretch of `k`, `T` or
  `u` just inside the outline, which Discord's dark theme (#313338, ΔE 8.8 from the outline)
  swallows; **pillow** shading, a part wrapped in one darker colour on every side instead of lit
  from the top left; and **bands**, two 1-pixel strips stacked along the outline, a contour map
  instead of light and shadow (frames' bevels are left out; the agate's rings are on purpose).
  Exit code 0 unless `--fail`. The shape checks live in `tools/pixel-checks/`, shared
  with `plynling-art/lint.py`.
- `overrides/<key>.png` — a hand-edited grid at the key's size that replaces its grid (same checks).
- `sheet.py <groups|keys>` — the review sheet as PNG in `out/review/`, the one Claude can look at
  (it reads pictures, not the HTML sheets): each icon at 8 px per art pixel with a grid, then as
  Discord shows it inline — 1x and 2x on the dark theme, 1x on the light one, simulated and
  magnified — then its committed version (HEAD) when it changed. A strip on top shows the page at
  1x after a mushroom, to judge the set as a set. `--drafts` shows `drafts.py` instead.
- `blind.py <groups|keys>` — the blind-read test: the icons shuffled and numbered at 2x and 1x on
  the dark theme, no names (`out/blind/<name>.png`); `--key <name>` prints the answers.
  `--drafts <group>` tests every draft among the group's icons that have none. `lint.py --drafts
  [keys]` lints the drafts.
- `solids.py` — drafting an **object** from a 3D model: balls, limbs and crystals placed and turned,
  rendered to a 22×22 grid with its light, overlaps and outline, then finished by hand. What it does
  well and badly is at the top of the file.
- `shapes.py` — for flat things seen face on, drafting from shapes: `Fill(w, h)` takes ellipses, boxes, polygons and hand-drawn
  silhouettes (`blob`), each with a colour ramp (`RAMPS`, light to dark along a hue), shaded by its
  form (sphere, dome, cylinder, flat) from the top-left light, each colour taking its share of the
  shape (`SHARES`). A later part gets a `#` rim where it meets an earlier one; `line`, `put` and
  `overlay` are for the hand finish. `python shapes.py` prints a demo.
- `drafts.py` — variants waiting for a pick, `draft(key, label, *rows)`, never exported;
  `python drafts.py <key> <label>` prints one as rows to paste into `icons.py`.
- `measure.py [groups|keys] [--each] [--pack]` — how icons are drawn, in numbers (colours, box,
  coverage, outline share, lit share, lightness and contrast, where the light sits, rim against
  inside), the mushroom pack first, then each group: a style target to compare against.
- `VERDICTS.md` — what was judged and why: the owner's picks, the blind reader's misses, and the
  lesson of each. Read it before drafting.

## The review loop

How an icon gets drawn or redrawn. No icon is judged from its text grid alone:

1. Read `VERDICTS.md` and the style rules below.
2. Draft in `drafts.py`: an object from a `solids.py` model at its best angle (render a few poses and
   compare), a flat thing from `shapes.py`; then finish by hand. If the current icon misreads, change
   its idea, not its shading.
3. `python sheet.py --drafts` and **look at the PNG**, the 1x dark column first. Fix, look again.
4. Blind read: `python blind.py <group>`, then give the picture to a fresh subagent with only what
   a member would know ("insects found on a walk") and the rule not to open any other
   file. It names each number and says how sure it is. Score it with `--key`: an icon named wrong
   or only guessed goes back to step 2.
5. The owner picks among the variants on the drafts sheet. The chosen rows go into `icons.py`
   (`python drafts.py <key> <label>`), its drafts leave `drafts.py`, and the verdict — which won,
   why the others lost — goes into `VERDICTS.md`.
6. `python lint.py <keys>`, `python export.py <group>`, `python check.py`, and a revision in
   `ItemEmojis.Revisions` for an icon that was already uploaded.

## Style

Light from the top left, 4–7 colours (an insect with wings takes 9), the object filling the frame but
for its edge cells, rarity in glints (`y`, `w`) rather than borders.

**Draw an object, not a sign**: turned, one part in front of another, with a big lit side. The first
icons faced the viewer, flat and symmetrical, and that is what made them weak beside the mushrooms.

**The pack's numbers** (`measure.py`, 2026-12: medians of its 30 icons, against the garden
produce's 24, since dropped). It fills **14×14** and covers **52 %** of the frame (produce: 13×13 and 43 %, so
ours look small and thin beside a mushroom). Its lightest colour covers **about 20 %** of the fill,
a lit side and not just a glint (produce: 8 %). Its lightness spans **62 L\*** (produce: 50, less
contrast, muddier at 22 px). Its rims are **no darker** than inside: it shades by part (a cap
against its stem, gills under a cap), not by darkening round the outline.

- **The outline stays one dark colour.** The mushroom pack outlines in `#` alone (all but one of
  its edge pixels), so coloured outlines would set these icons apart from it.
- **The silhouette must say what it is at 22 px**, before any shading: judge the 22 px column of
  the sheet first. A round blob with dots on it reads as nothing.
- **Separate the parts with inner `#` lines or gaps** — petals, a cap from its body, a thumb from
  the hand. Gaps in a fill become outline, which is what makes five petals read as five.
- **Shade along a hue ramp, not one colour darker**: yellow → orange → red-brown (`y a o R`),
  red → crimson → plum (`E c r z`), green → teal (`l L t T`), blue → violet (`B b P`).

**An uploaded emoji is never replaced**: to change a committed icon, give it a revision in
`ItemEmojis.Revisions` (its emoji name gains `_v2`, so the bot uploads it on its own), or for a
whole family change its emoji prefix there (the traits went `tr_` → `tr2_` when redrawn at
22×22). The old emojis are left unused, to delete in the developer portal.
