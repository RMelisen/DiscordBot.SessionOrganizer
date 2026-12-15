# Garden stats — `/garden stats` — design

## Intent and why

Players look back at **their own garden's progress**: what they grew, what it was worth, what it
cost, who helped them. The same data must later feed a yearly **« Wrapped »**, so it is recorded
**dated, event by event**, not only as running totals. The Wrapped itself is a later project; this
one records and shows.

## Goals

A stats card per garden showing:

- **Harvests**: the number of harvests, and the **quantity harvested per crop** in real units
  (« 340 kg de carottes »).
- **Value harvested**: each harvest's units × its price per unit **on the day of the harvest**,
  sold or not. That's the "revenue", because produce may later go into workshops instead of being
  sold, and counting sales alone would miss it.
- **Cailloux spent**, split into **seeds** (9.4.0), **plots** and **enlargements**, plus a total.
- **Balance** (« Bilan »): value harvested − cailloux spent.
- **Crops tried**: distinct crops harvested out of the catalogue's product count, read from
  `GardenCatalog`, never hardcoded (« 34 cultures sur 102 »).
- **Favourite crop** (most harvests) and **most profitable crop** (its value harvested − the seeds
  spent on it).
- **Helps given and received**, each with the **time saved** (sum of `CutSeconds`).
- **Best neighbour**: who helped you most, and who you helped most.

## Non-goals

- The Wrapped itself, a leaderboard, or any comparison between members.
- Backfilling history that was never recorded (below).
- Member XP, badges or rewards tied to stats.

## Anti-goals

- **No pressure stats.** No streaks, no "days missed", no "time a harvest sat ripe". The garden
  must never feel like a chore (`garden.md`), and stats must not make it one.
- **No write per view, no loop.** Stats are written in the action's own save and computed when
  someone opens them.

## Approaches

- **A. One saved row per event** (picked by the owner). A row per harvest, per seed purchase, per
  plot bought, per enlargement. Every stat is counted from the rows when the card opens. The same
  rows answer any window (a year, a month) and any later question (biggest single harvest…) with
  no schema change. That's the shape `GardenHelp` already has. A few thousand rows a year on this
  server.
- **B. All-time totals + daily buckets**, the project's pattern for dated rankings (`MemberXp` /
  `MemberDailyStat`). Cheap reads, but it only keeps what is decided now, and it can't answer
  "biggest single harvest" for the past. Not picked: this is one person's history, not a ranking
  across members, and A serves the Wrapped better.
- (Totals only, on `GardenProfile`: dropped, since it can't give a Wrapped any window.)

## What exists today

- `GardenProfile.Harvests` (all-time harvest count, correct since launch), `HelpsGiven`, `Xp`.
- `GardenHelp` rows: `(GuildId, OwnerId, HelperId, Day, At, CutSeconds, PlotId, Sowing)`, one per
  help since launch. **Every help stat comes from these, history included**: no new data needed.
  They are deleted only by `/debug garden` (`helps`, `reset`).
- Spending goes only to the server-wide `EconomyLog` (`spend.garden`), harvested units to
  `item.harvested`: nothing per person.

## The build

### Data: one ledger table (migration, schema only)

`GardenLedgerEntry` (`Models/Garden/`), one row per event:

| Column | |
|---|---|
| `Id` | |
| `GuildId`, `UserId` | `ulong`, `.HasConversion<long>()` |
| `Kind` | `GardenEntryKind` int enum, **append-only**: `Harvest`, `Seed`, `Plot`, `Enlarge` |
| `ProductKey` | the `prod.*` key for `Harvest` and `Seed`, null otherwise |
| `TypeKey` | the plot's type (useful for a Wrapped, cheap to keep) |
| `PlotId` | nullable: the plot concerned; null for `Plot` (the new plot has no id before the one save) |
| `Units` | harvested units (`Harvest`), else 0 |
| `Cailloux` | value harvested (`Harvest`) or cailloux paid (the others), positive |
| `Day` | `AppTime.DayKey`, so windows filter in SQL |
| `At` | UTC `DateTimeOffset` |

Index `(GuildId, UserId)`. Written **in the same save as the action** in `GardenService`:
`SowOnceAsync` (`Seed`, the seed price), `CollectAsync` (one `Harvest` per plot collected),
`BuyOnceAsync` (`Plot`), `EnlargeOnceAsync` (`Enlarge`). A refused or retried action writes nothing
extra (rows are added inside the `EconomySave.RetryAsync` unit, like `EconomyLog`).

The harvest value is `units × ItemCatalog.UnitSellPrice` of the product at harvest time, stored, so
a later price change (or a dynamic market) never rewrites the past.

### What has no history, and how the card says so

Per-crop quantities, value, spending, crops tried, favourite and most profitable crop **start at
zero on the release**. The total number of harvests still comes from `GardenProfile.Harvests`
(complete), and help stats from `GardenHelp` (complete). The card marks the ledger-based figures
with the date they start from (a constant, the release day, or the person's first ledger row if
later), so « 312 récoltes » next to a per-crop list summing to 40 doesn't read as a bug. **No
backfill of spending** (my call): plot prices changed in 8.37.0 and 9.1.0, and seeds didn't exist
before 9.4.0, so a backfill would invent numbers.

### Pure logic (`Helpers/Garden/GardenStats`)

A static function from the person's ledger rows + the `GardenHelp` rows they gave and received +
the profile to a `GardenStatsView` record (every figure the card shows, per-crop lines included).
No database, no Discord, so the checks can feed it rows.

- **Favourite crop**: most harvests. **Most profitable**: value − seeds for that crop, among crops
  harvested at least once. Ties go to the most recent harvest (my call).
- **Best neighbour**: most helps; ties go to the most recent help (my call). Bots never appear
  (helps from bots are impossible anyway).
- A crop sown but not yet harvested counts its seeds in spending and in its own balance.

### Service

`GardenService.StatsAsync(guildId, userId)`: reads the person's ledger rows and their helps (given,
received), filters in SQL by ids, and computes in memory (SQLite and `DateTimeOffset`). Null when
the person has no garden.

