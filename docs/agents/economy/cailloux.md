# Economy — cailloux: earning, /work, /daily, the dashboard

Part of the economy subsystem: read `docs/agents/economy.md` (the index and the rules that
apply to all of it) first.

## Cailloux (pebbles)

**`PebbleService.GetOrCreateWalletAsync(context, …)` never saves and looks in `Local` first.** A
wallet created earlier in the same unit of work isn't in the database yet; creating a second breaks
the unique index at save time (a first-time feeder whose meal also earned a badge hit this).
`PebbleService.AdjustAsync` (admin) clamps at 0.

**Passive cailloux are granted from `XpTracker.GrantAsync`, never detected separately.** Every XP
grant pays `PebbleEconomy.PassivePerGrant`, capped per day at 30% of three average `/work` shifts —
so the cap inherits every XP defence (cooldowns, excluded channels, voice eligibility) and can never
pay for something XP refused. Own `try`, so it can't swallow the level-up card. **Plynling actions
grant no XP** — the link runs one way, or money and levels would feed each other.

**The passive cap lives on the wallet row** (`PassiveDay` + `PassiveToday`), not in a daily-bucket
table: nothing ranks cailloux by date, so a buckets table would have no reader.

**Only the jar counts (`Helpers/Economy/Patronage`) for the « Mécène » badge and `/leaderboard`'s
« Mécènes » view** (see `xp.md`; owner's call, 7.73.0: a patron gives to everyone, not to
themselves). `JarService` is `Patronage.AddAsync`'s only caller, beside its `spend.jar` line; like
`EconomyLog` it never saves and looks in `Local` first, and writes `CaillouxSpent` on `MemberXp` and
today's `MemberDailyStat` (the totals + buckets pair behind `/leaderboard`). **A new sink gets no
`Patronage` call** unless the owner says so. Before 7.73.0 every sink that leaves the economy
counted (shop, packs, meals, medicine, cosmetics, crafting, the `/pay` tax, bribes, dedications);
what they added stays in the totals, by the owner's choice. A jar gift creates a `MemberXp` row for
someone with no XP: `XpService.GetRankAsync` calls 0 XP unranked, and the activity readers (`/report`, « ça faisait
longtemps ») filter on XP, reactions and voice, never on `CaillouxSpent`.

**`/pay member amount`** (`PebbleService.PayAsync`, top-level in `EconomyModule`): 10 to 2 000; a 10 %
tax rounded up (`PebbleEconomy.PayTax`) is added on top, paid by the sender and burned, so the
recipient gets exactly what was typed. **Cap: 2 000 sent per sender per Paris day**, on the wallet
(`PayDay` + `PaidToday`, like the passive cap, `PebbleEconomy.PayRoom`) so the check and the transfer
save together under `Balance`'s token; it blunts funnelling from alt accounts. Checks run TooSmall →
OverCap → TooPoor. Self and bots are refused before the service runs. Logged as `spend.tax`; the
amount moved is not an economy flow and logs nothing.

**Asked in chat** (« syncs donne 50 cailloux à @Luca », « syncs mon daily »; personality,
`personality/requests.md`): the daily is claimed at once through the same `ClaimDailyAsync` and
`EconomyModule.DailyReply`; a payment is offered with its tax and total, and its button
(`chatreq:pay:*`, `ChatRequestComponentHandler`) runs `PayAsync` and posts `EconomyModule.PayReply`.
Both replies are the commands' own, so a change to them shows in chat too. Neither can be undone.

**`/bribe favourite` and `/bribe shame category`** (`BribeService`, `BribeModule`): one price for both,
`Bribes.Price`: 100, doubled by every bribe the same person paid this Paris ISO week
(`CosmeticCatalog.WeekKey`; `BribeWeek` + `BribesThisWeek` on the wallet, like `PayDay`). Logged
`spend.bribe` (not « Mécène »). The chouchou lasts 24 h (`PebbleWallet.ChouchouUntil`,
extended from its end when bought again); Papa and Tata are refused before any price. **`ChouchouBook`**
(singleton) caches who is chouchou for `ChatterService` and `ReactionService`, which must never read
the database per message: it loads every `ChouchouUntil` once, lazily, and `BribeService` calls `Set`
after each purchase; a failed load answers « no » and retries on the next message. Erasing a shame hit
is `ShameService.ForgiveOneAsync` (see `shame.md`), run with `ExecuteUpdate` inside the bribe's
transaction, so each bribe is `BeginTransaction` … `SaveChanges` … `Commit` inside `EconomySave`.

