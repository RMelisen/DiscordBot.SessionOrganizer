# Le potager — `/garden`

A personal garden, Phenixland-style: plots that produce over real time, bought and enlarged over
weeks, with neighbours who give a hand. Read `docs/agents/economy.md` (inventory, selling, the
dashboard), `docs/agents/plynling.md` (*The card and care*, feeding from the pantry) and
`docs/agents/xp.md` (member badges) before building.

## Intent and why

The owner wants **more members coming back every day**. The inspiration is Phenixland, a French
farm browser game from the 2000s: you planted, waited, harvested and sold; you bought land plot by
plot (the keenest players owned over a thousand); players traded with each other. Its pull was a
punishing daily streak, which its own author later called a mistake (people who missed a weekend
left for good).

The server already has daily pulls (`/daily` and its streak, `/work` and its DM, foraging, the
Plynling's needs, the morning hello). A garden that only adds "claim your thing once a day" would
be one more chore. Its own pull is **a production that finishes, and a plot that earns nothing
until you start the next one**, plus a long climb (plots, sizes, levels, new products) and a
reason to drop by friends' gardens.

This is the first piece. **Workshops** (wheat → flour at the mill → bread at the oven) and a
**market** with supply and demand come in later releases; the model stays open for them.

## What the owner decided

- **Personal garden**, per (guild, user). It belongs to the person and survives every Plynling
  death, like the inventory. No living Plynling is needed. **The Plynling plays no part** in the
  garden beyond eating some of what it produces.
- **Neighbours can help**: speed up a production a little. Nothing else.
- **No watering, no upkeep.** You start a production, wait for it to be ready, collect it. The
  same model fits every kind of production (crops, rice, animals, later workshops).
- **Growth takes from hours to days** depending on the product, and **must not pull people back
  every hour**.
- **A long-term goal**: more plots are expensive; existing plots can be enlarged.
- **A wide range of products**: vegetables, fruits, meat, seafood… **Meat and seafood are
  allowed**, the owner's call over the village's valley setting and gentle tone.
- **Plot types.** A type offers several crops, one at a time, picked when sowing.
  - **Le Potager** is the starting plot: small, low yield.
  - **Le Champ** is bigger and bought later. **It also grows the Potager's crops**, never the
    other way round. So a crop lists the plot types it grows in.
- **What a harvest is for** in this release: **selling to Roncebelle** at a fixed price per
  product, and **Plynling food** (some products feed Plynlings). Not villager orders, not
  crafting ingredients, for now.
- **Progression by garden level**: harvests earn garden XP; each level unlocks a new crop or plot
  type. Cailloux buy and enlarge plots.
- **A helper earns garden XP**, and a member badge counts helps.
- **Broad start**: 6 plot types and about 24 products at launch.
- **No "harvest ready" DM for now** (maybe later). **No Plynling bonus** (passion or stats).

## Approaches considered

| Approach | Trade-off | Verdict |
|---|---|---|
| **Personal plots, neighbours help** | Keeps "my land" from Phenixland; helping gives a social reason to visit others. | **Chosen by the owner.** |
| One shared village garden | Brings people back for each other, but one very active member ends up doing everything. | Rejected. |
| Personal plots only, no help | A solo loop, close to `/daily`. | Rejected. |
| Upkeep (watering) with a cost for a missed day | Strongest daily pull, but it is a chore, and it doesn't fit animals, rice or workshops. | **Rejected by the owner**: start, wait, collect. |

On the build side there is one sensible way: rows per plot with **times computed from when they
were sown**, the way `PlynlingLife` computes needs. A ticking loop would write every plot every
pass and fight the Pi's database; a JSON blob per garden would lose the concurrency tokens and the
unique indexes that make helps and harvests safe.

## Goals

1. A member who checks once or twice a day always has something to collect and something to start.
2. A member who only comes at weekends loses nothing: long crops cover their absence.
3. Buying the next plot is a goal of weeks, not days, and of months at the top.
4. Helping a friend's garden is worth a minute a day.

## Non-goals (this release)

- Workshops and manufacturing; a market or dynamic prices; buying produce from anyone.
- Villager orders; produce in cosmetic recipes.
- A "ready" DM; any loop at all.
- Any Plynling effect on the garden.
- A garden leaderboard view (can come later from `GardenProfile`).

## Anti-goals

- **Never an hourly pull.** No production under 8 hours; nothing gained by checking twice an hour.
- **Never a loss for being away.** A ready harvest waits forever; nothing withers, nothing resets.
- **Never a money printer.** Garden income stays a fraction of `/work` + `/daily` for an ordinary
  player, and a new plot always takes weeks to pay back. The checks enforce both.

## The garden

### Plot types and products (provisional — French wording reviewed with the owner)

| Type | Size at purchase | Grows | Products |
|---|---|---|---|
| **Potager** (starter, free first plot) | small | its own | carotte, salade, poireau, tomate, potiron |
| **Champ** | big | its own **+ the Potager's** | blé, orge, lin, sarrasin, riz |
| **Verger** | medium | its own | pomme, poire, prune, noix |
| **Élevage** | medium | its own | œufs, lait, poulet, porc |
| **Rucher** | small | its own | miel, cire |
| **Pêcherie** | medium | its own | poisson, écrevisses, crevettes, huîtres |

- **A product** has: key (`prod.<slug>`, stored — append-only), French name, emoji, the plot types
  it grows in, unlock level, grow time (8 h to 120 h), base units per harvest, garden XP per
  harvest, sale price per unit.
- **A plot type** has: key (stored — append-only), French name, unlock level, purchase size, a
  yield multiplier (a carrot in a Champ gives more than in the Potager), and the size steps it can
  be enlarged to.
- **Units per harvest** = base units × type multiplier × size factor, fixed when sowing.
- **Plynling foods**, 4 to 6 of the products (e.g. carotte, pomme, miel, œufs): each has its own
  hunger and happiness effect, and is **served only from the pantry** (no shop price, never paid
  in cailloux).

### Rhythm

- Short productions (8–12 h) pay little per run; long ones (3–5 days) pay more per run and
  slightly less per day. A daily player runs short crops; a weekend player loses nothing with long
  ones. The exact curve comes from the simulation.
- The card shows each plot's ready time as Discord `<t:…:R>`.

### Plots and progression

- **First plot: a free Potager**, created on the first `/garden view` of one's own garden.
- **Buying a plot**: of any type unlocked by level; the price rises with the number of plots held
  (`spend.garden`).
- **Enlarging a plot**: a few size steps per type, each dearer; changes the units of the **next**
  sowing, never one in the ground.
- **Garden XP** from one's own harvests and from helping; the **level is derived from XP**, never
  stored, so the curve can be retuned without a migration. About 20 levels, each unlocking a
  product or a plot type; level 20 takes months.
- The simulation fixes every number: a new plot pays back in **14–21 days** of ordinary play.

### Neighbours

- **On someone else's garden** (`/garden view user:@x`), a « Donner un coup de main » select lists
  their growing productions.
- A helper gets **one help per garden per Paris day**, on one production, cutting **10 % of the
  time it has left**. A production takes **at most 3 helps**. Never one's own garden; never a bot.
- The owner's card shows who helped each production.
- The helper earns garden XP. The member badge **`voisin`** counts helps given (a palier, like
  `nanny`).

### Selling

- `/inventory sell` sells produce at its **own per-product price**, not the rarity table, logged
  `earn.produce`. Roncebelle is the buyer in the wording; l'Intendant may say it.
- Trading and giving produce work like any item (`/inventory trade`, `/inventory give`).

## Build

### Data (`Models/Garden/`, migration `AddGarden`, schema only)

Every snowflake gets `.HasConversion<long>()`.

- **`GardenProfile`**: (GuildId, UserId) unique. `Xp`, `HelpsGiven`, `Harvests`, `Version`.
- **`GardenPlot`**: (GuildId, UserId, Slot) unique. `TypeKey`, `Size`, `CropKey` (null when idle),
  `SownAt`, `ReadyAt`, `Units`, `Sowing` (+1 on each sow), `Helps`, `Version`.
- **`GardenHelp`**: `PlotId`, `Sowing`, GuildId, OwnerId, HelperId, `Day` (`AppTime.DayKey`), `At`,
  `CutSeconds`. Unique on (GuildId, OwnerId, HelperId, Day): one help per garden per day, enforced
  by the database. The unique-index catch excludes `DbUpdateConcurrencyException`. "Who helped"
  reads rows matching the plot's `PlotId` and `Sowing`.
- `GardenPlot` and `GardenProfile` join the `Version` bump in `Data/AppDbContext.cs`. Every write
  runs through `EconomySave.RetryAsync`.
- **Computed, never ticked.** Sowing sets `ReadyAt = SownAt + grow time` and `Units`. A help
  rebases: `ReadyAt = now + 0.9 × (ReadyAt − now)`. Ready is `now >= ReadyAt`, compared in memory
  (SQLite cannot translate `DateTimeOffset` comparisons).

### Pure logic (`Helpers/Garden/`)

- **`GardenCatalog`**: plot types and products. Its static initialisers never read `ItemCatalog`
  (cross-file static order is undefined).
- **`GardenRules`**: units at sowing, help cut, plot and enlargement prices, XP curve and level,
  unlocks, what a type may grow.

### Items and food

- **`ItemKind.Produce`**, appended. `ItemCatalog.BuildAll` adds the products.
- **`ItemCatalog.UnitSellPrice(item)`**: the product's price for produce, the rarity table
  otherwise; `InventoryService.SellOnceAsync` uses it and logs `earn.produce` for produce.
- **`/inventory view`** gets a produce page (`InventoryPage.Produce`), measured with every icon.
- **Food link**:
  - `PlynlingFood` gets **appended** members. Their names are stored (`food.<name>`,
    `meal.food.<name>`): never rename one.
  - `FoodInfo` gains `ItemKey?` (its `prod.*` item) and `PantryOnly`; `FoodKey` returns
    `ItemKey ?? "food.<name>"`. `BuildAll` adds no `food.*` item for a pantry-only food.
  - `ItemCatalog.Shop` filters out `PantryOnly`.
  - `PlynlingService.FeedOnceAsync`: a new `CareOutcome.NoStock`, checked before `TooPoor`, so a
    pantry-only food never falls back to cailloux. The « Nourrir » option shows the stock, or
    « garde-manger seulement ».
  - The « Nourrir » select stays at **≤ 25 options** (checked).
  - Each new food needs its `food_<name>` picture (`tools/plynling-art`).
  - The meal's score moves into `FoodInfo` (`PlynlingScore.Meal` falls to 1 today); re-run
    `-- score-sim`. **The garden itself never scores.**
  - `PlynlingStatsUi` gets one line per food; re-measure.

### Command and UI

- **`/garden view [user]`** (`Commands/Garden/GardenModule.cs`, `SyncsModuleBase`,
  `[CommandContextType(InteractionContextType.Guild)]`), **public** like the Plynling card, so a
  posted garden invites help. Defers first.
- **The card** (`Commands/Garden/GardenCards.cs`, static, Components V2, `AllowedMentions.None`):
  a heading (owner, level, XP), one section per plot (type, size, crop, ready time, helps), and the
  actions. About 6 plots per page, so it stays under 40 components (measured by the checks).
- **Handler** (`Interactions/Components/GardenComponentHandler.cs`), one verb per row:
  `gdn:sow:`, `gdn:harv:`, `gdn:harvall:`, `gdn:buy:` + `gdn:type:`, `gdn:grow:` + `gdn:growok:`,
  `gdn:help:`, `gdn:page:`. Every handler re-checks who may press it and defers before the
  database.
- **Button colours**: Récolter and Acheter green; Semer, Agrandir and the coup de main blurple;
  pagers grey.
- **`Services/Garden/GardenService.cs`** (transient): view, sow, harvest, harvest-all, buy,
  enlarge, help. Inventory through `InventoryService.AddAsync`, wallet through
  `PebbleService.GetOrCreateWalletAsync`, one unit of work each.

### Economy and badges

- New `EconomyLog` keys (append-only): `earn.produce`, `spend.garden`, `act.harvest`,
  `act.garden_help`, `item.harvested`, with labels in `AdminCards`. No `Patronage` call.
- **Member badge `voisin`**, read from `GardenProfile.HelpsGiven` (`MemberBadgeFacts`,
  `MemberBadgeService`, `MemberBadges`), icon in `tools/item-art`.
- **Never member XP**: the garden does not call `XpTracker`.

### Icons

16×16 `prod.*` icons in `tools/item-art/icons.py` (the mushroom pack's palette), with a
`("prod.", "pr_")` prefix in `ItemEmojis`. Plot-type icons likewise if the card uses them.

### Docs and release

- `docs/agents/garden.md` (new subsystem), with a row in the `CLAUDE.md` table.
- `/help` (one line, close to the 6 000 cap), `README.md`, `guide/potager.md` in her voice with its
  `mkdocs.yml` nav entry and glossary terms (checks section 69 finds `/garden view`).
- **Minor** bump in `ProjectSYNCS/config.yaml` with a `CHANGELOG.md` entry.

## Checks (`tests/ProjectSYNCS.Checks`, next free sections)

- **Catalogue**: unique keys; every product grows in at least one type; every Potager crop grows in
  the Champ; grow times 8–120 h; every level up to the cap unlocks something; produce foods not in
  the shop; ≤ 25 « Nourrir » options; no `ClearName` clash.
- **Card**: ≤ 40 components, labels within Discord's caps, at the largest garden.
- **Rules**: one help per garden per day, at most 3 per production, never one's own, a double
  harvest refused, `Sowing` separating productions.
- **`-- garden-sim`**: a casual player (one look a day) and a regular one (two or three). Fails if
  plot n pays back outside 14–21 days, if garden income outgrows its share of `/work` + `/daily`,
  or if level 20 lands outside its target.

## Later (kept open)

- **Workshops**: a plot type whose "crop" is a recipe taking `prod.*` items when it starts (the
  `Recipes.cs` shape): the mill (flour), the oven (bread), a press (cider).
- **Market**: `UnitSellPrice` turns dynamic from a per-product daily sales table; buying inputs.
- **Ready DM**: opt-in, its own loop shaped like `WorkReminderService`.

## Left to the builder

- Exact numbers (prices, units, times, XP curve, unlock order): from the simulation.
- Size steps per type; plot cap per garden, if any.
- The card's exact layout within the component budget.
- French names and lines, reviewed with the owner (`docs/syncs-voice.md` for her lines).