### Command and card

- **`/garden stats [user]`** (`GardenModule`), public like `/garden view`, guild-only. Second
  subcommand of `/garden`. Someone with no garden gets the same answer `view` gives.
- **« Statistiques » button on the overview** (`gdn:stats:{owner}:0:0`), shown to everyone,
  owner or visitor. **Every stats control follows « Ouvrir »'s rule**: on a message the clicker
  opened it redraws in place; on someone else's it answers ephemerally, so nobody takes over another
  person's posted card. The card always carries « Retour » to the overview (`gdn:page:{owner}:0`),
  from `/garden stats` too (it just shows that garden).
- **The card** (`GardenCards.BuildStats`, static, Components V2, `AllowedMentions.None`), two tabs:
  - **« Résumé »**: harvests, value harvested, crops tried; spending (seeds, plots, enlargements,
    total); balance; favourite and most profitable crop; helps given / received with time saved;
    best neighbour both ways (silent mentions).
  - **« Cultures »**: every crop harvested, and every crop sown but not yet harvested (its seeds as a
    loss; settled during the build), with harvests, quantity (`GardenText.Amount`), value, seeds and
    balance, best value first, **paged**.
  - Ids: the tab row is `gdn:stats:{owner}:{tab}:{page}`, the pager row its own verb
    `gdn:statpg:{owner}:{tab}:{page}` (one verb per row, so a disabled tab and a disabled pager
    never carry the same id).
  - Selected tab blurple, the other grey; pagers grey. No emoji on the title (the owner's rule for
    garden titles).
- Debug: `/debug garden reset` also deletes the person's ledger rows. `show` may print the ledger
  row count.

### Words

Her voice is limited to what's already there: the card is figures. Any line she says (an empty
garden, no stats yet) follows `docs/syncs-voice.md`. French plurals and elision through the
existing `GardenText` helpers. Time saved shown as hours and days (« 3 j 4 h »).

## Constraints

- **Discord caps**: ≤ 40 components on the V2 card, the 4000-char text budget, select/button label
  caps: measured by the checks **at the worst case** (all 92 crops harvested, large figures, long
  names).
- **Append-only**: `GardenEntryKind` values, the `gdn:stats` id shape once shipped.
- `ignoreGroupNames: true` on the new component handler (`/garden` is a group).
- Every handler defers first (the Pi's database), as the garden's other verbs do.

## Checks (`tests/ProjectSYNCS.Checks`, next free sections)

- `GardenStats` on hand-built rows: totals, per-crop sums, balance, crops tried, favourite and most
  profitable with ties, best neighbour with ties, a seed with no harvest yet.
- The card at its worst: components, text length, no duplicate custom-id, on both tabs and every
  page.
- Ledger writes: one row per action, none for a refusal or a `Stale` (through the existing
  service checks if they run the service, otherwise left to the dev guild test).
- Section 69 finds `/garden stats` in the guide.

## Docs and release

- `docs/agents/garden.md`: the ledger (what writes it, append-only kinds, no backfill), the stats
  card, `/debug garden reset` deleting it. `architecture.md`: not a totals + buckets instance, but
  mention the ledger as a dated event log beside `GardenHelp`.
- `/help` (one line; close to its 6000 cap, so measure), `README.md`, `guide/potager.md` (a
  section on the stats, in her voice for the aside only).
- **Minor bump** (new subcommand + migration): **9.5.0**, with a `CHANGELOG.md` entry.

## Left to the builder

- Exact layout of the two tabs within the component budget; page size of « Cultures ».
- Where « Statistiques » sits on the overview (a row of its own for visitors, beside the owner's
  buttons for the owner), within the 40-component worst case.
- Names: the table, the enum, the helper; the release-day constant vs the person's first row.
- How a departed member shows as best neighbour (silent mention or stored display name).
- Whether `TypeKey` is worth keeping (recommended: yes, for a Wrapped "your year by plot type").
