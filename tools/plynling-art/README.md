# Plynling art

Placeholder pixel art for the Plynlings, drawn by code so a tweak is an edit, not a redraw.

- `common.py` — palettes, the six species, the pixel grid, the shared outline pass.
- `sprites.py` — the face and mood extras every Plynling shares, and `build()`, which hands each
  species to its own drawing.
- `species.py` — one silhouette per species, each in six moods (happy, content, sad, hungry,
  starving, frozen): the Cèpe as it always was, a fly-agaric Amanite with its skirt, a button-capped
  Rosé, a flat-capped Russule, a Mycena bell on a spindle stem, a chanterelle funnel, and a Coprin
  (shaggy ink cap): a shaded, flaring bell whose rim melts into ink through pink and grey — the
  hungrier it is, the more (`COPRIN_INK`) — with a falling ink drop as its idle touch. The face is
  clipped to each body; sweat drops and frost are measured from the model, not from fixed spots.
  `stem` in `common.SPECIES` gives a species its own stem ramp (the Mycena's lavender, the
  chanterelle's gold); the others use `STEM`. A ramp of its own, not `STEM` leaned toward a colour:
  a lean squeezes the steps to ΔE 3–5 apart and the shading disappears.
  `finish()` gives every species the same finish: `overhang_shadow` darkens the body rows under a
  cap or a skirt, and `lit_outline` lightens the cap's outline on the lit upper left (switches
  `OVERHANG_SHADOW`, `LIT_OUTLINE`). The Coprin shades itself (`cast_shadow`, `selout`) and sets
  `g.shaded`; the Doré opts out of the shadow (`overhang=False`), which would cut its funnel's fade.
  The Amanite's skirt hangs in folds with a scalloped hem (`skirt`, shared by adult and baby), and
  its cap has a crescent highlight and raised spots (`AMANITE_POLISH`).
- `motion.py` — the idle loop every Plynling shares: 16 frames of 125 ms (2 s). `pose(sp, state, f)`
  says where everything sits on frame f: the breath, the blink, each mood's touch (hop, tear,
  sweat, shudder, frost star) and each species' own (the Cèpe's cap widens, the Amanite's skirt
  billows and drapes, the Rosé's cap puffs, the Russule's plate tips, the Mycena's glow pulses,
  the Doré's rim ripples). **Nothing moves side to side** — every motion is up and down, or in
  place; the side-to-side versions were tried and rejected. Frame 0 is always the rest pose.
- **Life stages:** `sprites.build(..., stage=)` takes `"baby"`, `"teen"`, `"adult"` or `"elder"`,
  but only the baby has its own art (ado and ancien were prototyped and dropped: they wear the
  adult). Only species in `STAGED` (`export.py`) draw a baby — today all seven mushrooms, each
  through its own hand-drawn `<species>_baby` in `species.py`: a smaller cap of its own shape
  over the shared baby frame (body rows 20–28 with no feet, cap ending at row 18, face 3 rows
  low). Shrinking the adult drawing instead was tried and read too little like a baby. A new
  species needs its own baby function before it joins `STAGED`, which must match
  `PlynlingArt.StagedSpecies`. The adult file
  keeps its stage-less name (`plynling_cepe_happy_v3.webp`); the baby inserts the stage
  (`plynling_cepe_baby_happy_v3.webp`). Adding a species' baby adds files and changes none, so
  it needs no `ART_VERSION` bump.
- **The angry face** (`angry`) is a visit face only — the bot never shows it on a Plynling's own
  card. Brows in a V, narrowed eyes, a tight frown, flushed cheeks, and a red 💢 that pulses in
  place, with two short vertical stomps per loop. The 💢 is placed from the drawing itself
  (`sprites.cap_corner`: the solid pixel furthest up and to the right), so it sits on the cap's
  top-right shoulder for every species and every stage, and follows the head on every frame; a
  narrow round cap puts that corner near the top, so the Mycena and the Coprin nudge it with
  `anger_nudge` in `common.SPECIES`. Its 14 files (7 adults, 7 babies) were added without a
  version bump — they are new filenames, and every existing file re-exports byte-identical.
