# A bigger bow, flower and kanzashi on a Plynling's card

Status: approved by the owner on 2026-12-24. Plan: `docs/superpowers/plans/2026-12-24-plynling-bigger-head-items.md`. Follows `2026-12-24-plynling-bigger-accessories-design.md` (9.12.0), which left these three
at their thumbnail size.

## Why

On the card, hats and held items are big and detailed since 9.12.0. A bow, a flower or a kanzashi on the same cap is still the small
drawing made for a thumbnail, and looks unfinished beside them.

## Goals

- On the card, the three are redrawn bigger, on the edge of the cap.
- Every colour, both sides, two at once, with or without a hat: all still work.

## Not in this project

- Visits, events, the journal, stats and announcements: they keep the small drawings.
- Glasses, monocle, eye patch, and what goes at the neck or on the hands.
- Beads that swing: an idea for later.
- Names, prices, styles, wearing rules, what people own. No migration.

## What would make it a failure

- An item over the eyes or the mouth, or cut off by the picture's edge.
- An item that floats beside the cap instead of sitting on it.
- A small picture that changes.

## Approaches

**Where they sit**

1. **On the edge of the cap: picked by the owner.** The outline stands out against the place, and the cap stays visible.
2. On the front of the cap. More room, but it hides the cap's pattern and meets the hats.

**The kanzashi's drawing.** The owner tried several. **Picked: the baby's drawing, the same for everyone**, with veined petals, softer
marks beside the top petal and a shiny pin. Refused: a larger star-shaped blossom, petals rebuilt one by one, an enlarged version of the
baby's, a golden heart, longer threads.

**The shadow under them** (builder's call)

1. **A small rule in the painter: chosen.** In a still, a half-clear black pixel is a shadow and falls only on the Plynling. Any other
   half-clear pixel stays what it is today: light, which never falls on it.
2. A shadow painted in the cap's colour: wrong on a sick or frozen Plynling, whose cap changes colour.
3. No shadow: the item looks stuck on.

## What players see

| Item | On most caps | On small caps | Drawing |
|---|---|---|---|
| Bow (`noeud`) | 13 cells wide | 11 | Tilted along the cap, two puffed loops, a light knot, two ribbon ends hanging |
| Flower (`fleur`) | 11, plus its leaves | 9 | A daisy with separate petals, no outline, two green leaves behind it |
| Kanzashi (`kanzashi`) | 11, plus its pin | the same | Five petals, pale at the tips; a gold pin; two beads on uneven threads |

- **Small caps** are every baby, and the adult Mystique, Coprin and Russule. The Russule wears the large hat because its cap is wide, but
  its cap is too thin for the large bow.
- **On the other side**, what leans or hangs is mirrored: the pin, the threads, the leaves. The bow has a drawing for each side. The
  light always comes from the upper left.
- **Colours** stay the twelve of today, each a swap of tones, the outline included.
- **On the baby Russule**, whose cap is very thin, the bow sits two rows higher than in the mock-ups: there, the tip of a ribbon came into
  the face, one row deeper still when a starving cap sags.
- **Known limits, shown to the owner:** a balloon held on the same side touches the item, and the red kanzashi stands out least on the
  red Amanite.

The drawings to build from are in `tools/plynling-art/out/mock/settled.py` and the files it imports (on the owner's PC, not in git), with
its two sheets, `settled_close.png` and `settled_colours.png`.

## How it is built

- **`big.py`** gains a third family beside the hats and the held items: the three drawings, their colours, and where each cap takes them
  (just above mid-height, 2 cells in from the edge; 3 on the adult Mystique and Coprin, 1 on their babies, 4 on the Russule and the Doré).
- **`export.py big`** writes their stills with the others: 24 looks × 14 shapes, 336 more files, 1,498 in all. Same canvas, same names.
- **`motion.json` doesn't change.** They sit on the cap, so they follow the hat's row, which also sags with a starving cap.
  They are placed from the content face on every face: the Coprin's cap changes shape on four of them (hungry, starving, frozen, sick), and would move them sideways.
- **`PlynlingPainter`**: an item of the `Head` category follows the hat's row instead of the held one, and the shadow rule above. An
  adult still needs a real hat to get the taller aura. A frozen Plynling's shadow stays black instead of taking the ice's tint.
- An item without a still shows its small drawing, as today.

## Checks to add or change

- `big.py --check` covers the three on 14 shapes and 8 faces: not cut off, not over the face, moving exactly as if drawn frame by frame.
- Section 93 wants their 336 stills, and no stray one.
- On a starving Plynling, the item goes down with the cap.
- The shadow darkens the cap and never the place; the lantern's light still never touches the body.
- A look without a place, and a visit, are drawn exactly as before.
- Two at once with a hat and an aura, on the widest and the narrowest shape.
- The time to draw a card, before and after: no more than 10 % slower.

## Texts to update

`docs/agents/plynling/art.md`, `docs/agents/economy/cosmetics.md`, `tools/plynling-art/README.md`, `VERDICTS.md` (what was refused and
why), `CHANGELOG.md`. `/help`, `README.md` and the guide describe no sizes and don't change.

## Release

A patch, 9.15.1 if nothing else ships first: new art on what 9.12.0 built. On its own branch. The owner sees the final sheets before
anything is committed, merged or pushed.

## Left to the builder

- Final pixels where a cap asks for a small change (an item too near the eyes, for instance), shown to the owner if it is visible.
- The shadow's strength.
