# Plynling pictures

Part of `docs/agents/plynling.md`: read that first.

- **Living = animated WebP; memorials and foods = PNG.** `PlynlingArt.Sprite` ends in `.webp`, the
  others `.png`; they share `Version` (7) but not the extension — don't tidy them into one. A client
  that can't animate shows frame 0, kept pixel-identical to the v2 still. Idle motion lives in
  `tools/plynling-art/motion.py`, and **nothing moves side to side** (the owner rejected every
  left-right motion) — keep motion vertical or in place.
- **`PlynlingArt.SpriteOf` is the one way to picture a living Plynling** (play card, journal, stats,
  knock, announcements; its own card opens with `PlaceOf`, *Décors* below); it adds `_dirty` when hygiene < 33% and not frozen. `DirtyMoods` must match
  `DIRTY_STATES` in `export.py`. Visit endings stay clean (`VisitSprite` never takes it) — a
  decision. See `tools/plynling-art/README.md` for the mud and the fly.
- `StagedSpecies` must match `STAGED` in `export.py` (artcheck compares them). The adult filename has
  no stage segment. Every mushroom baby is hand-drawn (`<species>_baby` in `species.py`) — a derived
  shrink kept the adult's full-size cap.
- `PlynlingArt.Key` is exhaustive and **throws** on an unkeyed species (never default to one).
- **One species redrawn = new bare names for it only**: `PlynlingArt.Redrawn` (must match `REDRAWN` in
  `export.py`) gives its bare and visit files their own version (8 on all seven, for the content face's smile), instead of a `Version` bump
  renaming every species' files. How to export one: `tools/plynling-art/README.md`.
- **Dressed pictures are drawn at runtime** (8.9.0, several accessories make pre-rendering every
  combination impossible): `PlynlingPainter` composes the bare picture with `PlynlingLook` (accessories with their
  styles and sides, aura, marks) from layers in `ProjectSYNCS/Assets/Plynlings/` (`base`, `acc`, `big`, `aura`,
  `air`, `marks`; ImageSharp 3.1.12) and keeps a **bounded cache**. A draw that fails falls back to the bare
  link. **A card built through `SpriteOf` is sent through `Helpers/Core/CardSend`**, which attaches the drawn
  pictures (`SendCardAsync` / `ShowCardAsync` of `SyncsModuleBase` do, in a command or a click). **After any art change re-export the layers**:
  `python tools/plynling-art/export.py layers`. Checks sections 62 and 64 check the layers, 70
  (`PaintChecks`) the painter and 71 (`AccessoryFitChecks`) the wearing rules. `MarksFaces` in
  `AccessoryArtChecks` is hardcoded to the faces that carry mood marks — update it with `export.py`.
  A new accessory, style or aura costs only its layers (a hat, a held item, one worn on the cap or an aura has a second drawing for the card: *Bigger on the card* and *Auras that fill the place*, below). The pre-rendered `_with_`/`_aura_` files were
  retired on 2026-11-25: posted messages from 8.5.0–8.8.x may show a broken image.
- **What the dressed picture shows**: the Plynling's `Outfit` — or the try-on's, which `CardHead`
  passes. Angry (a visit face) is never dressed. The aura shows only on the faces in
  `PlynlingArt.AuraMoods` — happy, content, sad, hungry, starving, sleeping, clean or dirty; frozen (the
  ice), sick (the sparkles go out when sick) and angry stay without it. An accessory key the catalogue
  doesn't know is dropped, the later ones moving up (`Outfit.Of`), a style that isn't one of its to the default
  (`AccessoryStyles.Resolve`), an unknown aura key to none. An adult in a hat is a taller picture (40 px
  canvas, the Plynling at 80 %). A new accessory or style needs its drawing and `export.py layers`
  before it ships (section 62 compares the bot's styles with the drawn ones). Since 8.16.1 visit
  endings and event cards show the dressed picture too (`DressedSprite`, `VisitSpriteOf`, on the
  visit canvas; clean, never `_dirty`). A `Version` bump means a full `python export.py`: it deletes the
  folder and writes the 319 bare, visit, memorial and food files at the new version (a redrawn
  species' own-version files go too); to redraw one species prefer `REDRAWN` (above), so the others
  keep their cached URLs.

## Décors: the place it stands in on its card

French says « décor », the code `Backdrop` (« scene » is a visit story).

- **A card opens with a wide picture** (768×352) in a media gallery: `PlynlingArt.PlaceOf`, the Plynling as it is now or its
  grave, in the place of the thème worn or tried on (`BackdropOf`), in `clairiere` without one. Only
  `PlynlingCards.CardHead` and the shop without a Plynling (`EmptyPlace`) show it: visits, events, journal, stats and announcements
  keep the square picture.
- **It is one more field of the look**: `PlynlingLook.Backdrop`, the segment « bg-foret » in the file name, before the items.
  `Grave` and `Empty` are looks too, so all three go through the painter, its cache and `CardSend`. Never with `Visit`.
- **The place goes under the finished picture** (`PlynlingPainter.OnBackdrop`), the card's own aura between the two (*Auras that fill the
  place*, below). The foot stands 24 px (`FOOT`, 3 cells) above the bottom edge.
- **A card always goes out**: a thème without its file stands in the clearing; a species without art (the sunflowers) or a failed
  draw gives the small linked picture beside the heading, as before.
- **So every card is drawn, bare ones too**: about 200 ms on a PC against 80 for the small picture, then cached. `Draw` takes one lock, so two
  clicks on a card draw it once and the Pi never holds two sets of frames (about 90 MB while one is drawn). **Anything that draws stays off
  the gateway handler**: the queue behind that lock would hold up everyone's clicks. `WarmUp` logs « warm: 768x352 in N ms »: above 800 on
  the Pi, compose in cells (one pixel per 8×8 block) and enlarge ×6, so 576×264.
- Layers: `backdrop/<thème's short key>` (24) and `memorial/<species>_<tier>` (35), written by `python export.py backdrops` or `layers`. How a
  place is drawn and judged: `tools/plynling-art/README.md`, *The places*, and `VERDICTS.md` beside it (what readers mistook, what the
  owner refused). Checks section 92 (`BackdropChecks`), which also refuses a place whose pictures weigh over 80 KB: time goes with weight,
  and the warm line times an ordinary place. Fewer tints in what glows brings it down.

### Bigger on the card: hats, held items and cap items

In a place there is room, so a hat, a held item and what is worn on the cap (bow, flower, kanzashi) have **two drawings**: the small one of
`accessories.py` everywhere, and a bigger one from `tools/plynling-art/big.py` and `big_head.py` on the card alone (the owner's choice: card only, each at the size that suits it).

- **One still per shape and look**, `big/<shape>_<accessory>[_<style>].webp` (448×328, 1,498 of them), not a loop per face: 0.4 MB instead
  of thousands of files. `PlynlingMotion` reads `big/motion.json`, which says how many cells lower each face puts it on each tick; what is
  on the cap, hats included, has its own row (`OnCap`), since a starving cap sags. The ice's tint is in that table too, and the painter applies it.
- **`Backdrop` decides**: a look without one (a visit, an event, the journal) never touches `big/`.
- **The small drawing is the fallback**, item by item: no still, a face the table doesn't know, or no table that can be used (missing,
  or one row short anywhere: said once in the log). The
  sugegasa has no still on purpose: it is already cut to each cap.
- **A cap item lies on the cap's edge, where the content face puts it**, whatever the face: the Coprin's cap has another shape when it is
  hungry, frozen or sick, and the item would step sideways.
- **Its light is half clear, and lands only where the Plynling isn't** (`Pass.Still`): the lantern's, the halo's. **A half-clear
  pixel that is exactly black is a shadow, the other way round** (`IsShadow`): under a cap item, it falls on the Plynling and never on the place,
  and the ice leaves it black. So no light is ever pure black. Mood marks are painted again over
  any big item, which reaches further than a small one.
- **Mittens are drawn after a big held item**, not before as on the small picture: the still carries bare fingers and covers the whole hand.
- Both files come from `python export.py big` (or `layers`): **redraw a species' cap or arms, change its motion or an item's style, and they must
  be exported again**. The csproj copies `Assets/**/*.json` for this table and `air/lights.json`. Checks section 93 (`BigItemChecks`).

### Auras that fill the place

On a card an aura fills the whole place, and the place answers: night falls for the fireflies, rain leaves puddles, petals cover the ground.
Everywhere else (visits, events, journal, stats) it stays the few specks round the body (`aura/`).

- **One loop per aura, for every shape and hat**: `air/<aura's short key>.webp`, 96×44, one pixel a cell, 16 frames; the painter enlarges it ×8.
  Drawn once, because it depends on the place's size only, never on the body.
- **The order**: the place, in the aura's light; the aura; the finished Plynling. So nothing passes in front of it, and **it keeps its own
  colours**: only the place is recoloured.
- **The light** is `air/lights.json` (`PlynlingLights`): for each place, the colours that stay lit (moon, flame, window) and, for each of the eight auras
  that change the light, what red, green and blue are multiplied by, over 256. **A place redrawn with a new lit colour declares it in `LIT`**, or
  its lamp goes out at night with the rest.
- **The fallbacks**: a loop that is missing, unreadable or of another size gives the small aura round the body, in the place's own light; a table that
  is missing or not whole leaves every place in its own light. A loop or a table that can't be used is said once in the log, **a loop that isn't there
  says nothing** (checks section 94 finds it). A thème without its place takes the clearing's lights.
- **Never a flash**: `python air.py --check` refuses an aura whose own light moves the picture's average by more than 2 % from one frame to
  the next, on any place. Lightning strikes all the time: each bolt starts, faint, as the last one goes out.
- Both files come from `python export.py air` (or `layers`); **a place added, or its colours changed, means exporting again**, since its light depends on
  how dark it is. How one is drawn: `tools/plynling-art/README.md`, *Auras that fill the place*. Checks section 94 (`AirChecks`).
