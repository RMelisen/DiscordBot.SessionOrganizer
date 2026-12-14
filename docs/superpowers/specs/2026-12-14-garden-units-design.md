# Garden: real units, 10 plot types, 64 products, size 6 — design

Date: 2026-12-14. Ships inside 9.1.0 (not yet committed, so no new version).

## Why

The owner wants the garden to read like a real one: harvests in kilos, litres, bunches and pieces,
plots measured in m², ares, trees, rows or hives, prices that make sense next to each other —
**kitchen-garden scale** (the owner's pick over a farm scale): small plots, quantities a family
garden would give, prices close to real euros (1 caillou ≈ 1 €). Many more products and four new
plot types; several products open at the same level, more at level 1, and products are **not**
more profitable level after level: some are deliberately poor, for variety. A new plot should pay for itself **long term but not too much**: about two months
at first, slower for each plot after (see *Plot price*).

## What changes

1. **Units as labels.** Stock stays whole numbers; each product says what one unit is (1 carotte =
   1 kg, 1 œufs = a box of 6, 1 basilic = a bunch). One helper writes « 16 kg de carottes »
   wherever produce is shown: the plot card, harvest lines, the « Récoltes » page, selling, gifts
   and trades. Prices read « 1 caillou le kg ». No migration.
2. **Plot sizes in real units**, each size step the same +50 % as the harvest (sizes 1 → 6).
3. **Max size 6** for every type (size 6 = ×3.5). Enlargement prices 2,560 / 10,240 / 20,480 /
   40,960 / 81,920 for sizes 2 to 6 (the last two are my proposal, doubling).
4. **Four new plot types** (appended; type keys are stored): Jardin d'aromates, Basse-cour,
   Parterre de fleurs, Vigne.
5. **40 new products** (64 in all), appended to the catalogue (keys are stored). Every level 2–20
   still opens something; six products open at level 1.
6. **Cerise and châtaigne in the Verger.** The foraged collectibles of the same names are renamed
   on screen « Cerise sauvage » and « Châtaigne sauvage » (their keys `col.cerise`,
   `col.chataigne` stay), since no two items may print the same name.
7. **Plynlings no longer eat produce**: carotte, pomme, miel and œufs leave the feeding menu. The
   enum names and their counters stay (append-only); held produce stays sellable.

## The plot types

| Type | Opens at | Size 1 → 6 | Grows |
|---|---|---|---|
| Potager (free) | 1 | 4 → 14 m² | vegetables |
| Jardin d'aromates ★ | 1 | 1 → 3,5 m² | herbs, in bunches |
| Basse-cour ★ | 3 | 20 → 70 m² | small animals |
| Champ | 4 | 2 → 7 ares | grain and field crops, plus every Potager crop |
| Parterre de fleurs ★ | 5 | 4 → 14 m² | flowers, in bouquets |
| Verger | 7 | 2 → 7 arbres | fruit and nuts |
| Rucher | 7 | 2 → 7 ruches | honey, wax, pollen |
| Vigne ★ | 9 | 2 → 7 rangs | grapes (wine waits for the workshops) |
| Élevage | 10 | 100 → 350 m² d'enclos | large animals |
| Pêcherie | 10 | 20 → 70 m² d'étang | fish and seafood |

A Potager crop grown in a Champ gives 1.5× the Potager quantity (a field row, not 50 times the
bed: that would break the economy).

## The products (size 1; size n multiplies the quantity by 1 + 0.5 (n − 1))

"1 look/day" is what one plot earns per day for someone checking once a day (a crop ready
between two looks waits for the next one). ★ = new product. XP follows grow time like today
(8 h → 5, 12 h → 10, 16–24 h → 15, 36 h → 25, 48 h → 30, 60 h → 35, 72 h → 40, 96 h → 50,
120 h → 60); existing products keep theirs.

### Potager

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🥕 carotte | 1 | 8 h | 16 | kg | 1 | 16 |
| 🥬 salade | 1 | 12 h | 24 | pièce | 1 | 24 |
| 🫘 haricots ★ | 1 | 24 h | 6 | kg | 4 | 24 |
| 🥒 courgette ★ | 1 | 24 h | 16 | kg | 2 | 32 |
| 🧅 poireau | 2 | 24 h | 12 | kg | 3 | 36 |
| 🍅 tomate | 3 | 48 h | 32 | kg | 3 | 48 |
| 🫛 petits pois ★ | 4 | 36 h | 8 | kg | 5 | 20 |
| 🎃 potiron | 5 | 72 h | 12 | pièce | 12 | 48 |
| 🧄 ail ★ | 6 | 72 h | 6 | kg | 8 | 16 |
| 🍓 fraise ★ | 7 | 48 h | 6 | kg | 8 | 24 |
| 🫑 poivron ★ | 8 | 48 h | 12 | kg | 4 | 24 |
| 🍈 melon ★ | 9 | 72 h | 12 | pièce | 4 | 16 |
| 🍆 aubergine ★ | 9 | 48 h | 16 | kg | 3 | 24 |
| 🌶️ piment ★ | 11 | 48 h | 4 | kg | 10 | 20 |

### Jardin d'aromates ★

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🌿 basilic | 1 | 12 h | 16 | botte | 2 | 32 |
| 🌱 persil | 1 | 24 h | 12 | botte | 1 | 12 |
| 🍃 menthe | 2 | 24 h | 10 | botte | 2 | 20 |
| 🪴 thym | 4 | 72 h | 20 | botte | 2 | 13 |
| 🫚 gingembre | 8 | 96 h | 6 | kg | 10 | 15 |
| 💮 safran | 15 | 120 h | 4 | gramme | 30 | 24 |

### Basse-cour ★

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🥚 œufs (moved from Élevage) | 3 | 12 h | 20 | boîte de 6 | 2 | 40 |
| 🐦 caille ★ | 4 | 48 h | 12 | pièce | 4 | 24 |
| 🐇 lapin ★ | 6 | 72 h | 10 | pièce | 12 | 40 |
| 🦆 canard ★ | 8 | 96 h | 8 | pièce | 20 | 40 |
| 🍗 poulet (moved from Élevage) | 10 | 72 h | 18 | pièce | 15 | 90 |
| 🪿 oie ★ | 12 | 120 h | 4 | pièce | 35 | 28 |
| 🦃 dinde ★ | 14 | 120 h | 6 | pièce | 30 | 36 |

### Champ

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🌾 blé | 4 | 24 h | 16 | sac de 10 kg | 3 | 48 |
| 🥔 pomme de terre ★ | 4 | 48 h | 20 | sac de 25 kg | 4 | 40 |
| 🍺 orge | 6 | 36 h | 16 | sac de 10 kg | 4 | 32 |
| 🌽 maïs ★ | 6 | 72 h | 18 | sac de 10 kg | 3 | 18 |
| 🌸 lin | 8 | 60 h | 40 | kg | 4 | 53 |
| 🌻 tournesol ★ | 8 | 72 h | 50 | kg | 3 | 50 |
| 🥞 sarrasin | 11 | 72 h | 40 | kg | 5 | 67 |
| 🍚 riz | 14 | 96 h | 120 | kg | 2 | 60 |

### Parterre de fleurs ★

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🌷 tulipe coupée (« tulipe » clashed with the Tulipe accessory) | 5 | 48 h | 16 | bouquet | 4 | 32 |
| 🌹 rose | 7 | 72 h | 12 | bouquet | 8 | 32 |
| 🪻 lavande | 9 | 96 h | 20 | bouquet | 6 | 30 |
| 🌺 pivoine | 11 | 72 h | 12 | bouquet | 10 | 40 |

### Verger

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🍎 pomme | 7 | 48 h | 60 | kg | 2 | 60 |
| 🍒 cerise ★ | 7 | 48 h | 30 | kg | 4 | 60 |
| 🍐 poire | 9 | 72 h | 70 | kg | 3 | 70 |
| 🍋 citron ★ | 10 | 48 h | 50 | kg | 3 | 75 |
| 🫐 prune | 12 | 72 h | 60 | kg | 4 | 80 |
| 🥝 kiwi ★ | 14 | 72 h | 60 | kg | 3 | 60 |
| 🌰 noix | 16 | 120 h | 40 | kg | 10 | 80 |
| 🌰 châtaigne ★ | 17 | 120 h | 80 | kg | 4 | 64 |
| 🫒 olive ★ | 18 | 96 h | 40 | kg | 5 | 50 |

### Rucher

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🍯 miel | 7 | 36 h | 20 | pot de 500 g | 7 | 70 |
| 🏵️ pollen ★ | 11 | 48 h | 2 | kg | 25 | 25 |
| 🕯️ cire | 13 | 96 h | 32 | bougie | 10 | 80 |

### Vigne ★

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🍇 raisin | 9 | 96 h | 60 | kg | 3 | 45 |

### Élevage

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🥛 lait | 10 | 24 h | 90 | litre | 1 | 90 |
| 🐑 laine ★ | 16 | 120 h | 8 | toison | 15 | 24 |
| 🥓 porc | 17 | 120 h | 56 | kg | 9 | 101 |
| 🐐 lait de chèvre ★ | 18 | 24 h | 30 | litre | 2 | 60 |
| 🥩 bœuf ★ | 20 | 120 h | 30 | kg | 15 | 90 |

### Pêcherie

| Product | Level | Grows | Quantity | Unit | Price | 1 look/day |
|---|---|---|---|---|---|---|
| 🐟 poisson | 10 | 16 h | 8 | kg | 12 | 96 |
| 🐠 truite ★ | 11 | 48 h | 10 | kg | 14 | 70 |
| 🦑 calamar ★ | 13 | 48 h | 6 | kg | 15 | 45 |
| 🦞 écrevisses | 18 | 48 h | 8 | kg | 25 | 100 |
| 🦐 crevettes | 19 | 24 h | 6 | kg | 18 | 108 |
| 🦪 huîtres | 20 | 96 h | 48 | douzaine | 9 | 108 |
| 🦀 crabe ★ | 20 | 96 h | 10 | pièce | 15 | 37 |

Moved levels and types: miel 13 → 7, poisson 15 → 10, lait 12 → 10 (they open with their
types), cire 17 → 13; œufs (10 → 3) and poulet (14 → 10) move to the Basse-cour; haricots and
courgette open at 1. Grow times and XP of existing products are unchanged. Where real yields
would make a crop worthless I nudged them: potiron (3 a m²), cire (sold as candles: real hives
give little wax).

## Constraints met

- **A Discord menu holds 25 choices**: the Champ's sow menu lists its 8 crops plus the Potager's
  14 = 22; no other type passes 9. More Potager or Champ crops later need a second menu.
  (9.1.1 adds 3 and fills it: 25. The next Potager or Champ crop needs that second menu.)
- One emoji per product, except noix and châtaigne (both 🌰: there is no other nut emoji).
- No product prints the same name as another item (a check enforces it); hence the two foraged
  items renamed « sauvage ».
- Keys (types and products) are appended at the end of the catalogue, never reordered. The buy
  card lists types by opening level, not catalogue order.

## What it means

- An early Potager pays back in about 50–60 days on tomatoes or potirons; the Aromates and the
  Parterre are slower earners (they are about variety); the Élevage, Pêcherie and Basse-cour's
  poulet faster (about a month) for the second plot.
- **The garden earns more than it does today.** A dedicated player with several enlarged high
  plots could earn several times `/work` a day after months; the big enlargements are the sink.
  The simulation prints the real figure; I report it before shipping.

## Plot price (decided during the build, 2026-12-14)

The first simulation run hung: at the flat 2,560 a plot paid back in about a month whatever the
count, so the simulated player bought plots without end (100 plots by day 185–204, about 10,000
cailloux a day, never an enlargement). Asked how Phenixland held growth (it did not: over 1,000
plots, the player market was the brake) and offered a plot cap, a rising price or market
saturation, **the owner chose a rising price**: 2,560 for the second plot, then each new plot half
again the last, rounded to tens (3,840, 5,760, 8,640, 12,960, 19,440…). With it the simulated players
end the year with 8 plots at sizes 3–4 and earn about 1,300–1,500 a day (124–142 on days 60–90).
The simulation keeps a 100-plot safety cap so a price that stops rising cannot hang it again.

## The simulation

`GardenSimulation`'s bands are rewritten to these targets: the second plot pays back in 30–75
days for both players (40–75 at first; 30 matches the early animal plots above); no plot past the
second takes more than 120 (90 at first, before plots got dearer); the regular player owns 6
plots or more after a year; the year-end income is printed, not failed; the "never faster than
the plot before" band goes (later types are meant to pay faster); the level bands follow 9.1.0's
slower pace. The simulated players buy the best-paying type they can (not "the newest"). The
quantities above are the starting point: the simulation may move one by up to a quarter to keep a
band green, and every change is reported.

## Left to the builder

- Where the unit helper lives (`GardenText`), and how a non-garden item keeps « ×n ».
- French plurals and elision in unit lines (« 1 pot de miel », « 2 boîtes d'œufs »,
  « 1 kg d'ail »).
- Existing sowings keep their old quantity; held produce sells at the new prices.
- Where the foraged « Cerise » / « Châtaigne » names appear (guide, recipes, forage lines) and
  whether they need « sauvage » there too.
- Docs: `garden.md`, `plynling.md` (the four garden foods), the guide's potager page, README,
  `/help` if it lists foods, the 9.1.0 changelog entry.

## 9.1.1: 28 more crops (92 in all)

The owner asked for more crops wherever they fit. Each one is appended (new `prod.*` keys), earns per
day inside its type's existing range (it widens the choice, it is not a better crop), and takes its
XP from its grow time like the others. Level 1 now offers 8 crops (radis, ciboulette). The Champ's
sow menu reaches 25, Discord's cap. The simulation bands pass unchanged; no quantity was tuned.

| Type | Crop | Level | Grows | Size-1 harvest | Price |
|---|---|:-:|:-:|---|---|
| Potager | radis | 1 | 8 h | 12 bottes | 2 |
| Potager | épinards | 5 | 24 h | 8 kg | 4 |
| Champ | avoine | 9 | 36 h | 20 sacs de 10 kg | 3 |
| Aromates | ciboulette | 1 | 24 h | 12 bottes | 1 |
| Aromates | romarin | 3 | 72 h | 20 bottes | 2 |
| Aromates | coriandre | 5 | 24 h | 12 bottes | 2 |
| Aromates | sauge | 7 | 48 h | 16 bottes | 2 |
| Aromates | estragon | 10 | 48 h | 10 bottes | 3 |
| Basse-cour | œufs de caille | 5 | 24 h | 10 douzaines | 3 |
| Basse-cour | pintade | 11 | 96 h | 8 pièces | 15 |
| Parterre | muguet | 5 | 48 h | 12 bouquets | 3 |
| Parterre | dahlia | 8 | 72 h | 12 bouquets | 6 |
| Parterre | iris | 13 | 72 h | 12 bouquets | 8 |
| Parterre | lys | 15 | 96 h | 12 bouquets | 12 |
| Verger | abricot | 8 | 48 h | 30 kg | 4 |
| Verger | pêche | 11 | 72 h | 50 kg | 4 |
| Verger | figue | 13 | 72 h | 30 kg | 7 |
| Verger | noisette | 15 | 120 h | 30 kg | 10 |
| Rucher | propolis | 14 | 120 h | 100 g | 2 le gramme |
| Rucher | gelée royale | 17 | 120 h | 50 g | 6 le gramme |
| Vigne | feuilles de vigne | 10 | 24 h | 4 kg | 6 |
| Vigne | muscat | 13 | 96 h | 40 kg | 5 |
| Vigne | raisin noir | 16 | 120 h | 60 kg | 4 |
| Élevage | lait de brebis | 12 | 24 h | 20 litres | 3 |
| Élevage | agneau | 14 | 120 h | 30 kg | 12 |
| Pêcherie | moules | 12 | 48 h | 20 kg | 5 |
| Pêcherie | anguille | 16 | 96 h | 8 kg | 25 |
| Pêcherie | saumon | 17 | 72 h | 15 kg | 16 |

With everything held and every icon uploaded, the inventory's « Récoltes » page passed Discord's
6,000 characters: it now falls back to the plain emoji, then drops the prices, like the wardrobe.
Pêche takes 🍑, the real peach, so prune moves to 🫐.
