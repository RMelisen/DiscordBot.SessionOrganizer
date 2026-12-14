# Plynlings

The virtual pet. `/plynling` (`PlynlingModule`), card buttons in `PlynlingComponentHandler`, state
rules in `Helpers/Plynling/PlynlingLife`. Money, items and cosmetics are in `economy.md`. **Before writing any
Plynling line, read `docs/plynling-writing-style.md`.**

Traits, stats, the personality title, events, stress and modifiers are in
`plynling-events.md`.

**`/pl` is a shortcut for `/plynling`**, asked for by people on phones ("/pl v" finds "pl view",
never "plynling view"). Discord has no aliases, so `PlynlingModule` is **abstract and group-less**
and `Commands/Plynling/PlynlingGroups.cs` registers it twice: `PlynlingLongModule` (`/plynling`) and
`PlynlingShortModule` (`/pl`). Discord.Net picks up inherited `[SlashCommand]`s and
`[CommandContextType]`, and skips abstract modules, so **a command added to `PlynlingModule` lands in
both** — and counts toward each one's 25-subcommand cap. **Never put a `[ModalInteraction]` or
`[ComponentInteraction]` on `PlynlingModule`**: it would register once per group, two owners for one
custom-id. Keep the handler `protected` there and bind it in `PlynlingLongModule` only
(`ignoreGroupNames` lets it answer a modal opened from either group). Both subclasses repeat the
base constructor, so a new dependency goes in three places. Texts keep saying `/plynling`; the
shortcut is mentioned once in each help.

**Typed shortcuts** — `;pl` (your card), `;pl @x`, `;pl visit @x` (also `;visit @x`, typed in the wild), `;forage [place]`, `;work` and `;daily`
(all three also under `;pl`), sent as a plain message. Whatever follows `;forage` is a place, matched by
`ForagePlaces.Match` (accents, case and a leading article ignored; aliases such as `riviere`, `marais`);
one that matches nothing sets `Shortcut.BadPlace` and is answered with `PlynlingShortcut.Where`, never run
(no forage, no wait started). See `economy/inventory.md`, *Forage places*. Grammar in `Helpers/Plynling/PlynlingShortcut` (pure: only an
exact first word counts, so `;-;` or `;plop` stay chatter); `PlynlingShortcutService` runs them,
first in `BotService`'s message fan-out, and **a handled message goes no further** — no XP, no
passive cailloux, no chatter, like the slash command it stands for.
- **They run the slash command's own code**, never a copy: `PlynlingModule.ViewLineAsync` (the
  daily gift included), `BuildCardAsync`, `ForageReply`, `OpenVisitAsync` (every visit check, the scene drawn and
  the first visit card), `EconomyModule.WorkReply` and `EconomyModule.DailyReply`. A behaviour change goes there, and
  both entry points follow.
- **A message cannot be answered privately**: a refusal is a reply that deletes itself after 15 s.
  Successes are the same public answers as the commands, as replies.
- **The first visit card does not ping** from `;pl visit @x` — the person's own message already did.
- **Her name stands for her tag** (`;pl syncs`, `;pl visit syncs`, `;visit syncs`, a hand-typed `@syncs`):
  `Shortcut.Her`, since the grammar is pure and doesn't know her id; the service puts in
  `Guild.CurrentUser`, so it is Ping-Qilin's card or a visit to her. Any other name stays the usage line.
- Only the commands that are routine and need no form: anything with a modal (`passion`,
  `abandon`) or several options stays a slash command. An unknown `;pl …` gets the usage line.
- Its own `CooldownGate` per (person, shortcut), 3 s, drops repeats silently.

## State is computed; nothing ticks

`Plynling` stores hunger, happiness and hygiene **as they were at `NeedsAsOf`**; `PlynlingLife`
derives current values from elapsed time. Every transition **rebases** (compute, store, restart the
clock). `Rebase` must compute **every** value before storing any — `HappinessAt` reads the stored
hygiene.

**`PlynlingLife.Settle` brings a row up to now, and every read in `PlynlingService` goes through
it**: an expired self-freeze thaws at the moment it was due, then a starved one dies at the moment it
starved, so a death found by a command and one found by the sweep are identical (same instant, age,
memorial). Age is `AgeBankedSeconds` + the live stretch since `LiveSince`; frozen and dead time is
never banked. A single-row read saves what it settled (so a sickness's on-action appears when its
owner looks); **the lists — `GetLivingAsync` (`/plynling list`, the race) and `GetGraveyardAsync` —
load untracked and settle in memory only**, like the role's owner list: a list must not write a row per
Plynling, and Settle reproduces the same death for the sweep or the next action to store. Their rows
are for display; never hand one to a writer.

### Concurrency — `Version` and units of work

**`Plynling` and `PlynlingRelation` carry a `Version` concurrency token**, bumped for every modified
row in `AppDbContext.SaveChanges` (SQLite has no rowversion). Every transition rewrites the needs
whole, so without it the slower of two saves that read the same row (the sweep and a meal; two people
feeding one Plynling) silently undid the faster — and a paid meal vanished. Now it throws.

