# Garden — `/garden`, plots, produce, neighbours

`/garden view [user]` and `/garden stats [user]` (`GardenModule`, guild-only, public), `GardenService`,
`GardenComponentHandler` (`gdn:` verbs), the `prod.*` items, the `voisin` badge, the ledger behind the stats.
The stats (9.5.0): `docs/superpowers/specs/2026-12-15-garden-stats-design.md`. Design and why: `docs/superpowers/specs/
2026-12-07-garden-design.md`. Read `economy.md` (and `economy/inventory.md`, *Produce*) before touching
selling or the dashboard, `plynling.md` (*The card and care*) for the retired garden foods, `xp.md` for
badges. The 9.1.0 rework (units, ten types, paired unlocks, prices per type):
`docs/superpowers/specs/2026-12-14-garden-units-design.md`.

## What it is for, and what it must never become

A personal garden per (guild, user) that brings people back **without being a chore**. Sow, wait,
collect. **No watering, no upkeep, no streak, no "ready" DM, no loop.** Nothing is produced in under
8 hours, a ready harvest waits forever, nothing withers. Early on it earns about what `/work` does;
after months it earns several times more, a long-term reward kept in check by **plots that get dearer
one after another** and by the big enlargements. A new plot takes weeks to pay back. The garden belongs
to the person and survives every Plynling death; **the Plynling plays no part** (since 9.1.0 it eats
none of the produce: the four garden foods are off its menu).

## Rules a maintainer must not break

- **Times are computed, never ticked.** Sowing stores `SownAt`, `ReadyAt` and `Units`; a plot is ready
  when `now >= ReadyAt`, compared in memory (SQLite cannot translate `DateTimeOffset` comparisons).
  No `BackgroundService`, no write per pass. A "ready" DM, if it ever comes, is its own loop shaped
  like `WorkReminderService`, with its own interval.
