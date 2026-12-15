# Garden stats — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A per-garden ledger of harvests and spending, and a `/garden stats [user]` card (also opened from the overview) showing a player's own garden history.

**Architecture:** `GardenService` adds one `GardenLedgerEntry` row per harvest, seed, plot and enlargement, in the action's own save. A pure `GardenStats.Compute` turns those rows, the `GardenHelp` rows and the profile into a `GardenStatsView`. `GardenCards.BuildStats` draws it as a two-tab Components V2 card.

**Tech Stack:** C# / .NET 10, Discord.Net Components V2, EF Core + SQLite; checks console `tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-15-garden-stats-design.md`

## Global Constraints

- French user text, English code and comments (CLAUDE.md).
- `GardenEntryKind` is append-only, in this order: `Harvest = 0, Seed = 1, Plot = 2, Enlarge = 3`.
- Snowflakes `.HasConversion<long>()`; no `HasMaxLength`; no `DateTimeOffset` comparison in SQL (filter by ids, compute in memory).
- Ledger rows are added inside the existing `EconomySave.RetryAsync` units, before their single `SaveChangesAsync`. Never a separate save.
- Components V2 card: ≤ 40 components, ≤ 4000 text characters, no duplicate custom-id, `AllowedMentions.None`. Every handler defers first; `ignoreGroupNames: true`.
- No emoji on the stats card's title (the owner's rule for garden titles).
- Version **9.5.0** (minor: new subcommand + migration), with a CHANGELOG entry. `config.yaml` is at 9.4.0 today.
- Never commit (the owner commits). Files are CRLF: after any `sed -i`, run `unix2dos` on the file.
- `GardenChecks.cs` is already over 40 KB: the new checks go in a new file `GardenStatsChecks.cs`.

## Review Focus

1. A refused or `Stale` action (too poor, wrong size, double click) writes **no** ledger row, and a race retry writes exactly one. Test in Task 1.
2. « Tout récolter » over several ripe plots writes one `Harvest` row per plot, with each plot's own units and value. Test in Task 1.
3. A garden with no ledger rows (old player, nothing since the release) still shows a stats card: harvest count from the profile, helps from `GardenHelp`, and a line saying nothing is counted yet instead of empty sections. Tests in Tasks 2 and 3.
4. Someone else's posted stats card: a tab click from a visitor answers privately, and the posted card does not change. This needs the dev guild (Task 4, manual list); the handler shape is pinned in Task 3.
5. The worst-case card (all 102 crops tried, 9-digit figures, a negative balance) stays within the caps on every tab and page. Test in Task 3.

---

### Task 1: The ledger

**Files:**
- Create: `ProjectSYNCS/Models/Garden/GardenLedgerEntry.cs` (entity + `GardenEntryKind`)
- Modify: `ProjectSYNCS/Data/AppDbContext.cs` (DbSet `GardenLedger`, config beside `GardenHelp`, ~line 531)
- Create: migration `AddGardenLedger` (`dotnet ef migrations add AddGardenLedger` in `ProjectSYNCS/`)
- Modify: `ProjectSYNCS/Services/Garden/GardenService.cs`: `SowOnceAsync`, `CollectAsync`, `BuyOnceAsync`, `EnlargeOnceAsync`, `DebugResetAsync`
- Modify: `tests/ProjectSYNCS.Checks/GardenChecks.cs`: make the nested `Db` class and the `Guild, A, B, C, D, E` constants `internal`; call `GardenStatsChecks.Run(_fail)` at the end of `Run`
- Create: `tests/ProjectSYNCS.Checks/GardenStatsChecks.cs` (header comment: part of section 77)

**Interfaces:**
- Produces:
  - `public enum GardenEntryKind { Harvest = 0, Seed = 1, Plot = 2, Enlarge = 3 }`
  - `public class GardenLedgerEntry { int Id; ulong GuildId; ulong UserId; GardenEntryKind Kind; string? ProductKey; string TypeKey = ""; int? PlotId; int Units; long Cailloux; int Day; DateTimeOffset At; }`. `Cailloux` is always positive: the value for `Harvest`, the price paid for the others.
  - `AppDbContext.GardenLedger` (`DbSet<GardenLedgerEntry>`), index `(GuildId, UserId)`.
  - Private `GardenService.Ledger(ulong guildId, ulong userId, GardenEntryKind kind, string? productKey, string typeKey, int? plotId, int units, long cailloux, DateTimeOffset now)`: adds the row, `Day = AppTime.DayKey(now)`.