- **Every public `PlynlingService` entry point that may save runs through `UnitAsync`**, which on a
  conflict clears the context and runs the unit again from its start (the `EconomySave` shape): it
  re-reads and re-checks everything. Nested calls pass straight through, so only the outermost unit
  retries. Write the public method as `UnitAsync(() => XOnceAsync(…))`.
- **A unit may run more than once**: nothing outside the database before its last save (DMs, posts,
  `BadgeAwarder` come after), and act on the Plynling a unit *returns* — one held from an earlier unit
  may be detached by a retry. `TryGiftAsync` works on the caller's Plynling, so it is not retried: a
  conflict, or a detached Plynling, leaves the day's draw unspent.
- Queued on-actions survive a retry (an attempt may have saved the fact behind one before the
  conflict); `QueueOnAction` and the flush's open-event check keep one queued twice from landing twice.
- **A `catch (DbUpdateException)` meant for a unique index must exclude
  `DbUpdateConcurrencyException`** (it derives from it), or a conflict reads as « déjà un Plynling ».
- The sweep's per-Plynling work is one unit (`SweepOneAsync`), which also sets the notice's flag; the
  sweep sends the notice after.

**One living Plynling per person is enforced by a partial unique index**
(`HasFilter("\"DiedAt\" IS NULL")`), so racing adoptions or resurrections can't both land. Services
still check first; the index makes the check safe.

**`PlynlingSweepService` (hourly; first pass 2 min after start, so an update takes effect at once;
`/debug sweep` runs one on demand, never alongside a running one) is a safety net** for what nobody
else triggers: announcing deaths
(`DeathAnnounced`), the single warning DM (`WarningSent`, re-armed by feeding), thawing expired
self-freezes, time-earned badges and moments. It saves the flag **before** the side effect (in
`SweepOneAsync`'s unit), so a failed announcement is logged once rather than retried hourly. Deaths and resurrections are
announced in the guild's game channel (`PlynlingAnnouncer.ResolveGameChannelAsync`: the one set with
`/config game-channel`, else `DefaultGameChannelId` when it belongs to that guild). A guild with
neither is logged and skipped, never cross-posted.

### Sleep (01:00–05:00 Paris)

Time of day, not a need: `PlynlingLife.IsAsleep` reads the Paris wall clock; `Mood` returns
`Sleeping` (frozen still wins); nothing is stored. Hunger keeps dropping, but **death moves**:
`EffectiveDeathAt` puts a death due in the window at 05:00, and `Settle`, `ShouldWarn` and the feed
re-arm all read the effective instant, never raw `DeathAt`. The warning (`WarnAt`) is 12 h before
effective death, pulled back to 23:00 when it would land between 23:00 and 05:00. `WakeAfter` and
`WarnAt` build instants from the Paris wall clock because both DST changes fall in the window (the
harness pins 2026-03-29 and 2026-10-25).

### Happiness, gift and sulking

