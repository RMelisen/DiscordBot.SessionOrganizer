# Garden units, 10 types, 64 products — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Kitchen-scale garden: real units on produce and plots, four new plot types, 64 products, size 6, Plynlings off garden food.

**Architecture:** All numbers stay in `GardenCatalog` / `GardenRules` (pure). A product carries its unit and the words after the number; a plot type carries its area. `GardenText` turns them into French (« 16 kg de carottes », « 1 caillou le kg », « 4 m² »); every place that printed « ×n » for produce goes through it. The simulation in the checks is retuned to the new bands.

**Tech Stack:** C# / .NET 10, Discord.Net Components V2, EF Core + SQLite; checks console `tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-14-garden-units-design.md` (all quantities, prices, levels, emojis, units and areas are in its tables — copy them from there).

## Global Constraints

- French user text, English code and comments (CLAUDE.md).
- Keys are append-only: the 6 existing type keys and 24 product keys keep their order; new ones go at the end of each list.
- No migration: stored `Units`, `TypeKey`, `CropKey` stay valid.
- Version stays **9.1.0** (`config.yaml` already bumped, not committed); extend the 9.1.0 CHANGELOG entry.
- A static field initializer never reads a static field of another file: units live in `GardenCatalog.cs` above `Products`.
- Components V2 cards stay ≤ 40 components; select menus ≤ 25 options; no duplicate custom-id.
- Never commit (the owner commits). Run `sed -i` only with `unix2dos` after.

## Review Focus

1. A plot sown before the update (old small `Units`, or œufs/poulet in an Élevage) still shows, harvests and pays — test in Task 2.
2. « 1 » vs plural: one salade, one kg, one pot — `Amount(p, 1)` reads « 1 salade », « 1 kg de carottes » — test in Task 2.
3. An old Plynling card's « Nourrir » select still offering « Carotte » is refused politely, nothing taken — test in Task 3.
4. The Champ's sow menu at level 20 lists 22 options, none past 25 — test in Task 2.
5. Selling, gifting and trading produce print the unit, not « ×n » — test in Task 2.

---

### Task 1: Catalogue and rules

**Files:**
- Modify: `ProjectSYNCS/Helpers/Garden/GardenCatalog.cs`, `ProjectSYNCS/Helpers/Garden/GardenRules.cs`, `ProjectSYNCS/Helpers/Economy/ItemCatalog.cs` (the two foraged names)
- Test: `tests/ProjectSYNCS.Checks/GardenChecks.cs` (catalogue section, ~lines 490–570)

**Interfaces:**
- Produces:
  - `public sealed record GardenUnit(string One, string Many, string Per)`; `Per` is the price suffix (« le kg », « pièce »). Static fields in `GardenCatalog`: `Kg ("kg","kg","le kg")`, `Piece ("", "", "pièce")`, `Botte`, `Sac10 ("sac","sacs","le sac de 10 kg")`, `Sac25`, `Pot500 ("pot","pots","le pot de 500 g")`, `Boite6 ("boîte","boîtes","la boîte de 6")`, `Litre`, `Douzaine`, `Bouquet`, `Toison`, `Bougie`, `Gramme ("g","g","le gramme")`.
  - `Product(... long Price, GardenUnit Unit, string Noun)` — `Noun` is what follows the number and unit: « de carottes », « d'ail », « d'œufs »; for `Piece` the plural noun (« salades »).
  - `PlotType(string Key, string Name, string Emoji, int UnlockLevel, double YieldFactor, int MaxSize, double AreaOne, string AreaUnit)` — `YieldFactor` now applies **only to a crop whose home (`Types[0]`) is another type** (Champ 1.5, every other type 1.0); `AreaUnit` like « m² », « ares », « arbres », « m² d'enclos ».
  - `GardenRules.Units(p, t, size)` = `max(1, round(BaseUnits × (home ? 1 : t.YieldFactor) × (1 + 0.5 (size − 1))))`, banker's rounding kept.
  - `GardenRules.Area(PlotType t, int size) => t.AreaOne * (1 + 0.5 * (size - 1))`.
  - Enlarge prices `{ 2560, 10240, 20480, 40960, 81920 }`; `MaxSize = 6` for all types.

