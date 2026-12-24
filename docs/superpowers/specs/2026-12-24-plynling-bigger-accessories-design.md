# Bigger hats and held items on a Plynling's card

Status: approved by the owner on 2026-12-24. Plan: `docs/superpowers/plans/2026-12-24-plynling-bigger-accessories.md`. Follows `2026-12-23-plynling-decors-design.md`, which
announced it as the next project.

## Why

Since 9.11.0 a card opens with a wide picture of the Plynling in a place. The hats and held items on it are
still the ones drawn for a thumbnail: a hat perches on the cap like a button, and a cup is a brown line. People paid for them,
and the new picture has the room to show them.

## Goals

- On the card, hats and held items are redrawn bigger, and a hand really holds what it holds.
- Each item has the size that suits it, not one enlargement for all.
- Every colour, side, species, stage and mood that works today still works.

## Not in this project

- Visits, events, the journal, stats and announcements: they keep today's small drawings.
- What goes at the neck, on the eyes, on the hands, and the flower, bow and pin: unchanged, on the card too.
- Auras that fill the place: the project after this one.

## What would make it a failure

- An item so big that it is seen before the Plynling (the first mock-up's cup).
- An item over the eyes or the mouth, cut off by the picture's edge, or sunk into the ground.
- A small picture that changes.
- A card noticeably slower to draw.
- Anything sliding sideways (the owner's standing rule).

## Approaches

**Where the bigger ones show**

1. **On the card only: picked by the owner.** Two drawings per item, and nothing shrinks elsewhere.
2. Everywhere. One drawing per item, but the square pictures would need room for a fishing rod, so a visit's
   Plynling would go from 80 % of its picture's width to a bit under 60 %.

**How they are stored** (builder's call, announced to the owner)

1. **One still per item and shape, moved by the bot: chosen.** About 1,160 small files and a table of movements.
2. Like today's layers, one animated file per item, shape and face: about 9,300 more files, each decoded frame by frame for
   every card.
3. Today's drawings enlarged by code: no new art, but pixels of two sizes side by side.

## What players see

- **Hats** sit down into the cap, two rows below its top, instead of perching on it. Two sizes: the large one for an adult whose
  cap is at least 24 cells wide (Amanite, Cèpe, Rosé, Russule, Doré), the small one for the Mystique, the Coprin and every baby.
- **Held items** are gripped by a few finger pixels over them, in the body's own colours (golden on a Doré, lilac on a Mystique). On a
  dirty or sick Plynling those few stay clean, like the accessory. Sizes, approved by the owner on the sheet of 2026-12-24:

| Item | Cells, about | Item | Cells, about |
|---|---|---|---|
| `cafe` | 8×8 | `ballon` | 9×9, on a long string |
| `glace` | 7×10 | `lanterne` | 7×9, on its stick |
| `onigiri` | 8×7 | `sucette` | 8×8, on its stick |
| `montre_gousset` | 7×9 | `doudou` | 9×11 |
| `tulipe` | 5×10 | `eventail` | radius 8 |
| `bocal` | 7×8 | `plume_doree` | 10×10, slanting |
| `katana` | 13 long | `canne` | 4×14 |
| `canne_peche` | 14 long | | |

- **The rule behind them**, for any item added later: what fits in a hand is at most about half the body's width (14 cells); a toy, a
  lamp or a balloon a little more; what is long in life stays long.
- **The lantern lights** what is around it, in three flat rings. The light never falls on the Plynling, and
  stays faint enough (under the aura's threshold of 90) for an aura's particles to show through it.
- **Babies** hold the same sizes. What would dip under the ground is held higher; the cane is cut shorter instead.
- **The cup stays white**, like its shop icon and its small drawing: a dark outline is what makes it readable on snow. (Amended after
  the approval, which had it red: the icon had been overlooked. To confirm with the plan.)
- **The jar holds its ladybug**, on a leaf, under a grey lid: it is « un bocal à insectes ». The sheet of 2026-12-24 showed a fish by mistake.
- Trying an accessory on in the shop or the wardrobe shows the bigger one, since it draws the same card.
- Names, prices, styles, wearing rules and what people own don't change. No migration.

## The drawings

10 hats (all but the sugegasa) and 15 held items. The mock-ups (`tools/plynling-art/out/mock/`, not in git) are the starting point:
4 hats and all 15 held items exist there. The golden feather is the weakest and is redrawn.

- Lit from the upper left, like the caps, with an outline in the item's own dark tone: never black, never none.
- **A colour is still a swap of tones**, the outline included, so the 83 looks come from 25 drawings plus the small sizes of the hats.
- A hat is at most 10 rows tall: that is what fits above the Amanite at the top of its happy hop.
- Each one is checked against its name in `CosmeticCatalog` and its shop icon before it is shown to anyone.
- They must read on all 24 places. The hard ones: snow for what is white, the torii and the stage for what is red, the
  night places for the top hat.

**How they get judged.** Three sheets at Discord's size, the owner deciding on each: the 10 hats on the 14 shapes; the 15 held items, final
drawings; every colour. Verdicts go in `tools/plynling-art/VERDICTS.md`.

## How it is built

**The stills.** `export.py big` writes `ProjectSYNCS/Assets/Plynlings/big/<shape>_<accessory>[_<style>].webp`, one frame, drawn at the rest
pose. The canvas is 56×41 cells (448×328 px): 12 cells to each side of the sprite, which is as far as the lantern's light goes, and everything
above the ground. Centred with its foot at the bottom, like every other layer, so the painter lays it as it lays the others.

**The movements.** The same command writes `big/motion.json`: for each shape and face, 16 vertical offsets for what is held and 16
for what is on the head. They differ in one face only: a starving cap sags by one row and takes the hat with it. The file
also carries the ice's tint and its strength, so those numbers live in one place.

*Tested before writing this:* today's hats and held items, drawn once at rest and moved that way, were compared with today's frame-by-frame drawings
on 14 shapes, 8 faces and 16 frames. All identical, apart from the starving hats (hence their own offsets) and the sugegasa on the adult Coprin,
which keeps its layers.

**The painter** (`PlynlingPainter`). For a look with a `Backdrop`, an item with a still in `big/` uses it, moved by the table and tinted when
frozen; any other item, and any look without a place, uses `acc/` as today. So an item whose still is missing shows small
instead of failing the card. Three details:

- **A half-clear pixel of a still lands only where the picture is nearly empty**, the aura's rule. That keeps the lantern's light off the body.
- **The mood marks are repainted over any big item**, not only over a right-hand one: a big hat covers the frost star, and what the left hand
  holds covers the cold sweat.
- **The aura's tall layer is chosen by "an adult in a hat"**, no longer by the height of the canvas: a baby has no tall layer, and the canvas
  is now tall for everyone.

`PlynlingLook`, its file name and the cache don't change: a look with a place already names everything the picture depends on.

## Speed

The canvas composed before the place goes under it grows from 320×320 to 448×328, and a one-frame still replaces a 16-frame layer. It is timed
on the PC before and after, on the same dressed looks, and may not cost more than 10 %. The Pi's own time (`warm: 768x352 in N ms`) hasn't been
read yet for 9.11.0. If it is above 800 ms, the smaller format from the décors design comes first, and these stills are then enlarged ×6 like the rest.

## Checks to add or change

- `accessories.py --check`: on the 14 shapes and 8 faces, no big item is cut off, touches the eyes or the mouth, or goes below the ground, on either
  side; and a still moved by the table is the same picture as the item drawn frame by frame.
- Every hat and held look in `AccessoryStyles`, the sugegasa apart, has its still for all 14 shapes: 448×328, one frame.
- `motion.json` covers the 14 shapes and 8 faces, 16 offsets each, and is copied into the build: the project file only takes pictures today.
- A look without a place, and a visit, are drawn exactly as before.
- A missing still gives the small item, and the card still goes out.
- The lantern's light leaves every body pixel unchanged; the marks show over a big hat; a baby with a hat and an aura is drawn.
- Two held items, a hat and an aura together, on the widest and the narrowest shape.

## Texts to update

`docs/agents/plynling/art.md`, `docs/agents/economy/cosmetics.md` (what a new accessory needs: two drawings now), `tools/plynling-art/README.md`,
`VERDICTS.md`, `CHANGELOG.md`. `/help`, `README.md` and the guide describe no sizes and don't change.

## Release

One minor version, 9.12.0 if nothing else ships first, on its own branch: everything together, so a card never mixes the two sizes. The owner
looks at it on the dev guild, on a desktop and on a phone, before the merge.

## Left to the builder

- Final pixels, within the sizes and rules above.
- Which outline tone goes with each colour.
- The shape of `motion.json`, and whether offsets shared by several shapes are written once.