- What each path writes:
  - sow: `Seed`, product, plot type, plot id, units 0, the seed price.
  - collect: per plot, `Harvest`, product, plot type, plot id, `plot.Units`, `plot.Units * ItemCatalog.UnitSellPrice(ItemCatalog.ByKey(key)!)`. Read `Units` before the plot is cleared.
  - buy: `Plot`, null product, the type bought, `PlotId` null, units 0, the price.
  - enlarge: `Enlarge`, null product, plot type, plot id, units 0, the price.
  - `DebugResetAsync` also `ExecuteDeleteAsync`s the person's ledger rows.

- [ ] **Step 1: Write the failing checks** in `GardenStatsChecks.Ledger()`, against `GardenChecks.Db`:

```csharp
// one row per paid action, none for a refusal
db.Fund(A, 1_000_000);
await db.Do(s => s.SowAsync(Guild, A, plot, "prod.carotte", t0));
Expect(Rows(db, A).Single() is { Kind: GardenEntryKind.Seed, ProductKey: "prod.carotte", TypeKey: "potager", Units: 0 } r && r.Cailloux == GardenRules.SeedPrice(carotte, potager, 1) && r.PlotId == plot && r.Day == AppTime.DayKey(t0), "a Seed row");
await db.Do(s => s.SowAsync(Guild, A, plot, "prod.salade", t0));                         // Busy
await db.Do(s => s.EnlargeAsync(Guild, A, plot, 3, t0));                                 // Stale (size 1 → 3)
db.Fund(A, 0); await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0));                 // TooPoor
Expect(Rows(db, A).Count == 1, "refusals write nothing");
db.Fund(A, 1_000_000);
var h = await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));
Expect(Rows(db, A).Last() is { Kind: GardenEntryKind.Harvest } hr && hr.Units == h.Harvested.Single().Units && hr.Cailloux == hr.Units * carotte.Price, "a Harvest row at the day's price");
await db.Do(s => s.HarvestAsync(Guild, A, plot, ready));                                 // Idle
Expect(Rows(db, A).Count(x => x.Kind == GardenEntryKind.Harvest) == 1, "no second harvest row");
await db.Do(s => s.BuyAsync(Guild, A, "potager", 1, t0));
await db.Do(s => s.EnlargeAsync(Guild, A, plot, 2, t0));
Expect(Rows(db, A).Count(x => x.Kind == GardenEntryKind.Plot && x.PlotId == null && x.Cailloux == GardenRules.PlotPrice(1)) == 1, "a Plot row");
Expect(Rows(db, A).Count(x => x.Kind == GardenEntryKind.Enlarge && x.Cailloux == GardenRules.EnlargePrice(potager, 2)) == 1, "an Enlarge row");
// harvest-all: two ripe plots → two Harvest rows, each with its own units
// DebugResetAsync: Rows(db, A) is empty afterwards; B's rows untouched
```

`Rows(db, user)` reads `GardenLedger` for that user, ordered by `Id`, `AsNoTracking`.

- [ ] **Step 2: Run the checks, which must fail to compile** (`GardenLedger` missing): `dotnet run --project tests/ProjectSYNCS.Checks`
- [ ] **Step 3: Add the entity, the enum, the DbSet and its config, then the migration** (schema only: check the generated `Up` creates one table and one index).
- [ ] **Step 4: Write the rows in the four paths and delete them in `DebugResetAsync`.**
- [ ] **Step 5: Run the checks.** Expected: `ALL CHECKS PASSED`.

### Task 2: `GardenStats.Compute`

**Files:**
- Create: `ProjectSYNCS/Helpers/Garden/GardenStats.cs`
- Modify: `ProjectSYNCS/Helpers/Garden/GardenText.cs` (two formatters)
- Test: `tests/ProjectSYNCS.Checks/GardenStatsChecks.cs` (`Compute()` section)

