# Garden — `/garden`, plots, produce, neighbours

`/garden view [user]` (`GardenModule`, guild-only, public), `GardenService`, `GardenComponentHandler`
(`gdn:` verbs), the `prod.*` items, the `voisin` badge. Design and why: `docs/superpowers/specs/
2026-12-07-garden-design.md`. Read `economy.md` (and `economy/inventory.md`, *Produce*) before touching
selling or the dashboard, `plynling.md` (*The card and care*) for the garden foods, `xp.md` for badges.

## What it is for, and what it must never become

A personal garden per (guild, user) that brings people back **without being a chore**. Sow, wait,
collect. **No watering, no upkeep, no streak, no "ready" DM, no loop.** Nothing is produced in under
8 hours, a ready harvest waits forever, nothing withers. It stays a fraction of `/work` + `/daily`,
and a new plot takes weeks to pay back. The garden belongs to the person and survives every
Plynling death; **the Plynling plays no part** beyond eating four of its crops.

## Rules a maintainer must not break

- **Times are computed, never ticked.** Sowing stores `SownAt`, `ReadyAt` and `Units`; a plot is ready
  when `now >= ReadyAt`, compared in memory (SQLite cannot translate `DateTimeOffset` comparisons).
  No `BackgroundService`, no write per pass. A "ready" DM, if it ever comes, is its own loop shaped
  like `WorkReminderService`, with its own interval.
- **Units and `ReadyAt` are fixed at sowing.** Enlarging a plot or retuning a number changes the
  *next* sowing only, never one in the ground. `GardenPlot.Sowing` (+1 per sow) separates one
  production from the next: helps and "who helped" read `(PlotId, Sowing)`.
- **Append-only keys**: plot-type keys, `prod.*` product keys (stored as items), the four
  `PlynlingFood` names (`food.<name>`, `meal.food.<name>`), the `EconomyLog` metric keys
  (`earn.produce`, `spend.garden`, `act.harvest`, `act.garden_help`, `item.harvested`), the `voisin`
  badge key, and `GardenOutcome` (new members **appended only**: `AlreadyReady`, `Stale` were).
  The garden level is **derived from XP**, never stored, so the curve retunes with no migration.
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
- **Every write is an `EconomySave.RetryAsync` unit** that re-reads, re-checks, changes and saves
  once, so a double click or a race ends in one `Done` and one refusal (a harvest is never paid
  twice). `GardenPlot` and `GardenProfile` carry the `Version` token (`AppDbContext.BumpVersions`).
  Inventory goes through `InventoryService.AddAsync`, the wallet through
  `PebbleService.GetOrCreateWalletAsync`, in the same unit.
- **Price pinning (`Stale`).** The confirm ids carry what the person saw: `gdn:type:{owner}:{plotsOwned}`
  and `gdn:growok:{plot}:{toSize}`. If the plot count or the next size moved since, the service
  returns `Stale` and charges nothing, so a card left open cannot buy at a price the person never
  saw (each size costs more; plots are flat today, but the pin stays so a retune needs no new id).
  Keep the numbers in the ids when editing them. « Tout récolter » carries its page
  (`gdn:harvall:{owner}:{page}`), and a plot's card computes its page (`GardenCards.PageOf`), so
  « Retour » and a refusal land on the page the plot is on, not page 0.
- **Two levels: an overview and a plot's card** (8.37.0, the owner's call). The overview is one
  line per plot with « Ouvrir » (`gdn:plot:{owner}:{plot}`), plus « Tout récolter » and « Acheter
  une parcelle » for the owner; everything else is on the plot's card (`BuildPlot`: sow, harvest,
  enlarge, help, who helped, the next size's price). Sowing returns to the overview; a harvest, an
  enlargement or a help redraws the plot's card. **No emoji on the titles, no « next level opens »
  line on the card, and a level-up says the level only** (the owner's call).
- **`gdn:page` checks the clicker against the message's opener** (`InteractionMetadata.User`, the
  clicker if Discord omits it). The card is redrawn for the opener, so a visitor's card stays a
  visitor's whoever clicks; « Retour » is `gdn:page`. **« Ouvrir » is anyone's**: on a message the
  clicker opened it redraws in place; on someone else's (an owner's posted card) it answers with the
  plot's card **ephemerally**, so a neighbour helps without taking the card over (a help made there
  keeps its line private). « Non » under the enlarge step is `gdn:plot`, back to the plot.
