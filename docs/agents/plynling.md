# Plynlings

The virtual pet. `/plynling` (`PlynlingModule`), the card's buttons in `PlynlingComponentHandler` and every
other screen's in a handler of its own (`Interactions/Components/Plynling…Handler.cs`), state rules in
`Helpers/Plynling/PlynlingLife`. Money, items and cosmetics are in `economy.md`; traits, stats, the
personality title, events, stress and modifiers in `plynling-events.md`. **Before writing any Plynling
line, read `docs/plynling-writing-style.md`.**

This file holds what every part shares: the commands, the computed state, the card, the journal. The rest is
split by topic under `docs/agents/plynling/`: read this file, then **only the topic file you are changing**.

| Topic | File |
|---|---|
| Visits: who starts one, the scene draw, the cards, the endings, her outings | `plynling/visits.md` |
| Relations: compatibility, affinity, couples, the odds and their simulation, grief | `plynling/relations.md` |
| Ping-Qilin, her mascot | `plynling/mascot.md` |
| Pictures: sprites, redraws, dressed pictures, memorials | `plynling/art.md` |
| The hidden score and the tombstones | `plynling/score.md` |
| The `/plynling stats` sheet, its counters, ranks and duel | `plynling/stats.md` |
| Badges | `plynling/badges.md` |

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
first in `BotService`'s message fan-out and off the gateway handler (`Start`: a card is slow to draw), and **a handled message goes no further** — no XP, no
passive cailloux, no chatter, like the slash command it stands for.
- **They run the slash command's own code**, never a copy: `PlynlingCareService.LookAsync` (the
  daily gift included), `EarningService`, `PlynlingVisitRunner.OpenAsync` (every visit check, the scene
  drawn and the first visit card). A behaviour change goes there, and both entry points follow.
- **A message cannot be answered privately**: a refusal is a reply that deletes itself after 15 s.
  Successes are the same public answers as the commands, as replies.
- **The first visit card does not ping** from `;pl visit @x` — the person's own message already did.
- **Her name stands for her tag** (`;pl syncs`, `;pl visit syncs`, `;visit syncs`, a hand-typed `@syncs`):
  `Shortcut.Her`, since the grammar is pure and doesn't know her id; the service puts in
  `Guild.CurrentUser`, so it is Ping-Qilin's card or a visit to her. Any other name stays the usage line.
- Only the commands that are routine and need no form: anything with a modal (`passion`,
  `abandon`) or several options stays a slash command. An unknown `;pl …` gets the usage line.
- Its own `CooldownGate` per (person, shortcut), 3 s, drops repeats silently.

## A new Plynling action

It runs as one unit (*Concurrency*), and beside its save go its `EconomyLog` line (`act.*`,
`economy/cailloux.md`), its points (`PlynlingScore.AddAsync`, `plynling/score.md`), its counter
(`PlynlingCounters`, `plynling/stats.md`) and its badges (`AwardAsync`). After the save: the `nanny` member
badge when someone else than the owner did it (`xp.md`), and `SyncMemberAsync` when it creates or ends a
living Plynling (*The Plynling role*).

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
  none on a dead card), loaded with the rest by `PlynlingCards.BuildCardAsync`, which every call site uses.
- **Everything that shows the card defers first** (the care buttons; `adopt`, `view`, `freeze`,
  `thaw` and the passion modal): each reads and saves before it knows what to show, and the card
  reads more, which on the Pi can outrun Discord's 3 s. A refusal goes through `RefuseAsync`, private even
  after a command's public defer. Checks that need no database (an empty name, a cooldown in memory, staff rights)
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

## Passions

`Plynling.Passion` is one of 12 in `Helpers/Plynling/PlynlingPassions`, stored as an int (**append-only**),
rolled at adoption (derived from the id, a thirteenth would change every existing one). **`TaughtPassion` is hostile free text** from `/plynling passion` (2–40 chars, no
links, 24 h cooldown; staff clear it with `/admin plynling passion-reset`), sanitised and sent with
pings off. `PlynlingPassions.Resolve` upgrades a typed text naming a catalog passion. Visits don't use passions.

**A typed passion is quoted back, Tomodachi-style** — one that stayed free text
(`PlynlingPassions.Typed`, not recognised by the catalog) is the owner's own words. On the card,
`PlynlingPassions.PickLines` swaps in `PlynlingPetTypedLines` / `PlynlingFeedTypedLines` 15%
(`TypedLineChance`) of the time, with the passion as the **last** format argument (`{1}` for pet,
`{2}` for feed) — callers always pass it. The text never opens a sentence (lowercase), and never
follows « de » or « à » (« parler de les trains »).
`/plynling view` adds a thought bubble: `PlynlingPassions.Thought` returns `PlynlingThoughtTypedLines`
(or `PlynlingDreamTypedLines` asleep) 25% (`ThoughtChance`) of the time, never dead or frozen, and
only when no gift line fills the card.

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
action's save, never for the owner's own care, see `xp.md`).

## Gender

**Every Plynling line exists in both genders, enforced by the type.** Each pool in `BotResponses` is
a `GenderedLines(M, F)`; a call site must use `.For(p.Gender)`. A girl is *une Plynling*. Text not
about one specific Plynling (`/plynling help`, `/help`, README, command descriptions, person-level
refusals like `NoPlynling`) stays generic masculine. Short words go through `PlynlingGrammar.Agree`.
The `plynlingui` harness bans `il`, `-le`, `mort` in `F` and `elle`, `-la`, `morte` in `M` (whole
words, allow-list for *la mort*). `PetCooldown` has no gender (refused before the Plynling loads). Only the
row stores a gender: compatibility comes from the ids, the art isn't gendered, journal moments are worded at
display. The owner picks it with `/plynling adopt gender:`, required so that nobody names one without knowing it;
it never changes afterwards.

## Families — dormant

`PlynlingFamily`, six sunflower species and their catalog rows exist, and `PlynlingCatalog` rolls
within a family, but `/plynling adopt` always rolls a mushroom and no sunflower art exists. The rest
is Tasks 3–5 of `docs/superpowers/plans/2026-09-24-plynling-gender-and-sunflowers.md`, deferred on
purpose. `PlynlingSpecies` is **append-only**; the family is `SpeciesInfo.Family`, not a column.
**Every line is family-neutral** — never name a cap, petals or spores.

## Graveyard

`/plynling graveyard` is Components V2 with two button rows and two verbs (`grave:sort:` newest /
longest life, `grave:page:`). Budget 24 of 40 (container, heading, five picture rows × 3, footer, two
rows of two). Changing the sort resets to page 0. It settles every living Plynling in the guild in
memory before listing (one that starved unseen is already in the ground), and writes nothing. Ties
break on id. Each grave's picture is its tombstone by score (`plynling/score.md`); « Plus longue vie » still sorts
by age.

## `/plynling help`

Within 15 characters of the 6000 embed cap (5 985 since 8.12.0). Measure before adding; shorten or split rather than
let it throw. The main `/help` points to it in one line only.