- **The sick face** (`sick`) is a card face only: heavy lids with bags, a queasy wavy mouth, a
  greenish flush instead of the pink, a green tint over the whole Plynling, a sliding fever sweat
  drop and a fever shiver (the starving shudder: in place, never sideways). 14 files, added without
  a version bump.
- **The dirt** (`dirt.py`, `build(..., dirty=True)`, `plynling_<species>[_baby]_<face>_dirty_v7.webp`,
  98 files) marks a « sale » Plynling on its card, for the living faces in `DIRTY_STATES` — not
  frozen (the ice covers it), not angry and not the visit pictures. A brownish grime tint, mud on the
  cap, a streak and splashes on the body — painted on the model *before* the face, so the face is
  always on top — three stink wisps rising beside the left flank, and a fly. The fly's spot is
  searched for once per animation on its rest pose, with room for the breath, the hop and the
  Russule's tipping cap, and outside the starving cold sweat; it is drawn before the wisps so they go
  round it. Everything is placed from the drawing, so it fits every species and stage. Added
  without a version bump.
- **Visit pictures** (`plynling_<species>[_baby]_<face>_visit_v7.webp`, 56 files: happy, content, sad
  and angry, adults and babies) are the same animation on a larger transparent canvas
  (`VISIT_CANVAS = 40` cells against the sprite's 32, so the sprite fills 80 % of its tile; still
  whole-pixel scaling, so the pixel art stays sharp). A visit shows two Plynlings side by side in a
  gallery and Discord stretches each to half the message width, which can't be shrunk from the
  bot — so the sprite is shrunk inside its picture. Change `VISIT_CANVAS` and re-export to make
  them smaller or larger. Added without a version bump, like the angry faces.