- [ ] **Step 1: Rewrite the catalogue checks** (replace the "six types", "about two dozen", "types open in order", "a carrot gives more in a Champ", MaxSize 4 and per-type key lists):

```csharp
Expect(GardenCatalog.Types.Select(t => t.Key).SequenceEqual(new[] { "potager", "champ", "verger", "elevage", "rucher", "pecherie", "aromates", "bassecour", "parterre", "vigne" }), "the ten types, appended");
Expect(GardenCatalog.Products.Count == 64, "64 products");
Expect(GardenCatalog.Products.Take(24).Select(p => p.Key).SequenceEqual(OldKeys), "the 24 old keys keep their order");   // OldKeys: the current list, in order
Expect(GardenCatalog.Types.All(t => t.MaxSize == 6) && new[] { 2560L, 10240, 20480, 40960, 81920 }.Select((p, i) => GardenRules.EnlargePrice(GardenCatalog.Types[0], i + 2) == p).All(b => b), "size 6, the five prices");
Expect(GardenRules.Units(Get("prod.carotte"), Type("potager"), 1) == 16 && GardenRules.Units(Get("prod.carotte"), Type("champ"), 1) == 24, "16 kg at home, ×1.5 in a Champ");
Expect(GardenRules.Units(Get("prod.ble"), Type("champ"), 1) == 16, "a Champ crop at home is not multiplied");
Expect(GardenRules.Area(Type("aromates"), 2) == 1.5 && GardenRules.Area(Type("potager"), 6) == 14, "areas follow the +50 % steps");
Expect(GardenCatalog.CropsFor("champ", 20).Count == 22 && GardenCatalog.Types.All(t => GardenCatalog.CropsFor(t.Key, 20).Count <= 25), "every sow menu fits 25");
Expect(GardenCatalog.CropsFor("potager", 1).Count == 4 && GardenCatalog.CropsFor("aromates", 1).Count == 2, "six crops at level 1");
Expect(Get("prod.oeufs").Types.SequenceEqual(new[] { "bassecour" }) && Get("prod.poulet").Types.SequenceEqual(new[] { "bassecour" }), "œufs and poulet moved");
Expect(GardenCatalog.Products.Where(p => p.Emoji != "🌰").Select(p => p.Emoji).Distinct().Count() == GardenCatalog.Products.Count(p => p.Emoji != "🌰"), "one emoji per product but the two nuts");
Expect(ItemCatalog.ByKey("col.cerise")!.Name == "Cerise sauvage" && ItemCatalog.ByKey("col.chataigne")!.Name == "Châtaigne sauvage", "the foraged ones renamed");
```

Keep: every level 2–20 unlocks something, no crop before a type that grows it, the Champ grows every Potager crop (and never the reverse), 8–120 h, positive numbers, produce names distinct (line ~405).

- [ ] **Step 2: Run** `dotnet run --project tests/ProjectSYNCS.Checks` — expect the new catalogue checks to fail (build error on the new record members is the expected failure).

- [ ] **Step 3: Implement** the records, units, the 10 types (sizes and unlocks from the spec's type table; Potager AreaOne 4 « m² », Aromates 1 « m² », Basse-cour 20 « m² », Champ 2 « ares », Parterre 4 « m² », Verger 2 « arbres », Rucher 2 « ruches », Vigne 2 « rangs », Élevage 100 « m² d'enclos », Pêcherie 20 « m² d'étang »), and the 64 products with the spec's level, hours, quantity (= `BaseUnits`), price, unit, emoji; XP from the spec's hours→XP rule for new products. Existing products: change level/type/quantity/price as the spec says, keep keys, names, hours, XP. Update the `GardenRules` comments (the old ones say "tuned by the simulation"; enlarge prices are the owner's, sizes 5–6 doubled). Rename the foraged items' display names only.

