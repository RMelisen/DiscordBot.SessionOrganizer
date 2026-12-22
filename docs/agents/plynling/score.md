# Score — `Helpers/Plynling/PlynlingScore`, `PlynlingService.Score.cs`

Part of `docs/agents/plynling.md`: read that first.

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
  `EconomyLog` (a refusal scores nothing). Each hook sits beside the action's `EconomyLog` call.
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