**`/shoutout bid amount` and `/shoutout status`** (`ShoutoutService`, `ShoutoutModule`, only where the
`morning` feature is on — `ShoutoutModule.NoHello` refuses elsewhere): an auction for a dedication in the morning hello. `Shoutouts.OpenDay`:
before 20:00 Paris a bid is for tomorrow, from 20:00 for the day after. Opening 50, each raise +10,
so no ties. One `ShoutoutBid` row per (guild, day), overwritten by each new leader; `Amount` is a
concurrency token, so two racing bids re-check. **The bid is held, not spent**: debited at once (the
difference when raising your own lead), the outbid leader refunded in the same save, nothing logged.
It is logged `spend.shoutout` only when the dedication is posted
(`MarkShownAsync`, called by `MorningGreetingService`; see `personality/ambient.md`). A day's
winner is posted on that day; a dedication carried over a missed hello waits for a morning nobody
won (`NextDueAsync`). `BidResult.Cost` is what the bid takes, so a refusal names the difference when
raising your own lead.

**`/jar give amount` and `/jar status`** (`JarService`, `JarModule`, rules in `Helpers/Economy/Jar`):
one `CaillouxJar` row per guild. Goals rise, `Jar.GoalFor(level)` = 1 500 + 500 per goal reached,
capped at 5 000; the overflow carries over, so one gift can reach several. A gift is one
`EconomySave` unit (wallet, jar, the giver's all-time `JarGift` total, `spend.jar`, `Patronage`);
`Filled` is a concurrency token, so racing gifts land one on top of the other. **A gift only fills
the jar; the rewards are carried out after it**: a reached goal leaves `Level > RewardsDone`, and
`JarModule` calls `ResolveNextRewardAsync` in a loop, one reward per save with `RewardsDone++`
(also a token, so two resolvers can't run one reward twice). A failure leaves the rest pending for
the next gift, never lost. The rotation (`Jar.RewardFor`, by goal index, modulo the enum's size):
double `/daily`, feast, giveaway. `JarReward` is never stored, so the rotation can change; the quiz
day it once held was dropped (owner's call, 7.73.0). Double `/daily` applies **from tomorrow**
(today's `/daily` may be claimed) as a day range on the jar (`DoubleDaily*`); a second unlock while
one is pending adds the day after (`Jar.Extend`). `PebbleService.ClaimDailyAsync` doubles the
rolled amount (`DailyResult.Doubled`). The feast feeds every living, unfrozen Plynling a truffle,
free and unlogged. The giveaway is a `Giveaway` row organised by the bot, with `PebblePrize` 150 for
3 winners, paid in the draw's save (`earn.giveaway`, see `scheduling.md`). Each unlock is a line in
the bots channel (`BotsChannel.ResolveAsync`, else where `/jar give` was used), followed there by the
giveaway's card; mentions off, and it ignores silence mode: a gift set it off.

## The `/work` grace

A `/work` (or `;work`) asked for within `PebbleEconomy.WorkGrace` (5 minutes) of the cooldown's end
is paid anyway, once per Paris day per person, opening on a `WorkGraceLines` pout above the usual
shift line. **`PebbleEconomy.WorkGraceApplies` is the one rule.** The day is stored on the wallet
(`WorkGraceDay`, Paris `yyyymmdd`) and stamped in the same save as the pay, under `Balance`'s
concurrency token, so two early `/work` at once grace once and a restart hands out no second one.
`LastWorkAt` becomes the graced time: the next cooldown counts from there, so the grace pays no
extra shift, it only moves the clock a few minutes earlier. Outside the window, or with today's grace
spent, the refusal is the plain one. The checks pin the rule (section 40).

## The `/work` DM reminder

Switched on and off with `/balance`'s button (`bal:remind:on` / `bal:remind:off`,
`EconomyComponentHandler`; the card is ephemeral, so the clicker is its owner). Stored on the wallet:
`WorkReminder` and `WorkRemindedAt`. **`PebbleEconomy.WorkReminderDue` is the one rule**: the
cooldown has ended and no DM went out since `LastWorkAt`, so each shift gets one DM, from `/work` or
`;work` alike. **Switching on stamps `WorkRemindedAt` only when `/work` is already available**
(`ReminderStampOnEnable`): a cooldown that ended before opting in never DMs, while switching on
mid-shift still gets this shift's. `WorkReminderService` (own 2-minute loop) filters the flag in SQL
and the dates in memory, then claims each wallet (`ClaimWorkReminderAsync`, re-checks and stamps,
through `EconomySave` since `Balance` is a token) before the DM, so a crash costs the DM, never a
second one. **Both stamps read the clock at the save, never earlier**: a `/work` running meanwhile
records the time it *started*, and an older stamp landing after it would hide that shift's DM. A closed DM is dropped, with no channel fallback; silence mode doesn't mute it (the
member asked). The paid `/work` footer hints at `/balance` while the reminder is off. The checks pin
the rule (section 40).

**The DM's « Travailler » button** (`work:dm:<guildId>`, `EconomyComponentHandler`; a DM has no
guild, so the id carries it) runs the same `PebbleService.WorkAsync` + `EconomyModule.WorkReply` as
`/work` and `;work`, after checking the clicker is still a member. A paid shift is **also posted in
the Plynling channel** (`ResolveGameChannelAsync`, where deaths go; no fallback), the clicker as a silent pill, so a shift done from a DM
stays as visible as one done there; the DM then shows the result and a link button to that post (a
button cannot move anyone to a channel by itself). A failed post costs the post, never the pay. A
refusal (already worked elsewhere) stays private. Either way the buttons are removed.

**« Travailler et fouiller »** (`work:dmforage:<guildId>`, same handler) does that shift, then
`PlynlingService.ForageAsync` + `PlynlingModule.ForageReply` with no place (a placeless forage, as
`/plynling forage` without `place:`). **Each half stands alone**: a refused forage (no Plynling, dead,
too soon) never costs the shift, nor the reverse. What went through is posted together in the
Plynling channel and appended to the DM; the refusals come back in one private follow-up. **The button
is only on the DM of a member with a living Plynling** (`HasLivingAsync`, read before the claim so a
failed read retries next pass); one who loses it before clicking gets the forage refusal, the shift
still paid.

## The `/daily` DM reminder

`/balance`'s second button (`bal:daily:on` / `bal:daily:off`, same handler), so the card carries two
buttons whose labels name their command. Stored on the wallet: `DailyReminder` and
`DailyRemindedDay` (Paris yyyymmdd of the last DM). **`DailyStreak.ReminderDue` is the one rule**:
today unclaimed, no DM today, and the server's morning hello has passed
(`MorningGreetingService.GreetedToday`, which also counts a hello skipped by silence mode or a
missing channel, since the day is claimed) **or** it is `ReminderFallback` (10:30 Paris, after the
hello's window) on a server without one. So the DM follows the hello by one loop pass at most.
**Switching on stamps today only when today's DM would already be due** (`ReminderStampOnEnable`):
the member is on `/balance` right then, so a DM would be noise; switching on before the hello still
gets this morning's. `DailyReminderService` (own 2-minute loop) filters the flag in SQL and the days
in memory, skips anyone no longer on the server, then claims each wallet
(`ClaimDailyReminderAsync`, re-checks, stamps, through `EconomySave`) before the DM: a crash costs
the DM, never a second one. The DM is a `DailyReadyLines` line, then « Série en cours : N jours »
when a claim today would carry the streak on (`StreakAtStake`, excused days not read), and
« Réclamer » (`daily:dm:<guildId>`): the same claim as `/daily`, posted in the Plynling channel like
« Travailler », the DM becoming the result with a link; a refusal is private. A closed DM is
dropped; silence mode doesn't mute it. The claimed `/daily` reply ends on a `/balance` hint while
the reminder is off. The checks pin the rule (section 44).

## `/daily` — the streak

Once per **Paris calendar day**, a claim pays cailloux and sometimes an item, both growing with the
streak of consecutive days; a missed day sends it back to 1. The numbers are all in
`Helpers/Economy/DailyStreak` (pure, pinned by the checks, section 44): base `10 + 5 per day`, a
spread of ±5 / ±10 / ±15 as the streak grows, clamped to 5–100; an item chance of 10 % rising by 2 %
a day to 60 %. **Only the chance grows, never the rarity**: the find is `ItemCatalog.DrawForage`
unchanged.

- **Days are compared as dates** (`AppTime.FromDayKey`), never as « 24 h ago »: on the 25-hour day
  23:30 minus 24 h is still the same day, and a claim then would break the streak.
- **A day she was offline is excused** (`DailyStreak.ExcusedDays`): 3 h or more of downtime that
  Paris day, overlapping records merged so time counts once. A gap made only of excused days
  continues the streak (+1); one unexcused day still resets it. Downtime is every `UptimeEvent`
  plus every `CleanStop` (updates, the add-on stopped — recorded by `PiHealthService` on the next
  start, in their own table so `/health` and the report don't count them as incidents). Read only
  when there is a gap, dates compared in memory.
- **The state is on the wallet** (`DailyDay`, `DailyStreak`, `DailyBest`) and the claim runs through
  `EconomySave` (`PebbleService.ClaimDailyAsync`): `Balance`'s token makes a double claim lose the
  race and be refused on retry, and the cailloux, the streak and the find land in one save
  (`InventoryService.GrantAsync` logs `item.found` and pays a completed set into the same wallet).
  The roll happens inside the work, so a retry rolls again.
- **`DailyBest` is the badge's counter** (« Assiduité », see `xp.md`): the best streak, never the
  current one, so a reset takes no tier away.
- Cailloux log under `earn.daily` (« /daily »).
- The reply is built once, `EconomyModule.DailyReply`, and shared with `;daily`: public, one of her
  lines on top (`DailyLines`: said on any day, so none assumes a streak or a reset; Papa, Tata and a
  chouchou get their twins through `BotResponses.DailyPool`), then two lines,
  « trouvé : » before the item because items carry no grammatical gender. A refusal is private.
  It's a command answer, so silence mode doesn't apply. Its morning DM reminder is opt-in, from
  `/balance` (above).

## `/admin dashboard` — `EconomyDailyStat`

One row per (guild, Paris day, metric), `Day` an int `yyyymmdd` so windows filter in SQL.
**`Helpers/Economy/EconomyLog.AddAsync` finds or creates the row (`Local` first) and never saves** — the
action's own `SaveChanges` carries it, so a refused action records nothing and a recorded one can't
be lost.

- **A new source or sink of cailloux, or a new Plynling action, needs its own `EconomyLog` call and
  metric key. Metric keys are stored — append-only.**
- A pop quiz win pays under `earn.quiz` (« quiz »), inside `QuizService.RecordWinAsync`'s
  transaction (see `quiz.md`), and so does the weekly crown's purse (`QuizService.PayCrownAsync`):
  same source, no new metric key. Quiz wins grant no XP.
- Plynling events pay through `GiveCailloux` under `earn.event` (« événements » on the dashboard), and
  their `GiveItem` finds count as `item.found` like every other find.
- Admin adjustments record what actually moved (after the clamp), not what was asked.
- `/arcade` games log net flows under `earn.arcade` / `spend.arcade` (« arcade »), through
  `ArcadeService.SettleAsync` only — see `arcade.md`.
- The `/pay` tax logs under `spend.tax` (« taxe »), collection packs under `spend.pack` (« sachets »), bribes under `spend.bribe`
  (« pots-de-vin »), posted dedications under `spend.shoutout` (« dédicaces »);
  a pack's finds count as `item.found`, its completed sets as `item.set` + `earn.collection`.
- The jar logs under `spend.jar` (« bocal »), lottery tickets under `spend.lottery` and the
  lottery's payout under `earn.lottery` (both « loterie »), a giveaway's cailloux under
  `earn.giveaway` (« giveaways »).
- No totals row: the stored balances already are the totals (`/admin stats` reads those). Nothing
  was backfilled.
- Window buttons `dash:win:{Week|Month|All}` in `AdminComponentHandler`, which re-checks `IsStaff`.
  « Tout » has no trend; its sparkline sums days into at most 30 buckets to stay on one line.