- **« Tout récolter » is live while anything is in the ground**, not only when something was ripe at
  drawing time: a card left open must still harvest once a countdown passes (too early → `NotReady`,
  which redraws).
- **The plot verbs (`sow`, `harv`, `growok`) don't start the clicker's garden** (`RunAsync(start:
  false)`): a passer-by clicking a posted card gets `NotOwner`, not a garden of their own.
- **Owner verbs refuse a non-owner privately before touching the database**; every handler defers
  first (the Pi's database can outrun 3 s). Each control has its own verb (`plot`, `sow`, `harv`,
  `harvall`, `buy`, `type`, `grow`, `growok`, `help`, `page`); every card stays under 40 components
  (measured at its worst by the checks, 6 plots a page) with no duplicate custom-id.
- **Produce is an item** (`ItemKind.Produce`, appended): sells at `ItemCatalog.UnitSellPrice`, not the
  rarity table, logged `earn.produce`; trades and gifts like any item. Its page is « Récoltes »
  (`InventoryPage.Produce`). **No drawn icons for now** (the owner's call, 8.34.5): a product shows
  its catalogue emoji (`GardenText.ProductEmoji`), the first icons' `pr_` emojis are retired
  (`ItemEmojis.RetiredPrefixes`), and why they failed is in `tools/item-art/VERDICTS.md`.
  `GardenCatalog` never reads `ItemCatalog` (cross-file static order); the catalogue goes the other
  way in `ItemCatalog.BuildAll`.
- **Garden foods are pantry-only** (`FoodInfo.ItemKey`, `PantryOnly`): no shop price, no `food.*`
  twin, `CareOutcome.NoStock` before `TooPoor`, so a missing carrot never falls back to cailloux.
- **No member XP, no `PlynlingScore`, no `Patronage`.** The garden has its own XP (harvests, helps).
  Only the `voisin` badge (a palier counted like `nanny`, stored in `MemberBadge.Count`) reaches
  the member side.

## The owner's test tools (`/debug garden`)

`show` (the raw profile and plots: XP and next level, each plot's id, size, sowing, sown and ready
times, helps, and the user's helps today against `HelpXpPerDay`), `ripen` (every growing crop ready
now), `level` (XP set to the start of a level, to open types and crops), `helps` (forgets the helps a
person gave today, to retry the once-a-day rule and the XP cap; the plots keep their counts and
cuts), `reset` (`confirm` required: profile, plots and the helps received deleted; inventory,
cailloux and the `voisin` badge stay). Owner only, on a server, ephemeral
(`DebugModule.Garden.cs`, the `GardenService` debug methods). None is a player action: no
`EconomyLog` metric, no badge, no XP until a ripened crop is actually harvested.

## The numbers

They live in `Helpers/Garden/GardenCatalog` (types, products) and `GardenRules` (units, plot and
enlargement prices, XP curve, help cut). **They are retuned only through `-- garden-sim`**
(`tests/ProjectSYNCS.Checks`, sections 77–78: a casual player, one look a day, and a regular one,
two or three), which fails if a plot pays back outside its band, if garden income outgrows its share
of `/work` + `/daily`, or if level 20 lands outside its target. Change a number, re-run the
simulation, keep every band green; never tune by feel. Every level up to 20 must unlock something.
**The enlargement prices are the owner's figures** (2,560, 10,240, 20,480 for sizes 2–4, every type,
8.35.0): a late-game sink, not tuned by the simulation. **So is the plot price**: every new plot
costs `FlatPlotPrice` (2,560, 8.37.0). The simulation earns from the garden alone, so its plot and
level bands fail at these prices; the retune is deferred (the owner's call).

## Kept open (not built)

- **Workshops**: a plot type whose "crop" is a recipe taking `prod.*` items when it starts (the
  `Recipes.cs` shape): mill, oven, press.
- **A market**: `UnitSellPrice` turning dynamic from a per-product daily sales table.
- **A ready DM**, opt-in.
- A garden leaderboard (from `GardenProfile`), villager orders, produce in cosmetic recipes.

The model has room for all of these: add types and products at the end, never reorder.