- `accessories.py` — the 39 cosmetic accessories, drawn on the Plynling's own picture. Each has a
  family that says where it sits — a hat on the cap (couronne, haut-de-forme, casquette, chapeau de paille, bonnet, couronne de fleurs, chapeau chinois, bonnet de nuit, chapeau-champignon, the auréole floating two rows over the cap with a faint glow, and the sugegasa, drawn by code and sized from each cap), on the cap
  (nœud, fleur, kanzashi), on the eyes (lunettes, monocle, lunettes en cœur, cache-œil), at the neck (écharpe, collier, médaillon), on the hands, or held in a
  hand, the left by default (the heart, the sweat and the « z » are on the right) — and is placed from the drawing
  itself on every frame (the cap's real top, the first stem row under it, the arms), so one drawing
  fits every species and stage and follows the breath and the hop. Some come in **styles** the player
  picks: colours (nœud, fleur, écharpe, casquette, ballon, moufles, bonnet, éventail, tulipe, glace, sucette, lanterne, bonnet de nuit, lunettes en cœur, nœud papillon, haut-de-forme's ribbon, kanzashi — mostly swaps of the drawing's tones; `python accessories.py <outdir>` also writes `colours_held/head/winter.png`, every colour of them on all 14 shapes) and a place at the neck (haut,
  bas); the first of each is the default, and the names must match `AccessoryStyles` in the bot. **Sides:** nœud, fleur and every held item also carry a side as the last style part (`rose_gauche`, `blanche_droite`, `rouge_gauche` for the ballon, a bare `gauche`/`droite` for the other held items); the default side comes first (nœud and held items gauche, fleur droite) and draws exactly as before. The other side mirrors the drawing (`on_cap` flips `at` and the centre; `held` stamps mirrored with its grip just outside `hand_r`). `file_style` names a style without its default side (`noeud rose`), only the other side shows (`noeud rose_droite`). `python accessories.py <outdir>` also writes `accessories_sides.png` (every switched side on all 14 shapes, content and happy). An
  adult's cap reaches the top of its picture, so an adult in a hat is drawn on a 40 px canvas
  (`HAT_CANVAS`, the Plynling at 80 %); `HAT_SETTLE` sinks the hat a row into some caps. The accessory
  stays clean on a muddy Plynling and takes the ice tint on a frozen one. Every placement and colour
  was approved by the owner species by species — redraw through the preview sheets
  (`python accessories.py <outdir>`) and show them before exporting.
- `big.py`, `big_head.py` — the hats, the held items and what is worn on the cap again, bigger, for the card alone. See *Bigger on the card* below.
- `auras.py` — the 13 cosmetic auras, animated around the Plynling over the 16-frame loop (Petits cœurs, hearts rising and fading at the sides, and Gouttes de pluie, two rain clouds raining to the foot, came in 8.21.0; the
  later five: Mouches, Confettis, Éclairs, Étoiles filantes, and Carpes koï — three small side-view
  koï drifting round flat ovals beside the stem, a faint ripple trailing; the first six:
  Scintillements (twinkling stars, the look the rarer species lost in v5), Bulles (bubbles rising and
  popping, two of three on the left, away from the mood marks), Pétales (petals falling along the
  sides), and the seasonal three: Lucioles (fireflies wandering in little figures of eight, glowing
  and going out), Feuilles mortes (orange, red and gold leaves swinging wide as they fall, flipping
  edge-on) and Flocons (snowflakes falling at the sides, the big ones turning)). They exist only as
  layers. Drawn last, over the plain or dressed frame, **only on empty pixels** (or the faint ground
  shadow), so a particle never covers the body, the face or an accessory; placed from the body's box at
  rest, so it fits every shape and doesn't breathe with it; around the body on the hat canvas too. Only on
  `AURA_STATES` (happy, content, sad, hungry, starving, sleeping) — must match `AuraMoods` in the bot.
  Approved by the owner on the preview sheets (`python auras.py <outdir>`: faces, accessories, and an
  animated WebP per aura) — redraw through them.
- `air.py`, `air_auras.py` — the 13 auras again, filling the place on a card: the light, the checks and the sheets in the first, the
  drawings in the second. See *Auras that fill the place* below.
- `memorials.py` — the five memorial tiers (cairn → statue), each carrying the species' accent colour.
- `places/` — the places a Plynling stands in on its card (« décors »), one file per theme, one function of the
  frame per place; `backdrops.py` checks and previews them. See *The places* below.
- `source/` — the eight food sprites (16×16, hand-drawn; the garden's carotte, pomme, miel and œufs came later, at v7, new filenames, no bump), exported as-is. `python export.py foods` writes them alone, deleting nothing.
- `export.py` — renders all 319 files into `assets/plynlings/` (256×256, and 320×320 for the 56 `_visit` ones): the 224 living sprites as
  looping, lossless animated WebP (so the soft shadow and the Mycena's halo keep their partial
  transparency), the memorials and foods as PNG. Pillow merges identical consecutive frames into
  one longer frame, so a file holds fewer than 16 frames while still lasting 2 s. Dressed pictures
  are not exported: the bot draws them from the layers (below). The pre-rendered
  `_with_`/`_aura_` files were retired on 2026-11-25.

Requires Python 3 and Pillow. Run from this folder: `python export.py` (everything, after deleting the
old files), `python export.py layers` (the layers only), `python export.py backdrops` (among the layers, only the places and
the graves), `python export.py big` (among the layers, only the card's bigger hats, held items and cap items) or `python export.py air` (among
the layers, only the auras that fill a card's place, and their lights).

**Changing the art:** bump `ART_VERSION` in `export.py` **and** `PlynlingArt.Version` in the
bot, re-export, commit, push. The bot links to GitHub raw URLs on `main`, and Discord caches
images by URL — a new version must be a new filename, never an overwrite. The art is at **v7**
(v3 the idle animation; v5 dropped the sparkles the Mycena, the Doré (Girolle) and the Coprin wore from the
retired rarity tiers — no species is drawn as rarer than another; v7 the repass with `lint.py` and the
palette lock, every species redrawn). Frame 0 of every loop is the
still, so a client that cannot animate WebP shows a picture that makes sense. A new species'
drawing function must take `frame` and route through `finish` with its pose, or it will not move.

**Redrawing one species** without renaming everything: add it to `REDRAWN` in `export.py` **and**
`PlynlingArt.Redrawn` in the bot with the next version (9; all seven are at 8, for the content face's small flat « ω »),
then `python export.py redraw <species>` and `python export.py layers`. Its bare and visit pictures get
new names (the bot links those); its old bare files stay for posted messages. A full `python export.py` deletes the superseded bare files.

## Layers for runtime drawing

`python export.py layers` writes `ProjectSYNCS/Assets/Plynlings/` (deleted first; about 19 000 files, 15 MB, a minute and a half on half the cores), the pictures the bot lays over each other instead of reading a pre-dressed file: `base/<shape>_<face>[_dirty]`, `acc/<shape>_<face>_<acc>[_<full style>]` (clean faces only: dirty shares the clean layer), `aura/<shape>_<face>_<aura>[_tall]` (raw, unmasked particles; `_tall` is the 320 px hat canvas, adults only) and `marks/<shape>_<face>` (heart, sweat, « z », frost; no file for content and sad). Every file is an 8x lossless loop on the shared 125 ms timing, its layers sitting at the foot of the largest canvas in play. `sprites.marks()` draws the mood extras alone.

Two more folders, written by `export_backdrops` and also alone by `python export.py backdrops`: `backdrop/<place>` (768×352,
opaque) and `memorial/<species>_<tier>` (the graves of `memorials.py`, still). A third, by `export_big` and alone by `python export.py big`:
`big/<shape>_<acc>[_<full style>]` (448×328, still) and `big/motion.json`, how each face moves them. A fourth, by `export_air` and alone by
`python export.py air`: `air/<aura>` (96×44, one pixel a cell, a loop) and `air/lights.json`, what each does to the light of each place.

## The places

A card shows its Plynling standing in a place: `clairiere` by default, else its thème's own, under the thème's key. The bot
lays the aura, then the finished Plynling, over the place, so a place is drawn alone, with nothing of either in it.

- **The canvas** is 96×44 cells, every one opaque, 16 frames. The Plynling's 32×32 picture sits at column 32, row 9, its foot on row 40;
  a hat's 40-cell canvas is centred on the same foot. The ground covers columns 28 to 68 from row 36 down.
- **The middle is quiet**: mid tones, large flat shapes, no small detail behind the cap or the face. What tells the place apart goes in the
  sides, and is recognised in one look. Light comes from the upper left, like on the sprites.
- **It has depth**, or the Plynling looks pasted on a card (`places/depth.py`). The horizon is well above the foot (rows 20 to 24), and the
  ground runs to it: `ground` shrinks and pales its patches with distance. Every solid thing is lit from the upper left (`ball`, `pillar`,
  `tone` over a ramp of five colours or so) and drops a shadow (`shade`). The same thing comes back at three sizes or more, the farthest
  seen through `haze`, and something close to us is cut by the frame. One line leads the eye away: a path, a fence, a log, furrows.
- **It separates from every shape**: caps go from near white (Rosé) to dark brown (Cèpe), stems are cream. `--check` fails a place when more
  than 15 % of a shape's outline falls within ΔE 20 of what is behind it, on any frame. The two outlines to avoid are the stems' brown
  (128, 102, 84) and the Rosé's grey (112, 104, 110).
- **No row is one colour from edge to edge**, on any frame: a run that long costs the bot's WebP encoder 2 to 4 times a normal frame
  (`--check` again). A wisp or a wavy edge breaks it. Nor may a glow have a tint per cell: ribbons of light in eight strengths instead of five
  weighed twice any other place (checks section 92 refuses over 80 KB in the bot's encoding).
- **Every place moves** (the owner's wish), so it is alive at a glance: water rushing up a curl, a glow that breathes, smoke, blinking
  stars, motes. Up, down or in place; nothing crosses the picture sideways. Each thing moves in its own turn (a phase per star, per tuft),
  and the ground under the foot stays still. `kit.swing`, `lit` and `along` all repeat over the 16 frames, so a loop never jumps. A glow
  steps between two or three strengths rather than changing on every frame. The unmoving part goes in a `@still` function.
- `python backdrops.py <outdir> [key…]` writes the previews: the card at Discord's size, the 14 shapes, the loop.
  `--blind <keys…>` writes the empty places numbered without their names, for a reader who hasn't seen them; `--key` gives the answers.

- **What gives light is declared** in the file's `LIT`: the exact colours of its moon, flames, lamps and windows, which stay as they are when an
  aura darkens the place. Never sand, petals or leaves. `air.py --check` refuses a colour the place doesn't use (a spotlight or a haze over
  a lamp gives it other colours: declare those too), and `python air.py --lights <file>` shows the 24 places in each light.

A new place: a function in `places/`, its key in that file's `PLACES`, its lights in `LIT`, `--check` (`backdrops.py`, then `air.py`), the previews,
then `python export.py backdrops` and `python export.py air`.

## Bigger on the card: big.py, big_head.py

A card shows its Plynling in a place, with room around it, so its hat, what it holds and what is on its cap have a second drawing there: 10 hats,
each large (adult caps 24 cells wide or more) and small (the others and the babies), 15 held items, and the 3 of the cap (bow, flower, kanzashi). Each is drawn once per shape, on the content
face at rest (`still`), and the bot moves it up and down with the body (`offsets`).

- **The sizes are the owner's**: what fits in a hand is at most about half the body's width (14 cells); a toy, a lamp or a balloon a
  little more; what is long in life stays long. A hat is at most 10 rows tall (what fits over the Amanite at the top of its hop) and sits two rows into the cap.
- **Look at the item's name in `CosmeticCatalog` and at its shop icon before drawing it**: the « bocal » holds a ladybug, not a fish; the cup is white.
- **An outline that belongs to the item**, darker than its own colour, all the way round: it is what separates it from 24 places. It
  follows the colour picked (`SWAPS`). A white item gets a dark one (`h`), or it is gone on snow.
- The fingers are painted back over what is held, in the species' own tones (`FINGERS`). Only light (alpha 89 at most) and the shadow below
  are half clear.
- **On the cap** (`big_head.py`): written as rows of letters, one drawing per side, the owner's to the cell. They lie across the cap's edge, just above
  its mid-height (`spot`); the bow and the flower are smaller on babies and on the Mystique, the Coprin and the Russule. The light comes from the
  upper left on both sides, so only what leans or hangs is mirrored. Black cells at alpha 71 (`SHADOW`) under them are the shadow the bot lets
  fall on the Plynling alone.
- `python big.py --check [item…]` (a minute) refuses one that is missing, cut off, over the face, off the cap, below the ground, in more pieces than on
  the adult Cèpe, or that wouldn't follow the body.
  `python big.py <outdir>` writes the four sheets the owner judges (hats on the 14 shapes, held items beside the small ones, cap items on the 14
  shapes, under three hats and on every face, every colour).
  `--blend` lists, for each item, the places whose colours are nearest its edge.

A new hat, held item or cap item: its small drawing first (`accessories.py`), then `HATS` or `HELD` with its colours in `SWAPS`, or `HEAD` and `TONES`, where the
sheets show it in `HOME`, `--check`, the sheets, then `python export.py big`.

## Auras that fill the place: air.py, air_auras.py

On a card an aura has the whole place: a transparent loop over its 96×44 cells, made once for every shape. An aura is a function of the frame
in `air_auras.py`, drawing on an `Air`; the bot lays it on the place, under the Plynling.

- **Three depths**: many small things far off, some at middle size, a few big ones close to us. The big ones stay at the sides (columns 0 to 14
  and 81 to 95), where the cap never is.
- **The place answers**: something on the ground in the middle (puddles, petals, thin snow, arcs of current), or a light (`LIGHT`), or both. What lies
  there and doesn't move keeps to columns 28 to 68, from row 36 down, the one part every place leaves free; a faint frost (alpha under 128) may
  go further.
- **Nothing crosses sideways** (the owner's rule): things fall, rise, turn or hover. `falling` gives a thing its drift and its turn from its height, so
  that it comes back to its start with the loop; its sway is 2 cells at most.
- **Never a flash.** `FLASH` allows the aura's own light 2 % of the picture's average between two frames, on the darkest places too. What
  flares must be paid for by what fades: the bolts overlap, and fireflies each have their own phase.
- **The light multiplies**: a colour under 1 on red, green or blue. A place that is already dark takes less (`share`), and `TAKES` holds the
  pairs where the usual share lost a Plynling against its background or turned the place an ugly colour.
- `python air.py --check` (about a minute) refuses a loop that jumps, something solid lying outside the middle, a flash, a Plynling lost in the light
  (more than 15 % of its outline, as for the places, on the content face only) and a lit colour the place doesn't use.
  `python air.py <outdir> [aura…]` writes each aura moving in four places, what the owner judges.

A new aura: the small one first (`auras.py`), then its function and its key in `AIR` here, its light in `LIGHT` if it has one, where the sheets
show it in `SEEN_IN`, `--check`, the sheets, then `python export.py air`.

## Looking closely: zoom.py and lint.py

Two read-only helpers for fixing single pixels; they write only into `out/` (git-ignored), never into
the bot.

- `zoom.py` — one frame blown up (×20) with numbered rows and columns, a grid bolder every 4 cells,
  transparency as a checkerboard, and every colour listed with its count. `--letters` writes each
  cell's legend symbol in it; `--text` prints the same grid as text instead. `--strip` lays out the
  16 frames with an onion skin (where the previous frame had a pixel and this one has none, in
  faint red) and prints how many pixels each frame changes and where. Before an edit, `--raw` keeps
  the bare 32×32; after it, `--diff` shows before | after | changes and lists every changed pixel
  with its old and new colour. It also takes any picture file (an exported ×8 one is shrunk back
  to its art pixels): `python zoom.py ../../assets/plynlings/plynling_cepe_happy_v7.webp --frame 3`.
  `--unlocked` draws the sprite as drawn, before the palette lock: `--unlocked --raw` then `--diff`
  shows exactly what the lock moves.
- `lint.py` — advisory checks on fully opaque pixels: how many colours a sprite uses; **twins**
  (a colour within CIE76 ΔE 6 of a more-used one, which the eye can't tell apart: it could be that
  one); **unlocked** colours (outside its tint's palette in `palette_lock.py`); **specks** (a lone
  pixel in a flat patch); **floating** body pixels; **jaggies** (a zigzag
  in the run lengths of the silhouette's left or right edge, like 3,1,2 where a curve wants 3,2,1).
  The silhouette is traced from the frame redrawn without its mood marks and the dirt's wisps.
  `python lint.py` is a table of every species × face × stage; a species (`python lint.py cepe`,
  `cepe happy --stage baby --frames all`) lists each finding's pixels; `--palette` is the whole
  set's colours grouped into clusters of twins. A finding is a place to look, not always a
  fault: the Cèpe's scales are specks on purpose. Exit code 0 unless `--fail`. The shape checks
  (specks, floating, jaggies) live in `tools/pixel-checks/pixelchecks.py`, shared with the icons'
  `item-art/lint.py`: a change there changes both.

## The palette lock: palette.py

The drawings mix colours freely (`lerp` gradients, the frozen / starving / sick / dirt tints mixed
pixel by pixel), which left 1 296 colours across every frame, most of them a twin of another. So
every finished frame snaps its opaque pixels to a locked palette: `species.finish` and
`sprites.marks` end in `palette.snap(im, palette.tint_key(state, dirty))`. A pixel moves to the
nearest locked colour within ΔE 6 (never visible); one further from all of them stays as drawn and
`lint.py` reports it as unlocked. Partly transparent pixels (shadow, halo) are never touched.

- **One palette per tint** (`clean`, `frozen`, `starving`, `sick`, each also `_dirty`): a tinted
  pixel only snaps to colours drawn under the same tint. One shared palette sent half of a sick
  stem back to the clean cream and left the tint patchy.
- **Colours the code names stay exact**: every RGB constant in `common`, `sprites`, `species` and
  `dirt` (the cap ramps, `STEM`, `INK`, `WHITE`…) and each `stem_palette` that is drawn as-is is
  locked outright; only the mixes made from them merge. So near-twins among the named colours
  remain for a redraw to settle, and `lint.py` lists them (`lock --fresh --merge-declared` merges
  those too). The 2026-11 repass settled most of them; the eye shine's `WHITE` beside `STEM[0]`
  and the frost's two blues remain, shared by every species.
- `python palette.py lock` admits the new colours a drawing change brought in, **appending only**:
  locked colours stay, so one new colour never moves the rest of the set. `--fresh` rebuilds it.
  Run it after changing a drawing, then re-export.
- `python palette.py compare` writes one sheet per species into `out/palette/`: each stage's faces
  and two dirty ones, as drawn and locked, with the colour counts.

The lock brought the set from 1 296 drawn colours to 504 locked across the seven palettes (the
clean one: 202 → 107; the adult Doré's eleven sheet faces from 299 colours to 134), moving no pixel
by more than ΔE 6. A change to the lock changes the pictures: it needs a new `ART_VERSION` and a
full export, like any redraw.