**Interfaces:**
- Consumes: `GardenLedgerEntry`, `GardenEntryKind` (Task 1), `GardenHelp`, `GardenProfile`.
- Produces:
  - `public sealed record CropStat(string ProductKey, int Harvests, long Units, long Value, long Seeds, DateTimeOffset? LastHarvest) { public long Balance => Value - Seeds; }`
  - `public sealed record NeighbourStat(ulong UserId, int Helps, long CutSeconds, DateTimeOffset Last);`
  - `public sealed record GardenStatsView(ulong UserId, long Xp, long Harvests, DateTimeOffset? CountedSince, long Value, long SpentSeeds, long SpentPlots, long SpentEnlarge, IReadOnlyList<CropStat> Crops, int CropsTried, int CropsInCatalogue, CropStat? Favourite, CropStat? MostProfitable, int HelpsGiven, long SecondsGiven, int HelpsReceived, long SecondsReceived, NeighbourStat? TopHelper, NeighbourStat? TopHelped) { public long Spent => SpentSeeds + SpentPlots + SpentEnlarge; public long Balance => Value - Spent; }`
  - `public static GardenStatsView GardenStats.Compute(GardenProfile profile, IReadOnlyList<GardenLedgerEntry> entries, IReadOnlyList<GardenHelp> given, IReadOnlyList<GardenHelp> received)`
  - `GardenText.SavedTime(long seconds)`: « 45 min » under an hour, « 7 h » under a day, « 3 j 4 h » after (« 3 j » when the hours are 0). `GardenText.Signed(long cailloux)`: « +1 234 cailloux » / « −560 cailloux » / « 0 caillou », through `PebbleEconomy.Cailloux`.
- Rules (from the spec):
  - `Harvests` = `profile.Harvests` (complete since launch), not the row count.
  - `CountedSince` = the earliest row's `At`, null with no rows.
  - `Crops`: one per product with a `Harvest` or `Seed` row, ordered by `Value` desc, then `Harvests` desc, then key. A crop only sown has `Harvests` 0 and a negative balance.
  - `CropsTried` counts crops with `Harvests > 0`. `CropsInCatalogue = GardenCatalog.Products.Count`.
  - `Favourite`: most harvests. `MostProfitable`: highest `Balance`. Both only among crops with `Harvests > 0`; ties go to the latest `LastHarvest`.
  - `TopHelper`: from `received`, grouped by `HelperId`. `TopHelped`: from `given`, grouped by `OwnerId`. Most helps, ties to the latest `At`. The `Seconds…` fields are sums of `CutSeconds`.

- [ ] **Step 1: Write the failing checks** with hand-built rows (no database):

```csharp
var s = GardenStats.Compute(new GardenProfile { UserId = A, Harvests = 312 }, new[] {
    Seed("prod.carotte", 10, t0), Harvest("prod.carotte", 16, 16, t0.AddHours(8)),
    Seed("prod.carotte", 10, t1), Harvest("prod.carotte", 16, 16, t1.AddHours(8)),
    Seed("prod.salade", 5, t1), Harvest("prod.salade", 4, 40, t1.AddHours(9)),
    Seed("prod.ail", 20, t2),                                                 // sown, not harvested
    Spend(GardenEntryKind.Plot, 2560, t1), Spend(GardenEntryKind.Enlarge, 10240, t2) }, given, received);
Expect(s.Harvests == 312, "harvest count from the profile");
Expect(s.Value == 72 && s.SpentSeeds == 45 && s.SpentPlots == 2560 && s.SpentEnlarge == 10240 && s.Balance == 72 - 12845, "totals and balance");
Expect(s.CountedSince == t0, "counted since the first row");
Expect(s.CropsTried == 2 && s.CropsInCatalogue == GardenCatalog.Products.Count, "crops tried: the sown-only ail does not count");
Expect(s.Crops.Select(c => c.ProductKey).SequenceEqual(new[] { "prod.salade", "prod.carotte", "prod.ail" }), "best value first, the sown-only crop last");
Expect(s.Crops.Single(c => c.ProductKey == "prod.ail") is { Harvests: 0, Balance: -20 }, "a sown crop's seeds count against it");
Expect(s.Favourite!.ProductKey == "prod.carotte" && s.MostProfitable!.ProductKey == "prod.salade", "favourite and most profitable");
// tie: two crops with 1 harvest each → the more recent harvest is the favourite
// neighbours: B helped A twice, C twice but later → TopHelper is C; seconds summed; A helped D once → TopHelped D
var empty = GardenStats.Compute(new GardenProfile { UserId = A, Harvests = 5 }, [], [], []);
Expect(empty is { Harvests: 5, CountedSince: null, CropsTried: 0, Favourite: null, MostProfitable: null, TopHelper: null } && empty.Crops.Count == 0, "no rows: no crash, nothing counted");
Expect(GardenText.SavedTime(45 * 60) == "45 min" && GardenText.SavedTime(7 * 3600) == "7 h" && GardenText.SavedTime(76 * 3600) == "3 j 4 h" && GardenText.SavedTime(72 * 3600) == "3 j", "time saved");
```

Row builders local to the file: `Seed(key, cailloux, at)`, `Harvest(key, units, value, at)`, `Spend(kind, cailloux, at)`, all for `UserId = A`, `TypeKey = "potager"`, `Day = AppTime.DayKey(at)`. `t0 < t1 < t2` are a day apart.

