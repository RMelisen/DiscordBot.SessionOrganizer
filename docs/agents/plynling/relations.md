# Relationships — `Helpers/Plynling/PlynlingBonds`

Part of `docs/agents/plynling.md`: read that first.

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
and 24 at +20: the figures above, within noise), then the new ones. Random choices, pressing « 💌 » whenever it shows: 11 / 17 / 20 / 19 / 13 / 19 %, a boy and a girl a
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
