# A Plynling's card shows it in a place (décors)

Status: approved by the owner on 2026-12-23. Plan: `docs/superpowers/plans/2026-12-23-plynling-decors.md`.

## Why

A Plynling fills its 32×32 picture (an adult Cèpe is 30 cells wide), and the card shows that picture
as a small thumbnail. So a hat is tiny and shrinks the adult to 80 %, held items get six columns, and an
aura is a few specks. A thème, which costs 500 to 5 000 cailloux or a
hunt, is a colour and a row of five small icons.

The owner saw a mock-up of a Cèpe standing in a forest clearing, large, at the top of its card, and
wants it: that clearing becomes everyone's default, and each thème's banner becomes a place of its own.

## Goals

- A Plynling's card opens with a wide picture of it standing in a place, about twice as big as today.
- Every Plynling has one: the clearing without a thème, the thème's own place with one.
- One background per place, working with every species, stage, mood, accessory and aura.
- The default face stops looking queasy (the mouth, below).

## Not in this project

Agreed as the next two projects, in this order, each with its own design:

1. **Bigger hats and held items**, gripped by the hand, as in the mock-up. Until then a hat looks small
   in a big picture: known and accepted, and the reason that project follows closely.
2. **Auras that fill the place** instead of hugging the body.

Also left out: décors in visits, events, the journal, stats, `/level`, announcements and the play card
(they keep today's square pictures); reshaping the Rosé, the Russule or the baby Coprin.

## What would make it a failure

- The Plynlings themselves redrawn, or drawn at a higher resolution. They stay 32×32.
- A background that competes with the Plynling, so the creature is no longer the first thing seen.
- Someone who paid for a thème getting what everyone has for free.
- A card that feels slow on the Pi.
- Anything sliding sideways (the owner's standing rule for idle motion, applied to the places too).

## Approaches

1. **The place is one more layer of the picture the bot already draws** — **picked by the owner.** One file per
   place. Every card is then drawn on the Pi, where an undressed Plynling's picture is a plain link today.
2. **The place as a separate banner above today's thumbnail.** No drawing cost, but the Plynling isn't
   standing in it, which was the point.
3. **Every combination prepared in advance.** No drawing cost either, but place × species × face ×
   accessories is far too many files. A small part of it stays available as a fallback (*Speed*).

## What players see

- **The card:** the wide picture, then the heading across the full width, then the rest as today. The
  row of five icons is gone. The accent colour still comes from the thème, else the species. The card gets
  roughly 190 px taller on a desktop.
- **The wardrobe and shop:** trying on a thème shows the Plynling standing in it, since both draw the
  same card head. Someone without a Plynling sees the place empty.
- **Graves:** the memorial stands in the place its Plynling wore, or in the clearing. (Builder's call:
  graves show the banner today, and would otherwise lose it.)
- **Words:** the slot stays « Thème », so nothing people type or own is renamed. Its description becomes
  « la couleur et le décor de sa carte ».
- **Ownership:** keys, prices, tiers, recipes and rotation don't change. No migration, no refund.
- **Cards already posted** keep today's look until someone uses one of their buttons.

## The places

All 23 thème icons already show a place, and all were recognised in blind reads, so each icon is the brief
for its décor. The key is the thème's own (`cos.theme.<key>`).

| Key | The place |
|---|---|
| `clairiere` (default, not an item) | The mock-up: a misty clearing at dusk between dark trunks, a mossy stump |
| `prairie` | Rolling hills, daisies, small white clouds |
| `ciel` | Standing on a big cloud, the sun and other clouds around |
| `aurore` | A huge low sun, pink sky, purple hills |
| `ocean` | On a wooden raft, a great curling wave to one side |
| `braises` | Night, a campfire to one side, embers rising |
| `foret` | **Pale fir trees in daylight**, open sky |
| `lavande` | Rows of lavender running to a low sun |
| `desert` | Dunes, a tall cactus to one side, a hot sky |
| `arc_en_ciel` | A rainbow arching overhead from cloud to cloud |
| `nuit_etoilee` | A bare hill at night, a crescent moon, twinkling stars |
| `aurore_boreale` | Green and violet ribbons over snowy peaks |
| `royal` | A throne room: the throne to one side, purple hangings, a red carpet |
| `velours` | A theatre stage: red curtains on both sides, footlights |
| `cerisiers` | A blossoming cherry tree leaning in, petals on the grass |
| `plage` | Sand, a striped parasol to one side, the sea, a crab |
| `feuilles_mortes` | An autumn avenue, leaves on the path |
| `flocons` | A snowfield, a white fir, snow falling |
| `champignonniere` | Giant red toadstools on both sides |
| `caverne_tresors` | A cave, an open chest to one side, crystals |
| `riviere` | A riverbank, the river coming down from a snowy mountain |
| `sous_bois` | **Close to the ground**: a mossy log, golden mushrooms, ferns |
| `jardin_bambou` | Bamboo on both sides, a stone lantern |
| `torii` | The red gate framing the Plynling, sun and water behind |

**Forêt and Sous-bois must not look like the clearing**, or their owners paid for the free one. Forêt is
daylight and firs; Sous-bois is a close-up. It is the riskier of the two: a blind reader first took its icon for
"a deep forest", which is what the clearing is. The three are judged side by side.

### Rules for drawing one

- **96×44 cells**, exported at ×8 (768×352), fully opaque.
- The Plynling's 32×32 picture sits at column 32, row 9, so its foot is 3 cells above the bottom edge and an
  adult's hat (40 cells tall) still fits. The ground must run under columns 28–68, from row 36 down.
- **What names the place stands to the left, to the right or overhead**: the Plynling hides the middle.
- Behind the Plynling: mid tones, few details, no dark outline, so that all 14 shapes stand out.
- Every place moves (the owner's wish on seeing the first four), on the shared loop of 16 frames of 125 ms. Up and
  down or in place, never sideways, and frame 0 must make sense on its own.
- Lessons already in `tools/item-art/VERDICTS.md` apply. The mock-up added two: a disc of light behind the
  Plynling is a spotlight, and paired dark dots in the grass are eyes.

### How they get judged

1. **First batch: `clairiere`, `ocean`, `nuit_etoilee`, `royal`** (water, darkness, indoors: the three
   hardest kinds). The owner judges before any other is drawn. If the format needs changing, it is now.
2. The other 20 in batches of about five, the owner picking on a sheet each time.
3. Each sheet shows the décor on the card at Discord's size, with all 14 shapes in it. Each décor also gets a
   blind read: "where is this?"
4. Verdicts go in a new `tools/plynling-art/VERDICTS.md`.

## The mouth

The content face, the one a card shows most, has a six-pixel zigzag mouth. So do sick and starving, and
at the new size it reads as queasy. **Only the content mouth changes**: two or three small smiles shown at
card size, on an adult and a baby, for the owner to pick. It is in the shared `sprites.face`, so it changes for every
species at once. The seven species take a version of their own (`REDRAWN`, 8) rather than
a bump of `ART_VERSION`, which would delete the pictures the running bot and posted messages still link.

## How it is built

**The word.** « Scene » already means the visit stories here. The code says `Backdrop`, the French says
« décor ».

**Art.** `tools/plynling-art/backdrops.py` draws the places and their preview sheets. `export.py backdrops` writes
only `ProjectSYNCS/Assets/Plynlings/backdrop/<key>.webp` (24 files) and `memorial/<species>_<tier>.webp`
(the 35 memorials as layers); `export.py layers` writes them too, since it empties the folder first.

**The painter** (`PlynlingPainter`). The picture is composed exactly as today, then **the place is laid under
the finished picture**. It goes last because an aura's particles only land where the picture is nearly empty,
and an opaque background would leave them nowhere to go. The ground shadow and the halos blend over it. This is
one step beside `OnVisitCanvas`, and a look is never both a visit and in a décor.

**The look** (`PlynlingLook`) gains the backdrop's key, in the cache key and in the file name as its own
segment, before the items, so `Parse` still accepts one spelling only. A memorial and an empty place are looks
too, so all three travel as attachments through `CardSend` with nothing new to send.

**The card.** `PlynlingCards.CardHead` is the only place a card's top is built, shared by the try-on. It shows
a media gallery and the heading, instead of the banner and a section with a thumbnail. The bare head in
`CosmeticCards` (no Plynling) shows the empty place. `CosmeticInfo.Banner` goes, with its last users.

**When something is missing.** A thème without its file shows the clearing. If the drawing fails, or the species
has no art (the sunflowers), the head falls back to today's thumbnail. A card always goes out.

**Component count.** The head drops from 4 components to 2 with a thème, from 3 to 2 without: a gallery
counts as one (tested against Discord.Net 3.20.1). The wardrobe's worst case, 39 of 40, should drop to 37.

## Speed

Measured on the owner's PC with the bot's encoder settings, 16 frames:

| Picture | Size | Time |
|---|---|---|
| Today, dressed with a hat (320×320) | 10 KB | 66 ms |
| In a place, dressed (768×352) | 27 KB | 155 ms |

About 2.3 times the work, and undressed Plynlings, free today, now pay it too. The cache (256 looks, 8 MB at
most) makes repeat views free until a restart. Every path that shows a card already defers first, so the
3-second limit is not at risk.

**The Pi has not been measured, and that decides the format.** Images reach it only from a push to `main`, so a
small release goes first: `WarmUp` logs the time of a second, warm draw of today's picture. Multiplied by 2.3, it gives
the time of a place, which the real release then confirms. Above **800 ms**, in this order:

1. Export at ×6 (576×264): a little over half the pixels.
2. Prepare the undressed Plynlings in the clearing in advance, about 210 files, and link them as today.

Storing only the pixels that change between frames was tried: files 3 to 5 times smaller, but 2 to 6
times slower to encode. Not worth it here.

## Checks to add or change

- Every thème in the catalogue has its backdrop file, plus `clairiere`: 768×352, opaque, on the shared loop.
- All 35 memorial layers exist.
- Look names round-trip with a backdrop, for a memorial and for an empty place.
- Laying a place under a picture leaves the opaque pixels of that picture unchanged, aura included.
- A missing thème file gives the clearing; a species with no art gives today's head.
- Section 62's "a bare card attaches nothing" flips: a bare card now attaches one picture.
- Component counts: the worst card and the wardrobe (section 59).

## Texts to update

`README.md` (the *Cosmetics* paragraph: "adds a banner"), `guide/cailloux.md` and `guide/plynlings/soins.md`
(« thème de carte »), `/help` and `/plynling help` where they describe a thème (both near 6 000 characters: swap words,
add none), `CosmeticCatalog`'s slot description, `docs/agents/plynling/art.md`, `docs/agents/economy/cosmetics.md`,
`docs/agents/economy/inventory.md` (thème `Banner`), `tools/plynling-art/README.md`, `CHANGELOG.md`.

## Release

- **All 24 places ship together.** The work stays on its own branch until then: on `main`, an unrelated version
  bump would release it half-drawn.
- One minor version: 9.11.0 if nothing else has shipped by then.
- Before release: the card on the dev guild, on a desktop and on a phone. The mock-up only imitates Discord's
  layout, and the phone is where a taller card costs the most.
- The owner commits by hand.

## Left to the builder

- The segment's spelling in the file name, and how a memorial and an empty place are written as looks.
- Each place's colours and composition, within the rules above.
- The gallery's alt text (« Un Cèpe dans une clairière » or similar).
- Whether the first card after a restart needs more warming up than one look.
