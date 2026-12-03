# Ping-Qilin: SYNCS's care made visible, and her own visits

Date: 2026-12-03. Status: approved and built. **Changed in review:** `BadgeNoticeAt` was replaced by a per-badge
`PlynlingBadge.Unseen` flag (a timestamp could repeat or hide an announcement), and her outings knock each host
at most once a day.

## Why

SYNCS talks like Ping-Qilin's mother, but nothing she does shows it: `PlynlingLife.Tend` silently tops
Ping-Qilin's needs up, her events are decided alone and never shown, and Ping-Qilin only ever *receives*
visits. The owner wants SYNCS to look involved with her Plynling — **seen on Ping-Qilin's card, stats and
journal, through badges**, with **as little extra talk in the channel as possible**.

## Goals

1. Every top-up `Tend` performs counts as care from her owner (SYNCS): meals, pets and baths on the row
   and in the stats counters, SYNCS as a carer, so Ping-Qilin climbs **Gourmande** and **Pot de colle**.
2. Ping-Qilin's card shows when SYNCS last fed and petted her.
3. One line in the bots channel **only when Ping-Qilin earns a badge**.
4. The care she gave before this ships is **rebuilt once**, as an estimate, badges included.
5. SYNCS takes Ping-Qilin to visit **a random living Plynling**, 0–2 times a day, during the day, played
   exactly like any visit.

## Non-goals

- Ping-Qilin still never earns score, never ranks, never finds items (unchanged).
- No change to how `Tend` decides (floor 50 %, meal to 90 %, cheer to 80 %, bath to 100 %).
- No state-aware chatter, no showing her alone-decided events, no protective-mother lines on bonds
  (ideas 2, 4, 5, 6 of the first discussion — later, maybe).
- No new command.

## Anti-goals (a failure even if it works)

- SYNCS posting noticeably more in the channel: one post per top-up, a burst of badge posts on ship day,
  more than two visits a day, or a visit at night.
- The journal flooded by care (the reason `Visited` / `Hosted` stopped being written): **no journal line
  per top-up**; care reaches the journal only through badge moments.
- A visit that behaves differently from a member's (different odds, different buttons, different results).

## Approaches