`PlynlingLife.MealFactor` scales a meal's **hunger** only: ×1.15 above 80% happiness, ×0.75 below
30%, measured before the meal. `IsSulking` (happiness < 0.5%, shown as 0%) refuses every meal free of
charge — **except while starving**: the sulk must never be what kills it (and at night petting is
refused, so nothing could end it). **The happy gift** is one draw per Paris day (`LastGiftDay`,
stored so a restart can't grant a second), made on the owner's first look while happy (`/plynling
view`, or a pet or meal from the card); a look while not happy leaves the draw unspent. Stress levels
and modifiers change drain rates, the meal factor and the gift chance — see `plynling-events.md`.

### Hygiene

A third need; dirt is a knock-on, never a killer. Below `DirtyBelow` (33%), happiness drains
`DirtyHappinessFactor` faster **from the exact instant** hygiene crosses it — `HappinessAt` is two
exact straight pieces. « Laver » is owner-only, free, rationed in memory like petting.

**The soap** (`care.soap`) pays for a bath while the free one is on cooldown, and **never
unannounced**: the card swaps « Laver » (`plyn:bath`) for « Laver · utilise 1 savon (×N) »
(`plyn:soap`) only while the cooldown runs and the owner holds soap (`GetBathSoapAsync`, a
non-claiming `CooldownGate.ReadyAt` peek). Only the `plyn:soap` verb may spend one. A card left open
goes stale both ways, so the handler re-decides: `plyn:soap` with the free bath back bathes for
free and says the soap was kept; a plain `plyn:bath` on cooldown, from someone holding soap,
redraws the card (now offering the soap) instead of refusing. A soap bath leaves the cooldown
running and counts as `act.bath`.

### Sickness — one 05:00 morning at a time, every roll hashed

`LastMorningDay` is the last morning played; `Settle` plays each later morning in time order (a
starvation due first wins and stops the loop; frozen mornings are skipped but recorded). **Rolls come
from `PlynlingSickness.Roll(id, day, purpose)`, never a `Random`** — the same morning must decide the
same way whoever settles it. `Settle` stays pure, so its journal moments ride on
`Plynling.PendingMoments` (not mapped) until `FlushMomentsAsync` — **every save path after a settle
must call it**. `DeathCause` and the `FellSick` / `Recovered` journal kinds are ints
(**append-only**). Sick means: half meals, no games, no visits either way, no self-freeze (freezing
pauses the illness and would dodge the death rolls). `/admin plynling cure` sends no DM on purpose;
`/debug plynling` exists because sickness is rare by design.

### Life stages

`PlynlingLife.Stage` derives them from `Age`, never stored: bébé (< 7 d), ado (< 14 d), adulte (< 180 d), ancien. A frozen
Plynling doesn't grow up; a resurrected one resumes. Nothing about needs or death reads them; they
gate trait draws (`plynling-events.md`). Every species shows the label; only a **bébé** of a species in
`PlynlingArt.StagedSpecies` gets its own picture (ado/ancien art was dropped by the owner).

## The Plynling role

**A strict mirror**: the role configured with `/config plynling-role` is held by everyone with a
living Plynling (frozen counts) and by nobody else — `PlynlingRoleService` says who, and
`RoleMirror` (`Services/Core`, shared with the quiz's Grosse tête) adds it where missing and removes
it everywhere else, hand-given copies included. Flair and a ping group; it gates nothing,
so being an hour late is harmless.

- **Two paths, one rule.** `SyncMemberAsync` right after a life change, so the role arrives at once;
  `SyncGuildAsync` as the **last step of every `PlynlingSweepService` pass**, after deaths are
  stamped. Deaths are lazy and raise nothing, so only the sweep covers them.
- **The hooked life changes**: adopt and abandon (`PlynlingModule`) and staff resurrect
  (`AdminModule`). **A new path that creates or ends a living Plynling must call
  `SyncMemberAsync`** — otherwise its people wait up to an hour. The one deliberate exception is
  `PlynlingMascotService.EnsureMascotAsync`: her mascot is a living Plynling she owns, so **SYNCS
  holds the role herself** (and counts in `set`/`create`'s numbers) — the mirror applies to her too,
  and the hourly pass is soon enough for a bot.
- The owner list is **read-only**: loaded `AsNoTracking`, settled in memory
  (`GetLivingOwnerIdsAsync`), so an unnoticed death counts without the read writing it.
- **The pass is skipped when `!guild.HasAllMembers`**: on half a member list, owners look departed.
- **At most 25 removals a pass** (`RoleMirrorRules.MaxRemovalsPerPass`): a wrong owner list must not
  strip the whole guild at once. Additions are uncapped.
- **The rules are pure** (`Helpers/Core/RoleMirrorRules`): `Diff` and one `Refusal` shared by
  `set`, `/config show` and every pass, so they can't disagree about what is manageable. A problem
  is logged once per guild and role per process, and shown on `/config show`.
- Both paths never throw to their caller; a failed role change is logged and retried next pass.

## The card and care

**Components V2** (root rules apply). Two verbs, `plyn:pet:{id}` and `plyn:feed:{id}`, offered only
while alive and not frozen. A press rewrites the card in place with her line. Feeding and petting
happen **only on the card** (the commands were removed); someone else's is reached with `/plynling
view user:`. `PlynlingCareService` is what the buttons call.

- **« Nourrir » is a select on the card** (one fewer round trip). Anyone may feed anyone's; a
  non-owner pays double (`PlynlingLife.FeedPrice`) from their own wallet in the same save. Each
  option's label shows the **owner's** stock of that food instead of the price when they have any
  (`PlynlingService.GetPantryAsync`, passed to `BuildCard` by every call site — the card is one
  message everyone sees). The pantry is served first (`economy/inventory.md`).
  **Four foods were garden produce** (`FoodInfo.ItemKey`: Carotte, Pomme, Miel, Œufs → `prod.*`):
  **off the menu since 9.1.0** (the owner's call: produce is for the market). They stay in `Foods`
  (append-only `PlynlingFood`); the select lists `MenuFoods` (`OnMenu`, the four mushrooms), and
  `FeedAsync` answers `OffMenu` before anything is taken. `NoStock` and « garde-manger seulement »
  are kept, unreachable. Meal score is `FoodInfo.Score` (1–5).
- **Feeding pays and feeds in one save**: `FeedAsync` loads the wallet through
  `PebbleService.GetOrCreateWalletAsync(its own context, …)`, not through a second context.
- **« Caresser »** is hidden while asleep (and the pet refused). It is **never greyed out for a
  cooldown** — the cooldown is per petter on a shared card. The cooldown is an in-memory
  `CooldownGate` keyed on (petter, Plynling), released when the pet is refused; the refusal shows
  the ready time via `CooldownGate.TryClaim`'s overload as `<t:…:R>`.
- **« 💞 En couple avec … »** comes from `PlynlingService.GetPartnerAsync` (living partner only,
  none on a dead card), loaded with the rest by `PlynlingModule.BuildCardAsync`, which every call site uses.
- **Everything that shows the card defers first** (the care buttons; `adopt`, `view`, `freeze`,
  `thaw` and the passion modal): each reads and saves before it knows what to show, and the card
  reads more, which on the Pi can outrun Discord's 3 s. A care button's refusal is an ephemeral
  follow-up and the card is redrawn through `ModifyOriginalResponseAsync`. A command defers
  publicly (the card is public), so its refusal deletes the deferred reply and follows up privately
  (`RefuseAsync`). Checks that need no database (an empty name, a cooldown in memory, staff rights)
  still refuse before deferring.

**Freezing has two owners.** A self-freeze (`FrozenByStaff = false`) follows rules that exist only
to stop people escaping death: hunger ≥ 50%, 14 days max, thawable early, 7-day cooldown after it
ends. A staff freeze has none of them and is lifted by staff only; the owner is DM'd whenever staff
freeze, thaw or rename theirs. `LastSelfThawAt` is written only when a *self*-freeze ends.

**`/plynling abandon` deletes the row** — never graveyard, never resurrectable. So it's a slash
command confirmed by typing the name (`PlynlingCardUi.NamesMatch`: ignores case, outer spaces and
runs of spaces, but not a missing space), never a button. The cost is shame: a public
`PlynlingAbandonLines` announcement, `AbandonHits` on `/shame` (*L'Indigne*), and a 30-minute
in-memory adoption cooldown (`PlynlingCooldowns`). Grief runs **before** the deletion (which takes
the relations with it); the shame point is recorded in its own `try` **after** — a failed write must
not undo the abandonment.

**Names are hostile input**: `PlynlingCardUi.SafeName` (`Format.Sanitize`) *and*
`AllowedMentions.None` on every message carrying one — the death announcement is public.

## `/plynling play`

**Quick, buttons only** (the owner's call, 8.10.0): six games drawn at random — cache-cache,
pierre-papier-ciseaux, le sac de cailloux, mémoire, le dernier caillou, la chasse au trésor. **No
modal and no timer**: plus ou moins left for `/arcade guess` because a typed guess per move dragged.
A new game keeps one click per move and a win rate near the others' (~45–60 % for a careful
player); section 66 of the checks simulates each one's odds. **Mémoire draws only from mushrooms
whose own emoji is loaded** (`PlynlingGameUi.LoadedMushrooms`): before Ready they are all 🍄, and
`PlynlingPlayService.Start` leaves it out. `PlynlingGame` is in memory only, never stored.
**A double click must not play blind**: the game's `Gate` only serialises clicks. Where a move
depends on what the card showed (the bag's pebble, the pile), the buttons carry `PlynlingGameState.Step`
and a stale one is ignored; Mémoire ignores a mushroom already found, a dug cell digs nothing.

**Secrets never leave the process.** The hidden rock, the throw, the gland and the pebbles live in
`PlynlingPlayService` (singleton, sessions by short id, 10-minute expiry), never in a custom-id
(readable from the client). Rules are pure in `Helpers/Plynling/PlynlingGames` with the `Random` passed in;
text in `Helpers/Plynling/PlynlingGameUi`; card `PlynlingPlayCards.BuildGame`. Each move runs under the
session's `Gate`, so exactly one move finishes the game, ends the session and pays through
`PlynlingService.FinishPlayAsync` (happiness, counts, cailloux in one save). The hourly limit is
claimed at **start**, so abandoning never rerolls. A restart ends games in progress.

## Visits — `Helpers/Plynling/Visits`, `PlynlingVisitCards`

**Played, not told** (since 8.2.0): one choice per owner, one message. **Everything about visits is in `plynling/visits.md`** — who starts one, the scene draw, the cards and buttons, the endings and their results. Read it before touching `/plynling visit`, `;pl visit`, `PlynlingVisitRunner` or `PlynlingVisitCards`.

### Passions

`Plynling.Passion` is one of 12 in `Helpers/Plynling/PlynlingPassions`, stored as an int (**append-only**),
rolled at adoption. **`TaughtPassion` is hostile free text** from `/plynling passion` (2–40 chars, no
links, 24 h cooldown; staff clear it with `/admin plynling passion-reset`), sanitised and sent with
pings off. `PlynlingPassions.Resolve` upgrades a typed text naming a catalog passion. **Visits no longer
use passions** (8.2.0 removed the conversations, the activities and the pair combos).

**A typed passion is quoted back, Tomodachi-style** — one that stayed free text
(`PlynlingPassions.Typed`, not recognised by the catalog) is the owner's own words. On the card,
`PlynlingPassions.PickLines` swaps in `PlynlingPetTypedLines` / `PlynlingFeedTypedLines` 15%
(`TypedLineChance`) of the time, with the passion as the **last** format argument (`{1}` for pet,
`{2}` for feed) — callers always pass it. The text never opens a sentence (lowercase), and never
follows « de » or « à » (« parler de les trains »).
`/plynling view` adds a thought bubble: `PlynlingPassions.Thought` returns `PlynlingThoughtTypedLines`
(or `PlynlingDreamTypedLines` asleep) 25% (`ThoughtChance`) of the time, never dead or frozen, and
only when no gift line fills the card.

## Relationships — `Helpers/Plynling/PlynlingBonds`

One `PlynlingRelation` per pair, **lower id first** (unique index); cascades with either Plynling,
survives a death. Hidden compatibility is **derived from the two ids**, never stored. `PlynlingBond`
is an int, **append-only**.

**Where a pair ends up is decided by compatibility, with wide scatter — not by how often it visits.**
`BaseSceneChance` (55%) sits a little above break-even (~51%, good scenes +12…17, bad −12…18);
`AffinityPull` draws affinity toward about +17 + 4 × compatibility (compatibility −20…+20, so
−63…+97). Over 100 visits bonds spread roughly 12% enemies / 18% rivals / 21% acquaintances / 19%
friends / 13% best friends / 16% couples; a boy and a girl are a couple within 60 visits 30% of the
time (median 51 visits at compatibility +10, 24 at +20). A refused confession costs
`HeartbreakLoss` (25), which leaves the pair friends or better. Changing the range
reshuffles every existing pair. A couple feels no pull and gets `LoversBonus` instead. `BondMargin`
(10) stops a pair on a band edge flipping (and being announced) every visit. **Retune by re-running
the simulation, never by feel.**

**Visits with choices keep that pace** (`VisitOdds`, simulated by `VisitSimulation` in the checks:
`dotnet run --project tests/ProjectSYNCS.Checks -- visit-sim`, and `-- visit-sweep` for other softness
values). The simulation first replays the old rules (11 / 18 / 21 / 19 / 14 / 17 %, 29 %, median 53 at +10
and 24 at +20: the figures above, within noise), then the new ones.
Random choices, pressing « 💌 » whenever it shows: 11 / 17 / 20 / 19 / 13 / 19 %, a boy and a girl a
couple within 60 visits 34 % of the time, median 45 at +10 (21 at +20). The best choices every time: 10 / 16 / 20 /
19 / 15 / 20 %, 37 %, median 39 at +10 and 20 at +20 (the floor: 0.7 × the old 53; random play's couples
within 8 points of the old rate). The knobs: `LeanSoftness` 1000, `MaxShiftPerChoice` 0.075, and
**`PlynlingBonds.ConfessionOfferChance` 0.35, the owner's choice** — « 💌 » shows on 35 % of an
eligible pair's days (hashed by pair and day, so a restarted visit cannot reroll it). 25 % kept the old
pace (median 45 best, 51 random); the owner raised it in 8.24.0 for more chances, accepting couples a
little faster. Offered every eligible day, an owner confessing at the first chance made couples twice as
fast (median 24 at +10) whatever the softness, and a longer `RefusalCooldown` barely helped (30 days
still gave 28).

The bond follows affinity (`BondFor`), except a couple: only a confession makes one, only a slide
below +40 undoes it. **Confessions are a boy and a girl only — the owner's explicit choice, keep
it** — and one living partner at a time (`InCoupleAsync` counts living partners only, or a widow
could never love again). `VisitAsync` takes a `Random` so scenes are checkable. **Grief** (best
friends and partner fall to 20%) runs on death, from the sweep, and on abandonment before the row
is deleted.

## Stats — `/plynling stats`

**Everything about the stats sheet, its counters (`PlynlingCounters`, append-only keys, never-saving
writers, `PendingCounters`), its ranks and the duel is in `plynling/stats.md`.** Read it before
touching a counter hook or the sheet. A new Plynling action that should show there needs its counter
beside its `EconomyLog` call, like its score.

## Badges and journal

`Helpers/Plynling/PlynlingBadges` is the catalog: tiered paliers and one-time moments, each with a
**stable key** — a rename orphans every earned copy. **Read `plynling/badges.md` before changing a
badge.** `PlynlingBadge` rows have a unique index on (Plynling, key), which is what really makes each
reward paid once. **`AwardAsync` and `AddMomentAsync` never save**: an action, its moments, its
badges and their cailloux land in the caller's one `SaveChanges`. Time-earned badges, the « est
devenu… » moments (dated by `PlynlingLife.StageStart`) and the death moment are written by the sweep.
A stage moment is written only within 2 days of the stage starting (`PlynlingTraits.JustGained`, the
window trait moments use): past that, a missing one was trimmed, and re-adding it as the oldest
entry would evict the next-oldest — another stage moment the next sweep re-adds, every hour.
`JournalKind` is an int (**append-only**); moments store kind + detail and are worded at display
(`PlynlingJournalUi`) so they follow gender. At most `JournalCap` (500), oldest dropped — counting
moments added earlier in the same save, and the new moment itself: a backdated one older than the
whole journal is dropped, not a newer memory. Both tables cascade: an abandoned Plynling takes its
journal with it; a dead one keeps it.

**Her nannying feeds the `nanny` member badge** (`PlynlingService`, `BadgeAwarder.Increment` after the
action's save, never for the owner's own care, see `xp.md`). A new care path that another member can
do must count there too.

## Gender

**Every Plynling line exists in both genders, enforced by the type.** Each pool in `BotResponses` is
a `GenderedLines(M, F)`; a call site must use `.For(p.Gender)`. A girl is *une Plynling*. Text not
about one specific Plynling (`/plynling help`, `/help`, README, command descriptions, person-level
refusals like `NoPlynling`) stays generic masculine. Short words go through `PlynlingGrammar.Agree`.
The `plynlingui` harness bans `il`, `-le`, `mort` in `F` and `elle`, `-la`, `morte` in `M` (whole
words, allow-list for *la mort*). `PetCooldown` has no gender (refused before the Plynling loads).

## The mascot — Ping-Qilin

A girl Amanite whose passion is naps, **one per guild**, an ordinary row owned by the bot's user id —
so view, pet, feed, list and journal need no special case. `Helpers/Plynling/PlynlingMascot` holds her data
and the owner id, **bound on Ready by `PlynlingMascotService`, never hardcoded** (dev and prod are
different applications). It creates her row in any guild lacking one (any bot-owned row counts) on
every Ready and on `JoinedGuild`.

- **She cannot die**: `Settle` hands her row to `Tend`, so it holds on every read. `Tend` tops a need
  up to 90% (happiness 80%, hygiene 100%) when it falls under 50% — not to full, so others' meals
  still matter — cures illness silently, and marks mornings played without rolling. A staff freeze is
  left alone. Grief or a refused confession fades on her next read.
- **She wears a daily outfit** (`Helpers/Plynling/MascotWardrobe`, 8.24.0): whole looks picked by
  the owner (thème, titre, accessories with styles, aura), never a per-slot mix. `Tend` dresses her in
  `For(morning)` on every read, writing only slots that differ. A function of the day: each
  Monday-to-Sunday week deals its Monday's season's pool as a deck seeded by the week, so each look
  shows once a week; a deck opening on Sunday's look swaps its first two, and a seasonal look on a day
  of the next season gives way to that season's. Every pool must hold at least 7 looks and each
  season exactly one (checks section 73, which also walks ten years of days and draws every look).
  The bot owns none of it (nothing checks ownership of a worn key); the cadre is left alone. A look
  changed or added: re-run section 73; an accessory needs its style written resolved.
- **Her badges pay nothing** (a reward would open a wallet for the bot and put cailloux from nowhere
  into `/admin dashboard`); her visits find no items, for the same reason.
- **SYNCS's care counts** (8.33.0, so she looks involved with her Plynling): every top-up `Tend` makes is
  an owner's meal, pet or bath — `Meals` / `Pets`, `meal.food.mushroom` (`PlynlingLife.TendFood`, nothing
  paid), `pet.owner`, `bath.free`, SYNCS as a carer, and `LastTendMealAt` / `LastTendPetAt` /
  `LastTendBathAt`. `Tend` stays pure: the counts ride `PendingCounters` and `PendingCarers`, flushed by
  `FlushMomentsAsync`. **Never `EconomyLog`** (`act.*` would show care from no member on `/admin dashboard`).
  So she climbs « Gourmande » and « Pot de colle ». No journal line per top-up (the reason `Visited` went):
  care reaches the journal only through badges. Her card's status text ends with
  `PlynlingCardUi.MascotCareLine` (last meal and pet; no component).
- **Unseen badges get one line in the bots channel**: `AwardAsync` marks her badges `PlynlingBadge.Unseen`
  unless the caller's reply shows them (`shown: true`: meal, pet, both sides of a visit — a new path that
  shows her badges passes it). The sweep's unit (`TakeUnseenMascotBadgesAsync`) clears the flags and saves
  before the post (`PlynlingAnnouncer.AnnounceMascotBadgesAsync`, `MascotBadgeLines`; dropped under silence,
  like a death). **A flag per badge, never a timestamp**: a stamp moved by a meal landing mid-pass repeated
  one badge and hid another (found in review). Rows from before 8.33.0 read false.
- **Her care before 8.33.0 was rebuilt once** (`RebuildMascotCareAsync`, from `PlynlingMascotService` on
  Ready — not with the score rebuild, which runs before her id is bound): `MascotCareHistory.Estimate` —
  her lived age over 28.8 h / 10.8 h / 36 h per meal / pet / bath, less members' meals and pets — then the
  badges it unlocks, each re-dated on badge and journal to when the count crossed it (`NthAt`, spread over
  her life), awarded as shown so none is posted. Guarded by `CareRebuilt` (column default false, so
  every row predating it reads false; only her row is ever read).
- **She goes visiting** (`MascotVisitService`): see `plynling/visits.md`, *Her outings*.
- **She speaks for her own Plynling**: `MascotPetLines` / `MascotFeedLines` replace the usual pools
  (no typed variant), `/plynling view` opens with `MascotViewLines`, « Laver » answers with
  `PlynlingText.MascotBath`. These are plain `string[]`, **not** `GenderedLines` (an M half would be
  dead text).
- **Visiting her skips the knock**: `/plynling visit user:@SYNCS` posts the visitor's options with no
  ping; once its owner picks, she reacts from her own traits (`VisitOdds.MascotReaction`: the reaction
  whose leans best match her axes, ties in file order) and the visit plays at once, a
  `MascotWelcomeLines` line above the ending. Both entry points open through `OpenVisitAsync` and play
  through `PlynlingVisitRunner` (claim, play, release on failure), so they cannot drift. Otherwise a bot
  host is refused.

## Art

- **Living = animated WebP; memorials and foods = PNG.** `PlynlingArt.Sprite` ends in `.webp`, the
  others `.png`; they share `Version` (7) but not the extension — don't tidy them into one. A client
  that can't animate shows frame 0, kept pixel-identical to the v2 still. Idle motion lives in
  `tools/plynling-art/motion.py`, and **nothing moves side to side** (the owner rejected every
  left-right motion) — keep motion vertical or in place.
- **`PlynlingArt.SpriteOf` is the one way to picture a living Plynling** (card, play card, journal,
  knock, announcements); it adds `_dirty` when hygiene < 33% and not frozen. `DirtyMoods` must match
  `DIRTY_STATES` in `export.py`. Visit endings stay clean (`VisitSprite` never takes it) — a
  decision. See `tools/plynling-art/README.md` for the mud and the fly.
- `StagedSpecies` must match `STAGED` in `export.py` (artcheck compares them). The adult filename has
  no stage segment. Every mushroom baby is hand-drawn (`<species>_baby` in `species.py`) — a derived
  shrink kept the adult's full-size cap.
- `PlynlingArt.Key` is exhaustive and **throws** on an unkeyed species (never default to one).
- **One species redrawn = new bare names for it only**: `PlynlingArt.Redrawn` (must match `REDRAWN` in
  `export.py`) gives its bare and visit files their own version (none since the v7 repass), instead of a `Version` bump
  renaming every species' files. How to export one: `tools/plynling-art/README.md`.
- **Dressed pictures are drawn at runtime** (8.9.0, several accessories make pre-rendering every
  combination impossible): `PlynlingPainter` composes the bare picture with `PlynlingLook` (accessories with their
  styles and sides, aura, marks) from layers in `ProjectSYNCS/Assets/Plynlings/` (`base`, `acc`, `aura`,
  `marks`; ImageSharp 3.1.12) and keeps a **bounded cache**. A draw that fails falls back to the bare
  link. **`Helpers/Core/CardSend.cs` is the single send path for a picture-carrying card**: any new send
  site of a card built through `SpriteOf` must use it. **After any art change re-export the layers**:
  `python tools/plynling-art/export.py layers`. Checks sections 62 and 64 check the layers, 70
  (`PaintChecks`) the painter and 71 (`AccessoryFitChecks`) the wearing rules. `MarksFaces` in
  `AccessoryArtChecks` is hardcoded to the faces that carry mood marks — update it with `export.py`.
  A new accessory, style or aura costs only its layers. The pre-rendered `_with_`/`_aura_` files were
  retired on 2026-11-25: posted messages from 8.5.0–8.8.x may show a broken image.
- **What the dressed picture shows**: the Plynling's `Outfit` — or the try-on's, which `CardHead`
  passes. Angry (a visit face) is never dressed. The aura shows only on the faces in
  `PlynlingArt.AuraMoods` — happy, content, sad, hungry, starving, sleeping, clean or dirty; frozen (the
  ice), sick (the sparkles go out when sick) and angry stay without it. An accessory key the catalogue
  doesn't know is dropped, the later ones moving up (`Outfit.Of`), a style that isn't one of its to the default
  (`AccessoryStyles.Resolve`), an unknown aura key to none. An adult in a hat is a taller picture (40 px
  canvas, the Plynling at 80 %). A new accessory or style needs its drawing and `export.py layers`
  before it ships (section 62 compares the bot's styles with the drawn ones). Since 8.16.1 visit
  endings and event cards show the dressed picture too (`DressedSprite`, `VisitSpriteOf`, on the
  visit canvas; clean, never `_dirty`). A `Version` bump means a full `python export.py`: it deletes the
  folder and writes the 319 bare, visit, memorial and food files at the new version (a redrawn
  species' own-version files go too); to redraw one species prefer `REDRAWN` (above), so the others
  keep their cached URLs.

## Families — dormant

`PlynlingFamily`, six sunflower species and their catalog rows exist, and `PlynlingCatalog` rolls
within a family, but `/plynling adopt` always rolls a mushroom and no sunflower art exists. The rest
is Tasks 3–5 of `docs/superpowers/plans/2026-09-24-plynling-gender-and-sunflowers.md`, deferred on
purpose. `PlynlingSpecies` is **append-only**; the family is `SpeciesInfo.Family`, not a column.
**Every line is family-neutral** — never name a cap, petals or spores.

## Score — `Helpers/Plynling/PlynlingScore`, `PlynlingService.Score.cs`

**A hidden score, the owner's call (8.12.0)**: everything a Plynling does or has done for it adds
points. It's never on the card, buys nothing, ranks Plynlings on `/leaderboard`'s **Plynlings** view (`xp.md`),
and **picks the tombstone**. It is separate from the RPG's `RpgXp`, which buys levels.

- **Every value is in `PlynlingScore`**: flat points per action, finer foods worth more (1/2/3/5), **no
  daily cap** (owner's call: a Morille still eaten at full hunger buys 3 points for 40 cailloux, accepted).
  Milestones too: a badge scores its own cailloux reward, growing up 10/20/40, a trait 5, a recovery 10, an
  RPG level 5, a bond 10–40 (rivals 10, enemies 15: a feud is a story), a good morning 3. **A refused
  confession, item finds, shop purchases, the gift, wearing a cosmetic and placing points score nothing.**
- **The one writer is `PlynlingScore.AddAsync`, which never saves**: it adds to `Plynling.Score`, today's
  `PlynlingScoreDay` bucket and the owner's `PlynlingOwnerScore`, riding the action's own save like
  `EconomyLog` (a refusal scores nothing). Each hook sits beside the action's `EconomyLog` call. A new
  Plynling action needs its hook there too.
- **Points go to the Plynling cared for, whoever does the caring**, so a friend's meal raises yours and
  counts toward **your** total, never the helper's. **The mascot never scores** (`AddAsync` skips her)
  and is never ranked.
- **The journal hook**: `AddMomentAsync` scores `PlynlingScore.ForMoment` (badge, growing up, trait,
  recovery), dated by the moment. Bond kinds return 0 there. `scored: false` for the staff cure, `/debug
  heal` and `/debug affinity add` (which also skips the bond's score, badge and `ScoredBonds` bit).
- **Bonds score once per pair and bond**: `ApplyBondChangeAsync` (visits and events alike) checks
  `PlynlingRelation.ScoredBonds`, one bit per `PlynlingBond` (append-only, so the bits are stable). Drifting
  across a band edge, or a couple making up, adds nothing the second time. A breakup scores nothing.
- **Events score at a run's end, owner-chosen only**: in `ApplyEventAsync`, a step that queued no follow-up
  scores 3, or 10 for a long story's ending. Decided alone scores nothing, so the sweep never scores.
- **Good mornings ride `Plynling.PendingScore`** (not mapped, beside `PendingMoments`): `PlayMorning`
  judges the 05:00 needs before anything changes them (`PlynlingScore.IsGoodMorning`), and
  `FlushMomentsAsync` writes them, so `Settle` stays pure. A list's in-memory settle saves nothing, and the
  real row replays the same morning once.
- **Person-level actions** (a collection completed or turned in, a cosmetic bought or crafted) go to the
  person's living Plynling through `AddToLivingAsync`, inside `EconomySave.RetryAsync`, which retries the
  row's `Version` conflict. With no living Plynling, they score nothing.
- **`UnitAsync` retries a unique-index race too** (`EconomySave.IsRace`): two units can both insert the
  day's first bucket.
- **The tombstone** is `PlynlingCatalog.MemorialTier(p)` = `max(score tier, TombstoneFloor)`. The
  thresholds (`MemorialScores`: 180 / 890 / 2 620 / 5 050, retuned for the tiered badges in 8.25.0) come
  from **checks section 68's calibration**: a simulated well-cared life reaches them on days 7 / 28 / 90 / 180,
  the old age rule's, and a neglected one on 25 / 165 / never. `-- score-sim` prints the days. **Retune by re-running it,
  never by feel**, and re-run it whenever a point value changes.
- **The rebuild** (`PlynlingScoreRebuild`, at startup before the bot connects, `architecture.md`) gave every
  row that predated the score its history once (`ScoreRebuilt`). `PlynlingScoreHistory.Rebuild` is pure.
  It is exact where the database kept facts: the counters, badges, `RpgXp`, age, journal traits, recoveries
  and bonds, finished event runs, and the owner's `CollectionDailyStat` on the days it lived. Baths, forage
  and good mornings were never recorded, so they are estimated at a well-cared day's rate times the care
  ratio (meals ÷ one a day, capped at 1). The calibration holds the rebuilt tombstone within one tier of
  the live one. **The dead got `TombstoneFloor`** = their old age tier: never a plainer grave (owner's
  call). No buckets were rebuilt: the 7/30-day windows start on release day.
- **Abandonment** deletes the score and buckets with the row; the owner's total keeps them.

## Graveyard

`/plynling graveyard` is Components V2 with two button rows and two verbs (`grave:sort:` newest /
longest life, `grave:page:`). Budget 24 of 40 (container, heading, five picture rows × 3, footer, two
rows of two). Changing the sort resets to page 0. It settles every living Plynling in the guild in
memory before listing (one that starved unseen is already in the ground), and writes nothing. Ties
break on id. Each grave's picture is its tombstone by score (*Score*); « Plus longue vie » still sorts
by age.

## `/plynling help`

Within 15 characters of the 6000 embed cap (5 985 since 8.12.0). Measure before adding; shorten or split rather than
let it throw. The main `/help` points to it in one line only.

## Data migrations and the production launch

- `AddPlynlingPassions` backfilled an innate passion from the id (`(Id * 5 + 1) % 12`). Deriving it
  at read time was rejected — a 13th passion would have changed every existing one.
- `PrepareProdLaunch` (scoped to the production guild) zeroed wallets, deleted its
  `EconomyDailyStats` (the beta's money) and copied Pwet from a test server as a newborn. Its
  timestamps are computed in C# inside `Up` — never generate a SQL script from it.
- `Helpers/PlynlingLaunch` once chose two people's *first* Plynling on production (a Coprin and a
  Girolle) and gave the second an id whose compatibility hashed to the maximum (+20). It was removed
  once both existed; the two rows are now ordinary ones.
- `SwapLaunchPairGenders` flips those two living Plynlings' genders (Coprin male → female, Girolle
  female → male), matching on current species and gender so it is a no-op on any row that is no
  longer the launch one. Nothing else stores a gender — compatibility comes from the ids, the art is
  not gendered, journal moments are worded at display.