- [ ] **Step 4: Run** the checks — the catalogue section passes (card and simulation sections may still fail; Tasks 2 and 4).

### Task 2: Units on screen

**Files:**
- Modify: `ProjectSYNCS/Helpers/Garden/GardenText.cs`, `ProjectSYNCS/Commands/Garden/GardenCards.cs`, `ProjectSYNCS/Commands/Economy/InventoryModule.cs` (~line 411), `ProjectSYNCS/Helpers/Economy/ItemCatalog.cs`, `ProjectSYNCS/Helpers/Plynling/PlynlingText.cs` (lines ~126, ~210), `ProjectSYNCS/Commands/Admin/DebugModule/DebugModule.Garden.cs` (line ~136), the sell/gift/trade replies (grep `×{` near produce)
- Test: `tests/ProjectSYNCS.Checks/GardenCardChecks.cs`, `GardenChecks.cs`

**Interfaces:**
- Consumes: Task 1's `GardenUnit`, `Product.Unit/Noun`, `GardenRules.Area`.
- Produces:
  - `GardenText.Amount(Product p, long n) -> string`: Piece → n == 1 ? « 1 {Name} » : « {n} {Noun} »; else « {n} {(n == 1 ? One : Many)} {Noun} » (« 16 kg de carottes », « 1 pot de miel », « 20 boîtes d'œufs »). Thousands with the bot's usual separator.
  - `GardenText.PriceLabel(Product p) -> string`: « {Cailloux(Price)} {Unit.Per} » (« 1 caillou le kg », « 12 cailloux pièce »).
  - `GardenText.AreaLabel(PlotType t, int size) -> string`: « 4 m² », « 1,5 m² », « 7 arbres » (French decimal comma, no trailing ,0).
  - `ItemCatalog.Amount(ItemInfo item, long n) -> string`: produce → `GardenText.Amount`, anything else « {Emoji} {Name} ×n » as today.

- [ ] **Step 1: Write the checks**

```csharp
Expect(GardenText.Amount(Get("prod.carotte"), 16) == "16 kg de carottes" && GardenText.Amount(Get("prod.carotte"), 1) == "1 kg de carottes", "kg");
Expect(GardenText.Amount(Get("prod.salade"), 1) == "1 salade" && GardenText.Amount(Get("prod.salade"), 24) == "24 salades", "pieces");
Expect(GardenText.Amount(Get("prod.oeufs"), 20) == "20 boîtes d'œufs" && GardenText.Amount(Get("prod.miel"), 1) == "1 pot de miel", "units, elision");
Expect(GardenText.PriceLabel(Get("prod.carotte")) == "1 caillou le kg" && GardenText.PriceLabel(Get("prod.potiron")) == "12 cailloux pièce", "price per unit");
Expect(GardenText.AreaLabel(Type("aromates"), 2) == "1,5 m²" && GardenText.AreaLabel(Type("verger"), 6) == "7 arbres", "areas");
Expect(GardenCatalog.Products.All(p => !GardenText.Amount(p, 2).Contains("  ") && GardenText.Amount(p, 2).StartsWith("2 ")), "every product reads");
```

In `GardenCardChecks`: the plot card shows `AreaLabel` and `Amount(crop, plot.Units)` and no « ×{Units} »; the sow select's descriptions show `Amount` and `PriceLabel` and are ≤ 100 chars for all 64 products; the Champ's sow select at level 20 has 22 options; the buy select lists all 10 types ordered by `UnlockLevel`; an Élevage plot growing œufs (old data) renders and harvests; the worst card ≤ 40 components. In `GardenChecks`: an inventory sale/gift line for produce contains `Amount`, not « × ».

- [ ] **Step 2: Run** the checks — expect these to fail.
- [ ] **Step 3: Implement** the helpers and route every produce « ×n » through them: plot card (`-# Potager de X · 4 m² · taille 1/6`), overview line, sow select description (« 8 h · 16 kg de carottes · 1 caillou le kg · +5 XP »), harvest lines (`Harvested`), buy card (types by `UnlockLevel`, description « 4 m² · y pousse : … » capped at 100), enlarge confirm (`GrowIntro` gets the two areas: « de 4 m² à 6 m² »), inventory « Récoltes » page (`Amount` and `PriceLabel`, one field per type), sell/gift/trade replies, `/debug garden show`.
- [ ] **Step 4: Run** the checks — card and text checks pass.

### Task 3: Plynlings stop eating produce

**Files:**
- Modify: `ProjectSYNCS/Commands/Plynling/PlynlingModule/PlynlingModule.Rendering.cs` (~line 200), `ProjectSYNCS/Services/Plynling/PlynlingService.cs` (enum line 13, `FeedOnceAsync`), `ProjectSYNCS/Services/Plynling/PlynlingCareService.cs` (refusal text), `ProjectSYNCS/Helpers/Plynling/PlynlingCatalog.cs` (comments)
- Test: `tests/ProjectSYNCS.Checks/GardenFoodChecks.cs`

**Interfaces:**
- Produces: `CareOutcome.OffMenu` (appended last); `FoodInfo.OnMenu => ItemKey is null`.

- [ ] **Step 1: Rewrite `GardenFoodChecks`**: the « Nourrir » select lists only the four mushrooms; feeding `PlynlingFood.Honey` with `prod.miel` in stock returns `CareOutcome.OffMenu`, takes nothing (stock and cailloux unchanged); `PlynlingCatalog.Info(PlynlingFood.Honey)` still resolves (old counters); `PlynlingCounters.Food(PlynlingFood.Honey) == "meal.food.honey"` kept.
- [ ] **Step 2: Run** — fails.
- [ ] **Step 3: Implement**: menu `Where(f => f.OnMenu)`; `FeedOnceAsync` refuses `!info.OnMenu` with `OffMenu` before any other check after the Plynling lookup; the reply « Ça ne se mange plus : garde-le pour le marché. » (private, her voice). Remove the now-dead `NoStock` branch only if nothing else reaches it (grep).
- [ ] **Step 4: Run** — passes.

### Task 4: The simulation

**Files:**
- Modify: `tests/ProjectSYNCS.Checks/GardenSimulation.cs`; numbers in `GardenCatalog.cs` only if a band needs it.

- [ ] **Step 1: Rewrite the bands** (header comment and `Run`): drop "price climbs ≤ 2×" and "never faster than the plot before"; casual and regular: plot 2 pays back in 40–75 days; plots 3+ in ≤ 90 (a plot with < 90 days left is not judged); regular owns ≥ 6 plots after a year; level bands scaled to 9.1.0 (regular top level between day 240 and 365, or still printed if later — fail only if below level 15 at day 365; casual level ≥ 3 on day 30); year-end income printed, not failed. The buying player picks the unlocked type with the best `Best(type, 1).PerDay`, not `Types.Last`.
- [ ] **Step 2: Run** `dotnet run --project tests/ProjectSYNCS.Checks -- garden-sim` and read the table.
- [ ] **Step 3: Tune** only if a band fails: move a quantity by at most ±25 % (spec), record every change in the spec's table.
- [ ] **Step 4: Run** the full checks — 0 failures.

### Task 5: Docs and finish

**Files:**
- Modify: `docs/agents/garden.md`, `docs/agents/plynling.md` (garden foods), `guide/potager.md` (types, units, sizes, level 1), `README.md`, `/help` if it lists garden types or foods (grep `HelpModule`), `ProjectSYNCS/CHANGELOG.md` (9.1.0 entry), guide/docs mentions of « Cerise » / « Châtaigne » foraged items.

- [ ] **Step 1:** Update the docs and the 9.1.0 changelog bullets (units, 4 new types, 40 new products, size 6, paired unlocks, Plynlings no longer eat produce, foraged cherry and chestnut renamed).
- [ ] **Step 2: Run** `dotnet build ProjectSYNCS` (0 errors) and the full checks (0 failures).
- [ ] **Step 3:** Report to the owner: the simulation's paybacks and year-end income, any quantity moved, nothing committed.
