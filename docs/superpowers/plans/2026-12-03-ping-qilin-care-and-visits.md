# Ping-Qilin: visible care and her own visits — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** SYNCS's top-ups of Ping-Qilin count as real care (counts, carer, badges, card line, a rebuilt
history), unseen badges get one bots-channel line, and SYNCS takes Ping-Qilin to visit a random living
Plynling 0–2 times a day.

**Architecture:** `PlynlingLife.Tend` (pure) records each top-up on the row and its pending lists, which
`FlushMomentsAsync` writes; the sweep stamps and returns her unseen badges; a one-time rebuild runs on
Ready after the mascot is bound; a new `MascotVisitService` sleeps until the day's hashed moments (the
`QuokkaRaidService` pattern) and posts an ordinary visit knock with her option already picked.

**Tech Stack:** .NET 10, Discord.Net (Components V2), EF Core on SQLite, `tests/ProjectSYNCS.Checks`.

**Spec:** `docs/superpowers/specs/2026-12-03-ping-qilin-care-and-visits-design.md`

## Global Constraints

- Read `CLAUDE.md`, `docs/agents/plynling.md`, `plynling/visits.md`, `plynling/badges.md`, `plynling/stats.md` first; their rules bind.
- Every French line follows `docs/syncs-voice.md` (her voice) and `docs/plynling-writing-style.md`; Ping-Qilin is always a girl, pools are plain `string[]`.
- Her care writes **per-Plynling counters only**: never `EconomyLog` (`act.meal`, `act.pet`, `act.bath`).
- Ping-Qilin never scores, never finds items, her badges pay nothing (unchanged).
- Only badges nobody saw get the bots-channel line; rebuilt badges get none.
- Visits: 0–2 a day, between 10:00 and 20:00 Paris, uniform random host among living Plynlings, the ordinary visit flow, she never picks « 💌 », the knock pings the host's owner only.
- Unprompted posts check `SilenceService.IsSilent` and go to `BotsChannel.ResolveAsync`; no `DateTime.Now`; no `DateTimeOffset` comparisons in SQL.
- Version **8.33.0** in `ProjectSYNCS/config.yaml` with a `CHANGELOG.md` entry (no member names, no easter eggs).
- **No commit steps**: the owner commits by hand. Each task ends with `dotnet build` and the checks passing.

## Review Focus

1. **A restart mid-day** must not repeat a visit nor exceed two — the loop only takes moments `> now` (Task 5 schedule check + Task 6 loop code).
2. **A member feeding or petting her across a badge threshold**, then the sweep: no second announcement (Task 3 check `NoticeSkipsShown`).
3. **The rebuild running twice, or before the mascot is bound**: the flag and the `OwnerId == 0` guard (Task 4 check `RebuildOnce`).
4. **A badge earned while `/debug silence` is on**: stamped, never posted later (Task 3, sweep code — mirrors deaths).
5. **A host that can't be visited** (asleep, sick, frozen, owner gone, already visited by her today): skipped, the next candidate tried (Task 5 check `CandidateFilter`, Task 6 loop).

---

### Task 1: `Tend` counts its top-ups

**Files:**
- Modify: `ProjectSYNCS/Models/Plynling/Plynling.cs` (new columns + one `[NotMapped]` list, beside `PendingCounters`)
- Modify: `ProjectSYNCS/Helpers/Plynling/PlynlingLife.cs:343-384` (`Tend`)
- Modify: `ProjectSYNCS/Services/Plynling/PlynlingService.Life.cs:449-468` (`FlushMomentsAsync`)
- Create: migration `MascotCare` (`dotnet ef migrations add MascotCare`, from `ProjectSYNCS/`)
- Create: `tests/ProjectSYNCS.Checks/MascotCareChecks.cs`; Modify: `tests/ProjectSYNCS.Checks/Program.cs` (section 76)

**Interfaces:**
- Produces on `Plynling`: `DateTimeOffset? LastTendMealAt`, `LastTendPetAt`, `LastTendBathAt`, `DateTimeOffset? BadgeNoticeAt`, `bool CareRebuilt { get; set; } = true;` (column default false, so existing rows read false — the `ScoreRebuilt` pattern: no data step), and `[NotMapped] List<(ulong UserId, long Meals, long Pets)> PendingCarers`.
- Produces `PlynlingLife.TendFood = PlynlingFood.Mushroom` (`public const`).

- [ ] **Step 1: Write the failing checks** in `MascotCareChecks.Tend()` (pure, `PlynlingMascot.Bind(Bot)` first):