- **Sowing is paid** (9.4.0, the owner's call: a price per crop, scaled with size). `Product.Seed` is
  the size-1 price at home; `GardenRules.SeedPrice` multiplies it by the same size and guest factors
  as the units (never under 1, halves up), charged by `SowAsync` in the same unit as the sowing and
  logged `spend.garden` with plots and enlargements. A seed price is always under the harvest's
  value, every type and size (the checks). The sow menu's label carries it, and its id the size it
  priced: `gdn:seed:{plot}:{size}`; a plot enlarged since, or a pre-9.4.0 `gdn:sow:{plot}` menu
  (no price shown), is `Stale` and charges nothing.
- **Units and `ReadyAt` are fixed at sowing.** Enlarging a plot or retuning a number changes the
  *next* sowing only, never one in the ground. `GardenPlot.Sowing` (+1 per sow) separates one
  production from the next: helps and "who helped" read `(PlotId, Sowing)`.
- **A harvest is in real units, at kitchen-garden scale** (9.1.0, the owner's pick over a farm scale):
  each product has a `Unit` (kg, litre, botte, sac, pot, boîte de 6, douzaine, bouquet…), a `Noun`
  for the amount line (« 16 kg de carottes ») and a price **per unit** that differs by type; a type
  has an area (`AreaOne` in m², ares, trees, hives…), and size `s` multiplies units and area by
  1 + 0.5 × (s − 1) (size 6 is ×3.5; private to `GardenRules`, read through `Units` and `Area`).
  Words go through `GardenText.Amount`, `PriceLabel`, `AreaLabel` and `ItemCatalog.Amount`,
  `QuantityLabel`, `CountLabel`, `HeldLine` (pickers); never format a quantity by hand. The admin
  dashboard's « Produits récoltés » (`item.harvested`) adds these units up, kilos, litres and pieces
  alike: a rough volume, ten to twenty-five times the pre-9.1.0 count from the update on. **Types
  open in pairs** where the owner asked (Rucher with Verger, Pêcherie with Élevage), and level 1
  opens Potager and Jardin d'aromates. The Jardin de simples (9.2.0, medicinal plants, the Sauge's
  trade in `village-lore.md`) opens alone at 12, the only type past 10; romarin, thym and sauge are
  guests there (`AromatesSimples`), at home in the aromates. It earns like the Verger, Rucher and
  Vigne, under the Pêcherie, so the simulation never buys it: a taste pick, not the best buy.
- **Append-only keys**: plot-type keys, `prod.*` product keys (stored as items), the four
  `PlynlingFood` names (`food.<name>`, `meal.food.<name>`), the `EconomyLog` metric keys
  (`earn.produce`, `spend.garden`, `act.harvest`, `act.garden_help`, `item.harvested`), the `voisin`
  badge key, and `GardenOutcome` (new members **appended only**: `AlreadyReady`, `Stale` were).
  The garden level is **not capped** (9.3.0, the owner's call): `LastUnlockLevel` (20) is the last
  level that opens something, and past it the level keeps climbing the same curve, opening nothing.
  `LevelCeiling` (1,000,000) only keeps `XpFor` inside a long and bounds `LevelFor`'s binary search;
  it is not a game cap and no card shows it.
  The garden level is **derived from XP**, never stored, so the curve retunes with no migration —
  unless it is rescaled: 9.1.0 counted XP ten times finer (`XpFor` exactly ×10 after rounding,
  harvest and help XP ×5, each level twice as slow: the owner's call), and the data migration
  `ScaleGardenXp` multiplied stored XP by 10 so nobody changed level. A future rescale does the same,
  with the checks pinning the thresholds to the old ones.
- **Helps.** One per helper per garden per Paris day (`AppTime.DayKey`), enforced by the unique
  index `(GuildId, OwnerId, HelperId, Day)` on `GardenHelp` and not by a check alone; at most
  `MaxHelps` (3) per production; each cuts 10 % of the time still left; never one's own garden,
  never a bot, never an idle or ready plot. **Help XP is capped**: only a helper's first
  `HelpXpPerDay` (5) helps of a Paris day, across gardens, pay `HelpXp`; later ones still cut and
  count for `voisin` (counted from `GardenHelp` rows by `Day`; the helper's profile `Version` makes
  two simultaneous helps recount). **Helping is a button on a plot's card** (`gdn:help:{owner}:{plot}`),
  shown to anyone but the owner on a growing plot with helps left; the handler still turns the owner
  away (`OwnGarden`). The unique-index race is caught by `EconomySave.IsRace`, which retries
  both the unique violation and `DbUpdateConcurrencyException`. `voisin` is incremented by the handler after the service
  accepts (not for refusals).
- **The ledger** (`GardenLedgerEntry`, 9.5.0): one row per harvest (one per plot collected), seeds
  of a sowing, plot bought and enlargement, added by `GardenService.Ledger` **in the action's own
  save**, so a refusal, a `Stale` or a failed attempt writes nothing (a retry clears the tracker).
  `Kind` (`GardenEntryKind`) is an append-only int. `Cailloux` is always positive: a harvest's value
  at that day's price (`ItemCatalog.UnitSellPrice`), stored so a price change or a market never
  rewrites the past, or what was paid. `PlotId` is null for `Plot` (no id before the save); `Day`
  (`AppTime.DayKey`) lets a window filter in SQL. It is a dated event log on purpose, not totals +
  buckets: one person's history, read whole by `StatsAsync`, and a future Wrapped reads any window
  from it and `GardenHelp`. **No backfill**: per-crop figures, value and spending start at 9.5.0
  (plot prices changed twice, seeds are new), so the card says since when; the harvest count
  (`GardenProfile.Harvests`) and the helps (`GardenHelp`) are complete since launch.
- **Every write is an `EconomySave.RetryAsync` unit** that re-reads, re-checks, changes and saves
  once, so a double click or a race ends in one `Done` and one refusal (a harvest is never paid
  twice). `GardenPlot` and `GardenProfile` carry the `Version` token (`AppDbContext.BumpVersions`).
  Inventory goes through `InventoryService.AddAsync`, the wallet through
  `PebbleService.GetOrCreateWalletAsync`, in the same unit.
- **Price pinning (`Stale`).** The confirm ids carry what the person saw: `gdn:pick:{owner}:{plotsOwned}:{price}`
  (9.1.0; the older `gdn:type:{owner}:{plotsOwned}` still routes, and always answers `Stale`, since it
  showed the flat price) and `gdn:growok:{plot}:{toSize}`. A price that no longer matches is `Stale` too. If the plot count or the next size moved since, the service
  returns `Stale` and charges nothing, so a card left open cannot buy at a price the person never
  saw (each size costs more, and so does each new plot since 9.1.0).
  Keep the numbers in the ids when editing them. « Tout récolter » carries its page
  (`gdn:harvall:{owner}:{page}`), and a plot's card computes its page (`GardenCards.PageOf`), so
  « Retour » and a refusal land on the page the plot is on, not page 0.
- **Two levels: an overview and a plot's card** (9.0.0, the owner's call). The overview is one
  line per plot with « Ouvrir » (`gdn:plot:{owner}:{plot}`), plus « Tout récolter » and « Acheter
  une parcelle » for the owner; everything else is on the plot's card (`BuildPlot`: sow, harvest,
  enlarge, help, who helped, the next size's price). Sowing returns to the overview; a harvest, an
  enlargement or a help redraws the plot's card. **No emoji on the titles nor on « Tout récolter »,
  « Acheter une parcelle » and « Récolter », no « next level opens » line on the card, and a level-up
  says the level only** (the owner's call).
- **The stats card** (`GardenCards.BuildStats`, `GardenStatsCard.cs`; numbers from the pure
  `GardenStats.Compute`): tabs « Résumé » and « Cultures » (`gdn:stats:{owner}:{tab}:{page}:{back}`),
  the Cultures pager its own verb (`gdn:statpg:…`), « Retour » to the overview (`gdn:page`) on page
  `back`, the overview page « Statistiques » was clicked on (0 from `/garden stats`), opened by
  `/garden stats` or « Statistiques » on the overview (anyone's). Every stats control follows
  « Ouvrir »'s rule: in place on a message the clicker opened, ephemeral on anyone else's. Ties
  (favourite, most profitable, best neighbour) go to the latest; « la plus rentable » is only a crop
  that earned more than its seeds (none shown otherwise). « Cultures » also lists a crop sown and not
  yet harvested (0 récolte, its seeds as a loss). The lines are in the third person (« Meilleur
  voisin »): visitors see the card too. A helper's profile with no plot is no garden here, as in
  `/garden view`. No pressure stats: no streak, no "days missed", no "time a harvest sat ripe".
- **`gdn:page` checks the clicker against the message's opener** (`InteractionMetadata.User`, the
  clicker if Discord omits it). The card is redrawn for the opener, so a visitor's card stays a
  visitor's whoever clicks; « Retour » is `gdn:page`. **« Ouvrir » is anyone's**: on a message the
  clicker opened it redraws in place; on someone else's (an owner's posted card) it answers with the
  plot's card **ephemerally**, so a neighbour helps without taking the card over (a help made there
  keeps its line private). « Non » under the enlarge step is `gdn:plot`, back to the plot.
- **« Tout récolter » is live while anything is in the ground**, not only when something was ripe at
  drawing time: a card left open must still harvest once a countdown passes (too early → `NotReady`,
  which redraws).
- **The plot verbs (`seed`, `sow`, `harv`, `growok`) don't start the clicker's garden** (`RunAsync(start:
  false)`): a passer-by clicking a posted card gets `NotOwner`, not a garden of their own.
- **Owner verbs refuse a non-owner privately before touching the database**; every handler defers
  first (the Pi's database can outrun 3 s). Each control has its own verb (`plot`, `seed` (and the old `sow`), `harv`,
  `harvall`, `buy`, `pick` (and the old `type`), `grow`, `growok`, `help`, `page`); every card stays under 40 components
  (measured at its worst by the checks, 6 plots a page) with no duplicate custom-id.
  **The Champ's sow menu is full** (Potager + Champ crops = 25, Discord's cap, since 9.1.1): one
  more Potager or Champ crop needs a second menu first; the checks fail past 25.