**Care counting — one sensible way, taken:** count at the moment `Tend` tops up, riding the pending fields
`Settle` already uses (`PendingCounters`; the row's `Meals` / `Pets` columns), so the counts land in the
save that follows the read. Lists that settle in memory without saving stay right: the next saving read
replays the same top-up. Rejected: deriving the counts from age at read time — members' care makes them
unknowable.

**Visits — the owner picked A.**

- **A. Its own loop, `MascotVisitService` (picked).** Checks every few minutes. Each guild's day draws 0–2
  moments in the daytime window from a hash of (guild, Paris day). When one comes due she picks a host
  and her option and posts the knock. Nothing is stored: on start the loop treats every moment already
  past as spent, so a restart can skip one but never repeat one or exceed two. Fits "every loop has its own
  interval".
- B. Inside the hourly `PlynlingSweepService`. Rejected: moments on the hour, a slow sweep delays her
  visit, and it widens the sweep's job against the one-interval-per-job rule.

## Design — care

### Counting the top-ups (`PlynlingLife.Tend`)

`Tend` stays pure. When it tops up:

- **hunger** → `p.Meals++`, the per-food counter `PlynlingCounters.Food(f)` (`meal.food.<food>`) for one
  fixed ordinary food (the cheapest in the catalogue; builder picks the constant), and
  `p.LastTendMealAt = now`.
- **happiness** → `p.Pets++`, `pet.owner` (« Caresses de son humain » on the sheet), `p.LastTendPetAt = now`.
- **hygiene** → `bath.free`, `p.LastTendBathAt = now`.

These are **per-Plynling counters only**: neither `Tend` nor the rebuild writes the guild-wide
`EconomyLog` activity metrics (`act.meal`, `act.pet`, `act.bath`, shown on `/admin dashboard`) — the
owner's call, for the reason her badges pay nothing: no activity from nowhere on the dashboard.

Counter increments go on `PendingCounters` (flushed by `FlushMomentsAsync`, which every save path after a
settle already calls). SYNCS must also count as a **carer** (`PlynlingCarer`, meals and pets): add a pending
carer increment beside `PendingCounters`, flushed the same way, keyed on `PlynlingMascot.OwnerId`.
Ping-Qilin's `FedByOthers` (« Chouchoute du village ») is members only — SYNCS is the owner, so she never
counts there. Nothing pays cailloux and nothing scores (`PlynlingScore.AddAsync` already skips her).

Badges need no new hook: the sweep's `ProgressAsync` already re-checks every palier hourly, and any member
action on her calls `AwardAsync`. Her badges keep paying nothing.

### The card line

Ping-Qilin's card (`PlynlingModule.BuildCardAsync` → card builder), inside an existing text display so it
costs **no component**, only while alive:

```
🤍 Repas de SYNCS : <t:…:R> · Câlin : <t:…:R>
```

A part is left out while its time is null (before the first top-up after ship, and right after the rebuild
if the estimate gave none). Bath time is stored for the stats/rebuild but not shown (builder may add it if
the line stays short). Wording in her voice is fine; follow `docs/syncs-voice.md`.

### The badge line in the bots channel

The sweep runs one unit per Plynling (`SweepOneAsync`), with no per-guild Plynling pass. Right after
**her** `SweepOneAsync`, one more small unit: her `PlynlingBadge` rows with `EarnedAt > p.BadgeNoticeAt` are announced in the bots channel (`BotsChannel.ResolveAsync`) through `BotChat`,
one message per pass (several badges earned in one pass share one line), from a new pool
`MascotBadgeLines` (plain `string[]`, she is always a girl; `{0}` = the badge's icon + name). Skipped when
`SilenceService.IsSilent`.

**Only badges nobody saw are announced** (the owner's call): those earned through her own care or with
time, which only the sweep finds. A badge earned during an action whose reply already shows it — a
member's meal or pet on her card (`PlynlingBadges.NewBadgeLines`), a visit ending listing both sides'
badges (« Voyageuse » from her own visits included), an event — must not be posted again. So **every
path that shows her new badges advances `BadgeNoticeAt` in its own save**; only the sweep's
`ProgressAsync` leaves it, and the rebuild sets it to now. Builder's call how (e.g. an `AwardAsync`
argument saying whether the caller shows them). `BadgeNoticeAt` is written **before** the send (the sweep's flag-then-side-effect
rule), so a failed post is logged once, not retried hourly. Up to an hour's delay is accepted.

### The one-time rebuild

**It cannot run in `PlynlingScoreRebuild`**: that runs before the bot connects, and the mascot's owner id
is only bound on Ready. It runs in `PlynlingMascotService.EnsureAsync`, per guild, after the mascot exists,
guarded by a stored flag `CareRebuilt` on the row (default `true` for new rows; the migration sets it
`false` on **every** existing row, since no migration can tell which row is hers — her owner id is bound
at runtime and differs between dev and prod. Only the Ready-time code reads it, and only on her row). Pure logic in a helper
(`MascotCareHistory`), checkable.

Estimate over Ping-Qilin's **lived age** (`PlynlingLife.Age`, frozen time excluded), at the base drain rates:

- meals needed ≈ age ÷ ((`TendMeal` − `TendFloor`) × `HungerLife`) ≈ one per 28.8 h
- pets needed ≈ age ÷ ((`TendCheer` − `TendFloor`) × `HappinessLife`) ≈ one per 10.8 h
- baths needed ≈ age ÷ ((1 − `TendFloor`) × `HygieneLife`) ≈ one per 36 h

SYNCS's share = max(0, needed − what members already gave): `p.Meals` and `p.Pets`. Baths are owner-only
(a member's « Laver » on her is answered with `PlynlingText.MascotBath`), so members gave none and her bath
share is the whole estimate. Her share is added to `Meals`, `Pets`, the counters and her carer row; the three `LastTend…At`
are set to the estimated last top-up (or left null when her share is 0). Her top-ups are spread evenly over
her lived life, so the n-th one is dated creation + n × (life ÷ needed).

Badges the rebuilt counts unlock are **awarded in the same unit, each dated when the estimate crossed its
threshold** (journal moment and `EarnedAt` alike), and `BadgeNoticeAt` is set to now — **no bots-channel
post for rebuilt badges**. A badge already earned is untouched (the unique index).

### Data

One migration (schema + the flag's backfill, a deliberate data step — read `architecture.md`'s data
migration rules): `Plynling.LastTendMealAt`, `LastTendPetAt`, `LastTendBathAt` (nullable
`DateTimeOffset`), `BadgeNoticeAt` (nullable), `CareRebuilt` (bool, default true; false for every existing
row). Columns on every Plynling, only the mascot uses them — accepted over a side table.

## Design — her visits

### When

`MascotVisitService`, a `BackgroundService` with its own interval (5 min; builder may tune). For each guild
and Paris day, `MascotVisitSchedule.For(guildId, day)` (pure, hashed — never `Random`) returns 0, 1 or 2
moments (about a third each; average one a day), each uniformly in **10:00–20:00 Paris**, at least an hour
apart. The loop keeps an in-memory "checked up to" instant, set to *now* on start, so moments already past
at start are spent. Each due moment is tried once, per guild, inside its own `try` (a failure logs and the
loop goes on).

### Whether, and who

A moment is skipped (not retried) when: `SilenceService.IsSilent`; Ping-Qilin is frozen; no bots channel
resolves; no candidate. Candidates: living Plynlings of the guild (`GetLivingAsync`), not hers, not frozen,
not sick, not asleep, whose owner is still a member (`Guild.GetUser` non-null, not a bot), and not already
visited by her today (stored `LastVisitDay` or the in-memory `PlynlingCooldowns`). **Uniform random** among
them (`Random.Shared`; no weighting by activity, friendship or novelty — the owner's choice).

### How

- Open through `PlynlingModule.OpenVisitAsync`'s checks with SYNCS as visitor, so every rule is the same.
  It returns only a choice card today; it needs to also return the drawn scene (or a sibling that returns
  `scene`, `mine`, `theirs`) so the loop can skip the visitor's choice step.
- **Her option**: `VisitOdds.MascotOption(scene, herAxes)` — the visitor option whose lean best matches her
  axes, ties in file order, the mirror of `MascotReaction`. **She never picks « 💌 »**: going straight to
  the knock skips the confession step by construction. Someone may still confess to Ping-Qilin when *they*
  visit her (unchanged).
- Post `PlynlingVisitCards.BuildKnock(scene, option, her, host, hostOwnerId, now + VisitInviteLife, now)` in
  the bots channel, **pinging the host's owner only** (`AllowedMentions` with that id — the same single ping
  a member's visit makes), the Components V2 send rules (`CardSend`, since the card carries pictures).
- From there it is any visit: the host's owner answers `pvr:` within two hours, the existing handler and
  `PlynlingVisitRunner.RunAsync` play it, bonds move, the host gets `Hosted` (« Hôte »), possible finds and
  score; Ping-Qilin gets `Visits` (« Voyageuse »), no finds, no score. Unanswered, it expires as any knock.
- Verify the `pvr:` path accepts a bot-owned visitor (the visitor's owner is read from the visitor row; the
  refusal chain and `VisitSelf` must not trip on it).

### Text

No message besides the knock. The knock may carry one short line in her voice from a new pool
`MascotOutingLines` (plain `string[]`) above the scene, if the card's component budget allows — **builder's
call to drop it** if it costs a component or reads as extra chatter.

## Constraints that bind

- Components V2: count components before adding to the card or knock (40 max).
- Every unprompted post checks `SilenceService` and goes to the bots channel; `BotChat` for the badge line.
- Paris time via `AppTime`; no `DateTime.Now`; no `DateTimeOffset` comparisons in SQL (filter in memory).
- A singleton loop opens a scope per unit of work and never injects a DB service.
- Plynling lines: `docs/plynling-writing-style.md`; her lines: `docs/syncs-voice.md`. French for every
  user-facing string.
- Version: **minor bump to 8.33.0** (new behaviour + migration), with a `CHANGELOG.md` entry (no member names).
- Docs: `docs/agents/plynling.md` (*The mascot*) and `plynling/visits.md`; README's Ping-Qilin paragraph and
  the guide's Plynling page say she now visits and that her care counts. `/plynling help` only if it fits
  under 6000.

## Checks (`tests/ProjectSYNCS.Checks`)

- `Tend` top-ups: each need's top-up increments the right count and timestamp; none when nothing is due.
- `MascotCareHistory`: shares never negative, dates spread over lived age, thresholds dated correctly,
  frozen time excluded.
- `MascotVisitSchedule`: 0–2 moments, always 10:00–20:00 Paris, ≥ 1 h apart, stable for a given day; over
  a few years the count averages about one a day; DST days included.
- `MascotOption` mirrors `MascotReaction` (best lean, file-order ties).

## Left to the builder

The loop interval; the fixed food; exact wording of the card line and the two pools (through the voice and
writing docs); whether the bath time shows on the card; whether `MascotOutingLines` fits; how
`OpenVisitAsync` is split to hand back the scene; the pending-carer mechanism's shape.