```csharp
// hunger under the floor only
var p = Mascot(hunger: 0.4, happiness: 0.9, hygiene: 0.9);
Expect(PlynlingLife.Tend(p, Now), "a top-up changes the row");
Expect(p.Meals == 1 && p.Pets == 0, "one meal counted");
Expect(p.PendingCounters.Contains((PlynlingCounters.Food(PlynlingLife.TendFood), 1)), "meal.food.mushroom pending");
Expect(p.PendingCarers.SequenceEqual(new[] { (Bot, 1L, 0L) }), "SYNCS a carer for the meal");
Expect(p.LastTendMealAt == Now && p.LastTendPetAt is null, "meal time stamped");
// happiness → pet.owner + LastTendPetAt; hygiene → bath.free + LastTendBathAt (same shape)
// nothing due → Meals, Pets, PendingCounters, PendingCarers unchanged, all three times unchanged
// frozen → nothing counted
```

- [ ] **Step 2:** `dotnet run --project tests/ProjectSYNCS.Checks` → FAIL (compile errors: members missing).
- [ ] **Step 3:** Add the model members and the migration; in `Tend`, after the existing assignments, count each topped-up need as above (`PlynlingCounters.PetOwner`, `PlynlingCounters.BathFree`, one `PendingCarers` entry per call with that call's meals and pets). In `FlushMomentsAsync`, flush `PendingCarers` through `PlynlingCounters.AddCarerAsync(_db_context, p, userId, meals, pets)` and clear it.
- [ ] **Step 4: Add the DB check** `MascotCareChecks.CareStoredAsync()` (in-memory SQLite like `StatsChecks.Db` — make that helper `internal` and reuse it): a mascot row with hunger 0.4 read through `GetByIdAsync` → stored `meal.food.mushroom` = 1, carer row (Bot) meals 1, `Meals` = 1, and **no** `EconomyDailyStats` row with metric `EconomyLog.ActMeal`.
- [ ] **Step 5:** `dotnet build` and the checks → PASS.

---

### Task 2: The care line on her card

**Files:**
- Modify: `ProjectSYNCS/Helpers/Plynling/PlynlingCardUi.cs` (new method)
- Modify: `ProjectSYNCS/Commands/Plynling/PlynlingModule/PlynlingModule.Rendering.cs:48-51` (`StatusText`)
- Test: `tests/ProjectSYNCS.Checks/MascotCareChecks.cs` (`CardLine()`)

**Interfaces:**
- Consumes: Task 1's `LastTendMealAt`, `LastTendPetAt`.
- Produces: `public static string? PlynlingCardUi.MascotCareLine(Plynling p)`.

- [ ] **Step 1: Write the failing check**:

```csharp
var p = Mascot(); p.LastTendMealAt = Now.AddHours(-3); p.LastTendPetAt = Now.AddMinutes(-40);
Expect(PlynlingCardUi.MascotCareLine(p) == $"🤍 Repas de SYNCS <t:{Now.AddHours(-3).ToUnixTimeSeconds()}:R> · Câlin <t:{Now.AddMinutes(-40).ToUnixTimeSeconds()}:R>", "both parts");
p.LastTendPetAt = null;  Expect(PlynlingCardUi.MascotCareLine(p)!.EndsWith(":R>") && !PlynlingCardUi.MascotCareLine(p)!.Contains("Câlin"), "meal only");
p.LastTendMealAt = null; Expect(PlynlingCardUi.MascotCareLine(p) is null, "nothing yet");
// a member's Plynling with the fields set → null; Ping-Qilin dead (DiedAt set) → null
```

- [ ] **Step 2:** Run checks → FAIL.
- [ ] **Step 3:** Implement; `StatusText` appends `"\n" + line` when non-null (inside the existing `TextDisplay`, **no new component**). Bath time is not shown.
- [ ] **Step 4:** Build + checks → PASS.

---

### Task 3: Unseen badges, one line in the bots channel

**Files:**
- Modify: `ProjectSYNCS/Services/Plynling/PlynlingService.Life.cs:383` (`AwardAsync`)
- Modify: callers that show badges — `PlynlingService.cs:220`, `:246`, `PlynlingService.Relations.cs:169-170`
- Modify: `ProjectSYNCS/Services/Plynling/PlynlingService.Units.cs` (`SweepItem`, `SweepOneAsync`)
- Modify: `ProjectSYNCS/Services/Plynling/PlynlingSweepService.cs:~118` (post after the notice switch)
- Modify: `ProjectSYNCS/Services/Plynling/PlynlingAnnouncer.cs` (new method)
- Modify: `ProjectSYNCS/Services/Personality/BotResponses/BotResponses.Plynlings.Mascot.cs` (new pool)
- Test: `MascotCareChecks.cs` (`BadgeNoticeAsync()`, `NoticeSkipsShown()`, pool check)

**Interfaces:**
- Produces: `AwardAsync(Plynling p, DateTimeOffset now, BadgeEvent evt = BadgeEvent.None, bool shown = false)` — when `shown && PlynlingMascot.Is(p) && fresh.Count > 0`, sets `p.BadgeNoticeAt = now`.
- Produces: `SweepItem(..., IReadOnlyList<string> MascotBadges)` (empty for everyone else).
- Produces: `PlynlingAnnouncer.AnnounceMascotBadgesAsync(Plynling p, IReadOnlyList<string> keys)` and `BotResponses.MascotBadgeLines` (`string[]`, `{0}` = the badges as « icon Name », joined with « , » and « et »).

- [ ] **Step 1: Write the failing checks**:

```csharp
// BadgeNoticeAsync: BadgeNoticeAt = Now-1h, Meals = 9, hunger 0.4 → SweepOneAsync(id, Now)
Expect(item.MascotBadges.SequenceEqual(new[] { "meals_10" }), "her own care's badge announced");
Expect(Reload().BadgeNoticeAt == Now, "stamped in the unit, before any post");
Expect((await SweepOneAsync(id, Now.AddHours(1))).MascotBadges.Count == 0, "announced once");
// BadgeNoticeAt null (never stamped) → MascotBadges empty and BadgeNoticeAt set: nothing older is announced
// NoticeSkipsShown: Meals = 49, a member feeds her (FeedAsync) → reply carries the badge, BadgeNoticeAt == that now;
//   the next SweepOneAsync → MascotBadges empty
// a member's own Plynling crossing a badge in the sweep → MascotBadges empty
// every MascotBadgeLines line: string.Format(line, "🍄 Gourmande") doesn't throw and contains it
```

- [ ] **Step 2:** Run checks → FAIL.
- [ ] **Step 3:** Add `shown`; pass `shown: true` at the four call sites listed. In `SweepOneAsync`, after `TickEventsAsync`, for the mascot only: if `BadgeNoticeAt` is null set it to `now` and return none; else gather her badge keys with `EarnedAt > BadgeNoticeAt` (stored + `Local`, filtered in memory), set `BadgeNoticeAt = now`, put them on the item. In the sweep loop, after the notice switch: `if (!silent && item.MascotBadges.Count > 0) await _announcer.AnnounceMascotBadgesAsync(plynling, item.MascotBadges);`. The announcer resolves `BotsChannel.ResolveAsync`, picks with `ResponsePicker`, sends through `BotChat.PostWithTypingAsync(channel, line, logger, "mascot badge", AllowedMentions.None)`; it swallows and logs (add `GuildConfigService` / `ResponsePicker` to its constructor if missing). Write ~10 lines for the pool: proud, possessive, short (« Ping-Qilin vient d'avoir {0}. Évidemment, c'est moi qui cuisine ♡ »).
- [ ] **Step 4:** Build + checks → PASS.

---

### Task 4: The one-time rebuild

**Files:**
- Create: `ProjectSYNCS/Helpers/Plynling/MascotCareHistory.cs`
- Create: `ProjectSYNCS/Services/Plynling/PlynlingService.MascotCare.cs` (partial)
- Modify: `ProjectSYNCS/Services/Plynling/PlynlingMascotService.cs:58-74` (`EnsureAsync`, after `EnsureMascotAsync`)
- Test: `MascotCareChecks.cs` (`History()`, `RebuildOnceAsync()`)

**Interfaces:**
- Consumes: Task 1's fields and `TendFood`; Task 3's `BadgeNoticeAt`.
- Produces:
  - `public sealed record MascotCareEstimate(long Meals, long Pets, long Baths)`
  - `public static MascotCareEstimate MascotCareHistory.Estimate(TimeSpan lived, long memberMeals, long memberPets)` — needed = ⌊lived ÷ interval⌋ with intervals `(TendMeal − TendFloor) × HungerLife` (28.8 h), `(TendCheer − TendFloor) × HappinessLife` (10.8 h), `(1 − TendFloor) × HygieneLife` (36 h); her share = max(0, needed − members'); baths have no members' share. (Make `TendMeal` / `TendCheer` `internal const` if the helper needs them.)
  - `public static DateTimeOffset MascotCareHistory.NthAt(long n, long total, DateTimeOffset from, DateTimeOffset to)` — the n-th of `total` events spread evenly: `from + (to − from) × n / total`, clamped to `[from, to]`.
  - `public Task PlynlingService.RebuildMascotCareAsync(ulong guildId, DateTimeOffset now)` (through `UnitAsync`).

- [ ] **Step 1: Write the failing checks**:

```csharp
var e = MascotCareHistory.Estimate(TimeSpan.FromDays(60), memberMeals: 0, memberPets: 0);
Expect(e == new MascotCareEstimate(50, 133, 40), $"60 days alone: {e}");
Expect(MascotCareHistory.Estimate(TimeSpan.FromDays(60), 80, 200) == new MascotCareEstimate(0, 0, 40), "members fed more: never negative");
Expect(MascotCareHistory.NthAt(10, 50, From, To) == From + (To - From) * 0.2, "spread evenly");
// RebuildOnceAsync: a mascot adopted 60 days ago, CareRebuilt = false, Meals = 0
//   → Meals == 50, meal.food.mushroom == 50, pet.owner == 133, bath.free == 40, carer (Bot) meals 50 pets 133
//   → badges meals_10 and meals_50 earned, EarnedAt == NthAt(10, 50, adopted, now) and NthAt(50, …), their journal moments dated the same
//   → LastTendMealAt == NthAt(50, 50, …) (= now), BadgeNoticeAt == now, CareRebuilt
//   → a second RebuildMascotCareAsync changes nothing; the next SweepOneAsync → MascotBadges empty
// a member's row with CareRebuilt = false → untouched; OwnerId unbound (0) → nothing happens
```

- [ ] **Step 2:** Run checks → FAIL.
- [ ] **Step 3:** Implement. The service loads her row (`OwnerId == PlynlingMascot.OwnerId`, guild), returns when unbound, missing or `CareRebuilt`; estimates from `PlynlingLife.Age(p, now)`; adds the shares to `Meals` / `Pets`, the three counters and her carer row; sets the `LastTend…At` that have a share (`NthAt(total, total, AdoptedAt, now)`); calls `AwardAsync(p, now)` and then re-dates each fresh care badge (`gourmet` tiers by `Meals`, `cuddly` by `Pets`, using `BadgeInfo.Threshold` and the palier's total) on both its `PlynlingBadge` row and its `JournalKind.Badge` entry in `Local`; other fresh badges keep `now`. Sets `BadgeNoticeAt = now`, `CareRebuilt = true`, saves. `PlynlingMascotService.EnsureAsync` calls it in the same per-guild `try`.
- [ ] **Step 4:** Build + checks → PASS.

---

### Task 5: Her outings — the schedule, her option, the candidates

**Files:**
- Create: `ProjectSYNCS/Helpers/Plynling/Visits/MascotOuting.cs`
- Modify: `ProjectSYNCS/Helpers/Plynling/Visits/VisitOdds.cs` (beside `MascotReaction`)
- Test: `tests/ProjectSYNCS.Checks/MascotCareChecks.cs` (`Outing()`)

**Interfaces:**
- Produces:
  - `public static IReadOnlyList<DateTimeOffset> MascotOuting.MomentsFor(int dayKey)` — date-only like `QuokkaRaid.SlotsFor` (same on every server, so the loop sleeps to one instant): count `StableRoll.Pick({0,1,2}, dayKey, Salt, 0)`; distinct hours in 10..19 at least 2 apart, ordered; a hashed minute each; `AppTime.AtWallClock`. Constants `FirstHour = 10`, `LastHour = 19`, `MaxPerDay = 2`, a new `Salt`.
  - `public static bool MascotOuting.CanHost(Plynling p, DateTimeOffset now)` — alive, not the mascot, not frozen, not sick, not `IsAsleep`.
  - `public static VisitChoice VisitOdds.MascotOption(VisitScene scene, IReadOnlyDictionary<AiAxis, int> herAxes)` — `MascotReaction`'s rule over `scene.Options`.

- [ ] **Step 1: Write the failing checks**:

```csharp
// every day 2026-01-01 → 2035-12-31 (DST days included):
//   Count ∈ {0,1,2}; each moment's Paris wall clock in [10:00, 20:00); consecutive ≥ 1 h apart; MomentsFor(d) equals itself
//   mean count over the decade within [0.9, 1.1]
// MascotOption: a scene whose second option's lean matches best → that option; all equal → Options[0]
// CandidateFilter (CanHost): dead, mascot, frozen, sick → false; 03:00 Paris → false; a healthy one at 14:00 → true
```

- [ ] **Step 2:** Run checks → FAIL.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Build + checks → PASS.

---

### Task 6: `MascotVisitService` — the visit loop

**Files:**
- Modify: `ProjectSYNCS/Commands/Plynling/PlynlingModule/PlynlingModule.cs:196-229` (split `OpenVisitAsync`)
- Modify: `ProjectSYNCS/Helpers/Core/CardSend.cs:46` (`SendCardAsync` gains `AllowedMentions? allowedMentions = null`, default `None` as today)
- Create: `ProjectSYNCS/Services/Plynling/MascotVisitService.cs`
- Modify: `ProjectSYNCS/Program.cs:~238` (singleton + hosted, like `QuokkaRaidService`)
- Test: `MascotCareChecks.cs` (`MascotKnockAsync()`)

**Interfaces:**
- Consumes: Task 5's `MomentsFor`, `CanHost`, `MascotOption`.
- Produces:
  - `public sealed record VisitPrep(string? Refusal, VisitScene? Scene = null, Plynling? Mine = null, Plynling? Theirs = null, VisitTerms? Terms = null)`
  - `public static Task<VisitPrep> PlynlingModule.PrepareVisitAsync(PlynlingService plynlings, PlynlingCooldowns cooldowns, ResponsePicker picker, ulong guildId, ulong visitorId, IUser host, DateTimeOffset now)` — today's checks and scene draw; `OpenVisitAsync` becomes prep + `BuildChoice`, behaviour unchanged.

- [ ] **Step 1: Write the failing check** `MascotKnockAsync()`: with the bot as visitor and a healthy member's Plynling at 14:00 Paris, `PrepareVisitAsync` returns no refusal and a scene; `BuildKnock(scene, MascotOption(scene, axes), her, theirs, owner, Now + VisitInviteLife, Now)` builds, its text contains `<@owner>`, and it holds ≤ 40 components; the same call for a pair already visited today returns `VisitedToday`.
- [ ] **Step 2:** Run checks → FAIL.
- [ ] **Step 3:** Split `OpenVisitAsync`; add the `SendCardAsync` parameter.
- [ ] **Step 4:** Write `MascotVisitService : BackgroundService` on `QuokkaRaidService`'s shape: next = first of `MomentsFor(today)` ∪ `MomentsFor(PlynlingLife.NextDay(today))` with `t > now` (so a restart skips past moments and never repeats one); `Task.Delay`; when connected, **per guild in its own `try`**: skip if `_silence.IsSilent`; open a scope; her Plynling (`GetCurrentAsync(guild, PlynlingMascot.OwnerId, now)`), skip if missing or frozen; candidates = `GetLivingAsync(guild, now)` where `CanHost`, owner `guild.GetUser(id)` is a non-bot member, and not `cooldowns.VisitedToday(botId, ownerId, day)`; shuffle with `Random.Shared`; take the first whose `PrepareVisitAsync` has no refusal; option by `MascotOption(scene, await plynlings.AxesAsync(her))`; `BotsChannel.ResolveAsync` (none → skip); `SendCardAsync(knock, allowedMentions: new AllowedMentions { UserIds = new List<ulong> { ownerId } })`. Log one line per visit posted. No other message (the spec's optional `MascotOutingLines` is dropped: it would be extra talk). Then `Task.Delay(5 s)` and loop.
- [ ] **Step 5:** Build + checks → PASS. Then run against the dev guild with `/debug` time or a temporary `MomentsFor` override (not committed) and click the knock: the visit plays like any other.

---

### Task 7: Docs, version, changelog

**Files:**
- Modify: `docs/agents/plynling.md` (*The mascot*: her care counts, card line, unseen-badge notice, rebuild, outings), `docs/agents/plynling/visits.md` (her outings), `docs/agents/plynling/badges.md` (`shown`), `README.md` (the Ping-Qilin paragraph), the guide's Plynling page under `guide/` (one line in her voice: she now takes Ping-Qilin visiting, and her care counts)
- Modify: `ProjectSYNCS/config.yaml` → `version: "8.33.0"`; `ProjectSYNCS/CHANGELOG.md` → `## 8.33.0 — 2026-12-03`

- [ ] **Step 1:** Write the doc changes (rules and reasons, not the story).
- [ ] **Step 2:** Changelog bullets: SYNCS's care of Ping-Qilin now counts (stats, badges, card line), past care rebuilt; a line when Ping-Qilin earns a badge on her own; SYNCS takes Ping-Qilin to visit a random Plynling up to twice a day.
- [ ] **Step 3:** `dotnet build` (no warnings), `dotnet run --project tests/ProjectSYNCS.Checks` → `ALL CHECKS PASSED` (section 69 still passes: no new command).
