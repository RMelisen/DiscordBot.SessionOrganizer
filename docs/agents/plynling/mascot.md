# The mascot — Ping-Qilin

Part of `docs/agents/plynling.md`: read that first.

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
- **`/plynling visit` with nobody chosen goes to her**: Discord's phone app fills her in as « @SYNCS#1234 »
  (bots keep their number), then doesn't recognise it, so `user` stays optional (checks section 76).
- **Visiting her skips the knock**: `/plynling visit` posts the visitor's options with no
  ping; once its owner picks, she reacts from her own traits (`VisitOdds.MascotReaction`: the reaction
  whose leans best match her axes, ties in file order) and the visit plays at once, a
  `MascotWelcomeLines` line above the ending. Any other bot host is refused.