- **Produce is an item** (`ItemKind.Produce`, appended): sells at `ItemCatalog.UnitSellPrice`, not the
  rarity table, logged `earn.produce`; trades and gifts like any item. Its page is « Récoltes »
  (`InventoryPage.Produce`); everything held with every icon uploaded passes 6000, so past the
  budget it shows the plain emoji, then drops the prices (like the wardrobe dropping names).
  **No drawn icons for now** (the owner's call, 8.34.5): a product shows
  its catalogue emoji (`GardenText.ProductEmoji`), the first icons' `pr_` emojis are retired
  (`ItemEmojis.RetiredPrefixes`), and why they failed is in `tools/item-art/VERDICTS.md`.
  `GardenCatalog` never reads `ItemCatalog` (cross-file static order); the catalogue goes the other
  way in `ItemCatalog.BuildAll`.
- **Plynlings no longer eat produce** (9.1.0, the owner's call): the four garden foods stay in
  `PlynlingCatalog.Foods` (append-only `PlynlingFood`) but off the menu (`FoodInfo.OnMenu`,
  `MenuFoods`), and feeding one returns `CareOutcome.OffMenu` before anything is taken. `NoStock` and
  its line stay, now unreachable, in case a pantry food ever comes back.
- **No member XP, no `PlynlingScore`, no `Patronage`.** The garden has its own XP (harvests, helps).
  Only the `voisin` badge (a palier counted like `nanny`, stored in `MemberBadge.Count`) reaches
  the member side.

## The owner's test tools (`/debug garden`)

`show` (the raw profile and plots: XP and next level, each plot's id, size, sowing, sown and ready
times, helps, and the user's helps today against `HelpXpPerDay`), `ripen` (every growing crop ready
now), `level` (XP set to the start of a level, to open types and crops), `helps` (forgets the helps a
person gave today, to retry the once-a-day rule and the XP cap; the plots keep their counts and
cuts), `reset` (`confirm` required: profile, plots and the helps received deleted; inventory,
cailloux and the `voisin` badge stay; the ledger goes, so the stats start over). Owner only, on a server, ephemeral
(`DebugModule.Garden.cs`, the `GardenService` debug methods). None is a player action: no
`EconomyLog` metric, no badge, no XP until a ripened crop is actually harvested.

## The numbers

They live in `Helpers/Garden/GardenCatalog` (types, products) and `GardenRules` (units, plot and
enlargement prices, XP curve, help cut). **They are retuned only through `-- garden-sim`**
(`tests/ProjectSYNCS.Checks`, sections 77–78: a casual player, one look a day, and a regular one,
three), who each buy the best-paying open type. It fails if plot 2 pays back outside 30–75 days or a
later plot past 120, if the regular player owns fewer than 6 plots or is under level 15 after a year,
or if the casual one is under level 3 on day 30. **Incomes are printed, not failed** (the 9.1.0 run:
124–142 a day on days 60–90, about 1,300–1,500 on days 335–365, against 97.5 for `/work`). A quantity
may move by ±25 % at most to meet a band, recorded in the spec's table. The simulation stops buying
at 100 plots (`SimPlotCap`) and prints when it does: a price that stops rising hung it once. Change a
number, re-run the simulation, keep every band green; never tune by feel. Every level up to `LastUnlockLevel` (20) must unlock something; a crop or type
opening past 20 raises `LastUnlockLevel` with it (the checks fail otherwise).
**Seed prices** (9.4.0) started at a share of each crop's size-1 harvest value, rounded: 10 % for
annual plants (Potager, Champ, aromates, simples, Parterre), 5 % for the rest (trees, vines, hives,
animals, fish: restocking, not reseeding). 8 % across the board broke the later-plot band (the
regular player's plot 7 at 121 days); the split kept it at 117.5. Incomes and paybacks in the
simulation are net of seeds, and each player starts with `StartMoney` (20) for the first seeds.
Income on days 60–90 fell from 124–147 to 95–121 a day. Retune a crop's `Seed` like any number.
**The enlargement prices are the owner's figures** (2,560, 10,240, 20,480, 40,960, 81,920 for sizes
2–6, every type; 5 and 6 added in 9.1.0): a late-game sink, not tuned by the simulation. **So is the
plot price** (9.1.0, the owner's pick over a plot cap): 2,560 for the second plot, then half again for
each one after (`SecondPlotPrice`, `PlotPriceGrowth`), rounded to tens. At the flat 9.0.0 price a plot
paid back in a month whatever the count, and a player bought them without end (about 10,000 a day
after a year).

## Kept open (not built)

- **Workshops**: a plot type whose "crop" is a recipe taking `prod.*` items when it starts (the
  `Recipes.cs` shape): mill, oven, press.
- **A market**: `UnitSellPrice` turning dynamic from a per-product daily sales table.
- **A ready DM**, opt-in.
- A garden leaderboard (from `GardenProfile`), villager orders, produce in cosmetic recipes.
- **A Wrapped**: the year's ledger rows and `GardenHelp` rows hold everything it needs.

The model has room for all of these: add types and products at the end, never reorder.