- [ ] **Step 2: Run the checks.** Expected: compile failure on `GardenStats`.
- [ ] **Step 3: Implement `GardenStats.Compute` and the two `GardenText` formatters.**
- [ ] **Step 4: Run the checks.** Expected: `ALL CHECKS PASSED`.

### Task 3: The card, the service read, the command and the buttons

**Files:**
- Modify: `ProjectSYNCS/Services/Garden/GardenService.cs` (`StatsAsync`)
- Create: `ProjectSYNCS/Commands/Garden/GardenStatsCard.cs` (`GardenCards` is a static class, not partial: make it `static partial` and add the stats card in this file, keeping `GardenCards.cs` under 40 KB)
- Modify: `ProjectSYNCS/Commands/Garden/GardenCards.cs` (header id list; « Statistiques » on the overview; `partial`)
- Modify: `ProjectSYNCS/Commands/Garden/GardenModule.cs` (`stats` subcommand; update the class comment, « One subcommand »)
- Modify: `ProjectSYNCS/Interactions/Components/GardenComponentHandler.cs` (two verbs)
- Test: `tests/ProjectSYNCS.Checks/GardenStatsChecks.cs` (`Card()` and a `StatsAsync` scenario); `GardenCardChecks.cs` (the overview's worst case now includes « Statistiques »)

**Interfaces:**
- Consumes: `GardenStats.Compute`, `GardenStatsView`, `CropStat`, `NeighbourStat`, `GardenText.SavedTime`, `GardenText.Signed` (Task 2).
- Produces:
  - `Task<GardenStatsView?> GardenService.StatsAsync(ulong guildId, ulong userId)`: null with no profile. Reads the profile, the person's ledger rows, `GardenHelps` with `HelperId == userId` and with `OwnerId == userId` (all `AsNoTracking`, filtered by guild), then `Compute`.
  - `public const int StatsCropsPerPage = 15;`
  - `public static MessageComponent GardenCards.BuildStats(GardenStatsView stats, string ownerName, int tab, int page)`: `tab` 0 is « Résumé », 1 is « Cultures »; a page past the end shows the last.
  - Ids: tab row `gdn:stats:{owner}:0:0` (« Résumé ») and `gdn:stats:{owner}:1:0` (« Cultures ») plus « Retour » `gdn:page:{owner}:0`, all in one row. Pager row (Cultures only, when there is more than one page): `gdn:statpg:{owner}:1:{page}` with ◀ ▶ like the overview's pagers. Overview: « Statistiques » `gdn:stats:{owner}:0:0`, `ButtonStyle.Primary`, in the owner's row for the owner and in a row of its own for a visitor.
  - Colours: the selected tab Primary, the other Secondary; « Retour » and the pagers Secondary.
- Card content (« Résumé »): `## Statistiques du potager de {Safe(name)}`, the level line, then three short blocks.
  - **Récoltes**: harvests, value harvested, crops tried « x cultures sur y », favourite, most profitable.
  - **Dépenses**: seeds, plots, enlargements, total, balance (`Signed`).
  - **Voisins**: helps received (time saved), helps given (time saved), « Ton meilleur voisin : <@id> (n coups de main) », « Tu as le plus aidé : <@id> (n) ».
  - When `CountedSince` is set, a footnote: récoltes en détail et dépenses comptées depuis `<t:unix:D>`. When it is null, one line instead of the harvest and spending details: « Rien n'est encore compté : les détails commencent à la prochaine récolte. » The harvest count and help blocks still show. A line with nothing to say (no neighbour yet) is left out.
  - « Cultures »: one line per `CropStat`: `GardenText.ProductLabel` · harvests · `GardenText.Amount(p, Units)` · value · seeds · balance (`Signed`). « Aucune culture comptée pour l'instant. » when empty.
- Handler: `[ComponentInteraction("gdn:stats:*:*:*")]` and `[ComponentInteraction("gdn:statpg:*:*:*")]` both call one `ShowStatsAsync(ownerStr, tabStr, pageStr)`. `inPlace = OpenerId() == Context.User.Id` is read before `DeferAsync`, as in `OnOpenPlotAsync`. Then `StatsAsync`: null → the `NoGarden` refusal, ephemeral. Otherwise `ModifyCardAsync` in place, else `FollowupCardAsync(card, ephemeral: true)`.
- Command: `[NoPremiumPrank] [SlashCommand("stats", "Les statistiques de son potager ou de celui de quelqu'un")] StatsAsync([Summary("user", "Le potager de qui (le tien par défaut)")] IUser? user = null)`. It is shaped like `ViewAsync`: a bot gets `BotGarden`; then defer; one's own garden is started (`GetOrStartAsync`) before `StatsAsync`; someone else's with no garden gets `NoGarden` ephemeral. Answer with `FollowupCardAsync`.

- [ ] **Step 1: Write the failing checks.**
  - `StatsAsync` on the Task 1 scenario: `Value`, `SpentSeeds`, `SpentPlots` match the rows; `null` for someone with no garden.
  - `Card()`: build the worst case, then run `GardenCardChecks`' shared `Shape` (make it, `Buttons` and `Texts` `internal`) on tab 0 and on every page of tab 1. The worst case is a view with all `GardenCatalog.Products` as crops, values and seeds at 123_456_789, a negative balance, both neighbours set and `CountedSince` set. Also check:

```csharp
Expect(Texts(stats0).All(t => !t.StartsWith("## 🌱")), "no emoji on the title");
Expect(Buttons(stats0).Any(b => b.CustomId == $"gdn:page:{A}:0"), "Retour to the overview");
Expect(Buttons(stats1Page0).Count(b => b.CustomId.StartsWith("gdn:statpg:")) == 2, "Cultures has a pager");
Expect(Texts(BuildStats(emptyView, "A", 0, 0)).Any(t => t.Contains("Rien n'est encore compté")), "an empty ledger says so");
Expect(Buttons(GardenCards.Build(view, B, "A", 0, now)).Any(b => b.CustomId == $"gdn:stats:{A}:0:0"), "a visitor sees « Statistiques »");
```

- [ ] **Step 2: Run the checks.** Expected: compile failure on `StatsAsync` / `BuildStats`.
- [ ] **Step 3: Implement `StatsAsync`, `BuildStats`, the overview button, the handler verbs and the subcommand.**
- [ ] **Step 4: Run the checks.** Expected: `ALL CHECKS PASSED`, with the overview's printed worst still ≤ 40.
- [ ] **Step 5: `dotnet build -warnaserror` in `ProjectSYNCS/`.** Expected: 0 warnings, 0 errors. `/garden` now has 2 subcommands, far below 25.

### Task 4: Docs, guide and release

**Files:**
- Modify: `docs/agents/garden.md`: a new rule bullet "**The ledger**" covering what writes it, the append-only kinds, no backfill, `Cailloux` positive, `Day` for windows, and reset deleting it. Add the stats card under the two-levels bullet, with `gdn:stats` / `gdn:statpg` added to the verbs list. In *Kept open*, add: a Wrapped reads the ledger + `GardenHelp`.
- Modify: `docs/agents/architecture.md`: after the totals + buckets list, one line saying `GardenLedgerEntry` and `GardenHelp` are dated event logs (one row per action) on purpose, not totals + buckets.
- Modify: `ProjectSYNCS/Commands/Core/HelpModule.cs` (~line 199): mention `/garden stats` in the garden line. Measure: the help checks fail past 6000.
- Modify: `README.md`: a commands table row `| /garden stats [user] | Your garden's history: harvests per crop, value, spending, neighbours | everyone |`, and one bullet in « The garden ».
- Modify: `guide/potager.md`: a `## Tes statistiques` section before « Vendre ou échanger », plain steps plus one `!!! syncs` aside. It explains what is counted, that the details start on the update day, and that the harvest count and the helps go back to the start. Section 69 needs `/garden stats` in it.
- Modify: `ProjectSYNCS/config.yaml` to `9.5.0`. `ProjectSYNCS/CHANGELOG.md`: `## 9.5.0 — <ship date>` with one bullet: « New `/garden stats`: a garden's history (harvests and quantities per crop, value harvested, seeds, plots and enlargements spent, balance, crops tried, neighbours' helps and time saved), also from a button on the garden card. »

- [ ] **Step 1: Write the docs, guide, help, README, version and changelog.**
- [ ] **Step 2: Run the checks.** Expected: `ALL CHECKS PASSED` (section 69 finds `/garden stats`; `/help` stays under 6000).
- [ ] **Step 3: Build.** `dotnet build -warnaserror`: 0 warnings.
- [ ] **Step 4: Dev guild pass, for the owner.** Check each of these:
  1. Sowing, harvesting, buying and enlarging, then `/garden stats`: the figures match.
  2. « Statistiques » on your own card redraws in place.
  3. On a card someone else posted, it answers privately and the posted card does not change.
  4. The « Cultures » pager works.
  5. `/debug garden reset` empties the stats.
