# Auras that fill the place

Status: approved by the owner on 2026-12-24. Plan: `docs/superpowers/plans/2026-12-24-plynling-card-auras.md`. Follows `2026-12-23-plynling-decors-design.md` and
`2026-12-24-plynling-bigger-accessories-design.md`, which announced it as the next project.

## Why

An aura is what a Plynling is « entouré de », and people pay 1 200 to 3 600 cailloux for one or craft it. On the card it is three to
five specks close to the body, in a picture three times wider than that, in front of a place that moves more than they do.

## Goals

- On the card, an aura fills the place, and **the place answers**: its light, its ground or both change with it.
- Each of the 13 has an idea of its own, recognised at a glance.
- Every pair of place and aura works: 24 × 13, for every species, stage, mood and outfit.

## Not in this project

- Visits, events, the journal, stats and announcements: they keep today's auras round the body, the rain's two little clouds included.
- New auras, prices, names, or which faces show one: a frozen or sick Plynling still has none, and its place is back in its own light.
- The empty place of the shop, and graves: nobody there, so no aura.

## What would make it a failure

- A Plynling hard to see, or in anything but its own colours. Nothing passes in front of it.
- A picture that flashes. Beyond being unpleasant, a flash over the whole picture is dangerous for some people.
- A place nobody recognises any more: the thème was paid for too.
- Something on the ground that covers what stands there (the first mock-up's puddle over the stone basin).
- Clouds with the rain (the owner's word), or anything crossing the picture sideways (the standing rule).
- A card noticeably slower to draw.

## Approaches

**How much an aura does** (mocked up, moving, on bubbles, petals, fireflies and rain)

1. Bigger, round the body. Safe, and hardly seen.
2. The whole place, with depth. Livelier, but fireflies in daylight stay invisible.
3. **The place answers: picked by the owner.** The second, plus light and ground.

**Where the light comes from** (builder's call)

1. **The bot recolours the place: chosen.** One colour per aura, on the place's 96×44 cells: no new pictures.
2. Every place drawn again in each light: about 190 more files, to redo whenever a place changes.

**Keeping the Plynling visible in a darker place** (builder's call, after looking)

1. **Nothing round it, and a check that refuses a bad pair: chosen.** Its own bright colours stand out on a dark place.
2. A pool of the place's normal light round it: a spotlight. A glow along its outline: a sticker. Both drawn, both worse than nothing.

## What players see

« Three depths » means: tiny and pale far away, middle-sized, and a few big ones close to us, at the sides only.

| Aura | In the air | The place answers |
|---|---|---|
| Scintillements | stars twinkling at three depths | glints on the ground near its feet |
| Bulles | bubbles rising at three depths, some popping | a few bubbles sitting on the ground |
| Pétales | petals swaying down at three depths | a carpet of petals, thickest at its feet |
| Flocons | snow at three depths | thin patches of snow on the ground, closer round its feet, a colder light |
| Feuilles mortes | leaves tumbling down | a small heap of leaves, a golden light |
| Lucioles | fireflies near and far, blinking in turn | **night falls**, and each one lights what is round it |
| Mouches | more flies, three of them close to us | nothing: the owner had the apple core removed |
| Confettis | paper flipping as it falls, at three depths | confetti and two curled streamers on the ground |
| Éclairs | zigzag bolts striking left and right in turn, each fading as the next begins | a storm's dark violet light, which stays steady, and arcs of current on the ground |
| Étoiles filantes | streaks high in the sky, on both sides | night falls, and a fallen star glows on the ground |
| Carpes koï | koï of three sizes, each on its own slow oval, as today | the place is under water: a blue-green light, ripples of light on the ground |
| Petits cœurs | hearts rising at three depths | a rosy light, a few small hearts on the ground |
| Gouttes de pluie | rain near and far, **no clouds** | a grey light, puddles with rings, splashes |

- **Lights stay lit**: the moon, the sun, flames, lamps and windows keep their colours in every light (a sun at night passes for a moon).
- **A place already dark hardly darkens**: the night sky, the embers, the northern lights.
- **What lies on the ground stays in the middle** (columns 28 to 68, from row 36 down), the one part every place leaves free.
- A lantern in its hand is worth more at night: its light is drawn over the place, as today.

## How it works

- **Order**: the place, its light, the aura, then the finished Plynling with its hat, items and marks. Since the aura lies under it, nothing can
  pass in front of it, and one drawing per aura serves the 14 shapes and every hat.
- **`air/<aura>.webp`**: 16 frames, transparent, 96×44, **one pixel a cell**, enlarged by the bot. 13 small files, and a few hundred KB in memory
  while drawing instead of 17 MB for a full-size loop.
- **`air/lights.json`**: for each place, the colours that stay lit and, for each aura that changes the light, three ready-made multipliers (the light's
  colour and how much of it this place takes, already combined): the bot and the drawings can't disagree.
  Written by `python export.py air`, also run by `layers`. The lit colours are **declared by each place's drawing**: guessing them from their brightness
  kept sand, cherry blossom and autumn leaves glowing in the dark.
- **The painter** recolours each cell once, not each of its 64 pixels. `PlynlingLook`, the file names, the cache and `CardSend` do not change.
- **Fallback**: an aura without its `air/` file is today's one round the body; no usable table means no change of light. The card always goes out.

## Checks

- Each aura of the catalogue has its file: 96×44, 16 frames, and nothing in `air/` that no aura asks for.
- Each place declares its lit colours (or says it has none), and really uses them.
- **Every Plynling stays readable**, for all 24 places × each light × 14 shapes: at most 15 % of its outline lost. An edge is lost when neither it nor the cell just
  inside it differs from what is behind (ΔE 20). With seven first colours, not tuned, 30 of 2 352 cases
  fail, in 15 pairs of place and light (13 cases in the rain, 1 at night); the worst is the baby Rosé on the velvet stage in the golden light (50 %). Those pairs take
  less light, or a better colour.
- **No flash**: from one frame to the next, the picture's average light moves by 2 % at most, for every aura.
- Its pixels are the Plynling's own: the same card with and without the aura differs only where the Plynling isn't.
- Nothing solid on the ground outside the middle; no loop that jumps; no column of particles that drifts sideways.
- Pictures without a place, visits included, do not change by one pixel.
- A missing file or table gives today's aura, or the place in its own light.
- `BigItemChecks.TheAuraFitsTheHat` and `BackdropChecks.ThePlaceGoesUnder` test today's order (the aura last): they are rewritten for the new one.
- **Time**, in Release, as the median of alternating runs: at most 10 % above the same card today. The mock-ups cost the encoder 2 % more (187 ms
  against 183); recolouring and the extra file are not measured yet. Over the limit: fewer frames change, or fewer particles.

## Order of work

1. The engine and the light, with the four auras already mocked up, drawn properly. **The owner looks at them, moving.**
2. The nine others. **The owner looks at them, moving**, then at the 24 places in each light.
3. Notes, version 9.13.0, one review of the whole, and a look in Discord.

## Left to the builder

- The exact colour of each light, and how much each place takes, within the checks.
- How many particles, their shapes and their paths: calm enough that the Plynling is seen first.
- Keeping the mood marks (heart, sweat, « z ») clear: no big particle near the cap's right side.
