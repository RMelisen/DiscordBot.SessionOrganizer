# Plynling pictures

Part of `docs/agents/plynling.md`: read that first.

- **Living = animated WebP; memorials and foods = PNG.** `PlynlingArt.Sprite` ends in `.webp`, the
  others `.png`; they share `Version` (7) but not the extension — don't tidy them into one. A client
  that can't animate shows frame 0, kept pixel-identical to the v2 still. Idle motion lives in
  `tools/plynling-art/motion.py`, and **nothing moves side to side** (the owner rejected every
  left-right motion) — keep motion vertical or in place.
- **`PlynlingArt.SpriteOf` is the one way to picture a living Plynling** (card, play card, journal,
  knock, announcements); it adds `_dirty` when hygiene < 33% and not frozen. `DirtyMoods` must match
  `DIRTY_STATES` in `export.py`. Visit endings stay clean (`VisitSprite` never takes it) — a
  decision. See `tools/plynling-art/README.md` for the mud and the fly.
- `StagedSpecies` must match `STAGED` in `export.py` (artcheck compares them). The adult filename has
  no stage segment. Every mushroom baby is hand-drawn (`<species>_baby` in `species.py`) — a derived
  shrink kept the adult's full-size cap.
- `PlynlingArt.Key` is exhaustive and **throws** on an unkeyed species (never default to one).
- **One species redrawn = new bare names for it only**: `PlynlingArt.Redrawn` (must match `REDRAWN` in
  `export.py`) gives its bare and visit files their own version (none since the v7 repass), instead of a `Version` bump
  renaming every species' files. How to export one: `tools/plynling-art/README.md`.
- **Dressed pictures are drawn at runtime** (8.9.0, several accessories make pre-rendering every
  combination impossible): `PlynlingPainter` composes the bare picture with `PlynlingLook` (accessories with their
  styles and sides, aura, marks) from layers in `ProjectSYNCS/Assets/Plynlings/` (`base`, `acc`, `aura`,
  `marks`; ImageSharp 3.1.12) and keeps a **bounded cache**. A draw that fails falls back to the bare
  link. **A card built through `SpriteOf` is sent through `Helpers/Core/CardSend`**, which attaches the drawn
  pictures (`SendCardAsync` / `ShowCardAsync` of `SyncsModuleBase` do, in a command or a click). **After any art change re-export the layers**:
  `python tools/plynling-art/export.py layers`. Checks sections 62 and 64 check the layers, 70
  (`PaintChecks`) the painter and 71 (`AccessoryFitChecks`) the wearing rules. `MarksFaces` in
  `AccessoryArtChecks` is hardcoded to the faces that carry mood marks — update it with `export.py`.
  A new accessory, style or aura costs only its layers. The pre-rendered `_with_`/`_aura_` files were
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
