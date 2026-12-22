# Arcade — `/arcade` games for cailloux

`ArcadeModule` (`[Group("arcade")]`, guild-only) holds the commands, `ArcadeComponentHandler` the
buttons and forms; both derive from `ArcadeModuleBase` (the table, the runners, the wallets,
`CanPayAsync`). `ArcadeCards` (duel, heist) and `PartyCards` (the other games) are the static card
builders. The rules are pure, in `Helpers/Arcade`: odds, payouts and her two AIs are checkable without
a gateway.

## Where things live

- **`ArcadeTables`** (singleton) is the only state: the games running now, in memory, behind one
  lock it owns. A restart drops them; their buttons then answer « cette partie n'existe plus ».
- **`ArcadeRunner`** (singleton) runs duels and heists past the click that started them, and gives
  every game its timers, card redraws, pings and settlement (in a scope of its own, like every
  singleton). **`PartyRunner`** runs the other games through it.
- **`ArcadeService`** (transient) is the money.

## One shape for every game

A new game follows it too:

- **State** is a class in `Services/Arcade/ArcadeGames.cs`, deriving from the closest of `ArcadeGame`,
  `LobbyGame` (people join until it starts), `WaitingGame` (it closes when nobody plays) and
  `TwoPlayerGame` (a challenge to accept). Read and change it only inside `ArcadeTables.With`, so a
  check and the change that follows are one step (« have both picked? », the crew cap).
- **Opening**: `ArcadeTables.Open(game, conflict)`, then `ArcadeModule.DealAsync`, which posts the card
  and starts the timer, or takes the game off the table when the card can't be posted. One game of a
  kind per server, unless `conflict` says what stands in the way instead (one blackjack hand per
  person, one board per person except against her).
- **A move** goes through `ArcadeComponentHandler.PlayAsync`: the change, the card redrawn and the end
  of a game that is `Over` are one step, so of two clicks each sees what the other did. Ending it
  writes the database, so that click defers first.
- **Endings are claimed** with `ArcadeTables.End(id)`: the timer and the click that race to finish a
  game both call it, and only the one that gets `true` settles. Never settle without that claim.
- **Timers and narration** run through `ArcadeRunner.Run` (off the click, failures logged), an idle
  game through `ArcadeRunner.Watch`; redraws through `RedrawAsync` and `EditAsync` (a failed edit skips
  the frame); pings through `PostAsync` (a new message, users only — an edit never notifies).
- **Every repeated button carries its value in its id** (`race:bet:{id}:{runner}:{stake}`,
  `c4:drop:{id}:{col}`, `ttt:play:{id}:{cell}`, `quote:guess:{id}:{user}`).
- **Every settled win feeds the `arcade` member badge** (`BadgeAwarder.Increment`, see `xp.md`), from
  the two runners; hitting Quokka awards `quokka`. A new game adds its own call, after its settlement,
  for a human winner only (she never earns one), or its wins silently stop counting.
- **Asked in chat** (« syncs je te défie au morpion », « lance un qui a dit ça », personality,
  `personality/requests.md`): her offer's button `chatreq:arcade:{offer}` is handled in
  `ArcadeModule.Chat.cs` and runs the commands' own code (`StartDuelAsync`, `StartBoardAsync`,
  `StartQuoteAsync`), so a game started there obeys every rule here. A new game reachable from chat
  gets a `ChallengeGame` value (appended) and a case there.

## Money: settle once, at the end

**Nothing is held in escrow.** A balance is checked when someone joins (so nobody joins with
nothing), and **`ArcadeService.SettleAsync`** re-reads every wallet at the end, drops whoever can no
longer cover the stake, applies every move and logs it, in one `SaveChanges`. So a restart mid-game
moves no cailloux, and there's nothing to refund. **Every arcade game settles through it** — don't
write a second path. The stake is each player's own, 0 for whoever risks nothing. `ArcadeRunner` words
the two usual cases: `SettleBetweenAsync` for a game between two (the loser's stake less the referee's
share; against her only the human's wallet moves), `RewardAsync` for a prize that cost nothing to try.

The log records **net** flows: `earn.arcade` sums the positive nets, `spend.arcade` the negative
ones, so a duel winner doesn't show as spending and earning their own stake. Both keys are stored —
append-only — and shared by every game, so the dashboard gains one row each, not one per game.

**The one exception is the lottery**, which isn't a game that ends: a ticket must stay bought for
days, so it is debited at purchase. See below.

## Lottery

`/arcade lottery [tickets]` (`ArcadeModule.Lottery.cs`, `LotteryService`, rules in
`Helpers/Arcade/Lottery`, drawn by `LotteryDrawService`). 20 cailloux a ticket, up to 500 per
purchase, no limit in total; debited at once (`spend.lottery`) into one `LotteryEntry` per (guild,
draw day, member). Rows are keyed by the draw's Sunday (`Lottery.DrawDay`, the Paris yyyymmdd whose
21:00 is the next draw after now), so a ticket bought on Sunday after 21:00 goes to the next week.
**She holds one free ticket**, the last of `total + 1`, and it adds 20 to the pot (`Lottery.Pot`, the
owner's call: otherwise a lone player could never come out ahead). The winner takes 75 %
(`earn.lottery`), the rest is burned; if her ticket wins, nothing is paid and the whole pot is
burned. Not through `SettleAsync` (it holds nothing and logs arcade keys), and never counted toward
« Mécène » (it would reward gambling). The draw is one save with a unique `LotteryDraw` row per
(guild, day), so a second pass or a race is a no-op. **A buy and a draw each run in one transaction**,
which SQLite opens IMMEDIATE (the write lock at BEGIN), so they never interleave: without it a
ticket bought at 20:59:59 could save between the draw's read and its save, paid for and never
drawn. A buy that finds its week already drawn goes to the next one (`OpenDayAsync`); don't take
the transactions out. `LotteryDrawService` (1 min) announces it in
the bots channel (`BotsChannel.ResolveAsync`): the winner pinged alone (`LotteryWinLines`), or her
gloating (`LotteryGloatLines`), both rotated weekly with `DailyRotation`; it ignores silence mode,
like a giveaway draw. A week nobody played draws nothing and says nothing. Unlike the other games
the command defers: buying writes the database before it can answer.

## Duel

- The challenge pings the opponent only (`AllowedMentions` narrowed to them). Accepting pings the
  challenger back.
- **Every step reposts the card at the bottom of the channel** (`ArcadeRunner.ShowDuelAsync`:
  send the new card, then delete the old one) — accepted, refused, each move played, a tie, the
  result, an expiry. A duel lasts minutes and the chat keeps moving, so an edit in place got buried.
  `DuelGame.CardGate` serialises the reposts (two quick picks must not delete the newer card), and
  `ArcadeGame.Line` keeps her line so a repost says the same thing. The card shows who has played
  this round, never what. Every other game edits its card in place. 10 minutes to accept, then 5 to
  pick, as on the boards; after that it's called off (nobody pays).
- Moves are picked from an **ephemeral** row; the round rides in the custom-id
  (`duel:rps:{id}:{round}:{move}`) so a row from a tied round can't count twice.
- A tie replays up to `Duel.MaxRounds` rounds, then it's a draw. The winner gets the stake minus
  `Duel.Commission` (rounded up), which vanishes: a small sink.
- **Against her**: no accept step, and **she always wins** — `Duel.CounterTo` your move, picked
  after yours. **Her lines never admit it** (`DuelHerWinLines`: innocent, smug, « quelle
  coïncidence »). That's the owner's call; don't make her confess or lose. Many people can duel her
  at once (she isn't counted as « already in a duel »).
- **Challenging the owner** adds `DuelOwnerWarningLines` to the card: she teases the challenger that
  she could cheat for Papa. **Talk only — that game is fair.**
- Other bots and yourself are refused.

## Heist

- One per guild at a time, then a **6-hour** cooldown (`Heist.Cooldown`, in memory: a restart lifts
  it early, accepted). The lobby lasts **25 minutes** or until the organizer's « Lancer le casse »;
  `HeistGame.Launched`, set under the lock, lets exactly one of the timer and the button run it.
- **Expected value is constant**: success chance `min(0.75, 0.20 + 0.10·n)`, payout
  `0.9 × stake / chance`, so every crew size returns 90 % of the stake on average — size changes
  the variance, never the value. Keep that property if the numbers change.
- Three narration beats edited onto the card (`BeatPause` apart — well clear of the edit rate
  limit), then the result, and a **reply pinging the crew** (they may have waited 25 minutes). On a
  failure she blames one random payer.

## The other games — `PartyRunner`, `PartyCards`

- **Race**: runners are living Plynlings (awake, not frozen, no death warning), strength = Courage +
  up to 4 for happiness; each step adds a d8 plus `Race.StrengthWeight` × strength, tuned so the
  favourite wins about half the time in a field of four. Bets close when the race starts
  (`RaceGame.Started`, set under the lock). Pari-mutuel minus 10 %; the winner's owner gets 15 even
  without a bet — never her (Ping-Qilin can run). **No Plynling state changes**.
- **Crash**: `P(crash ≥ m) = 0.9 / m`, capped at ×20, so every cash-out target returns ~0.9 on
  average. A cash-out uses the multiplier at the click's instant, not the last frame shown.
- **Blackjack** is fair (endless shoe, stands on all 17s, natural 3:2, double on two cards, auto-stand
  after 5 idle minutes).
- **Bomb**: only the holder's « Passer » works; the fuse is hidden (20–60 s). Fixed 20 stake.
- **Quote**: only channels `@everyone` can see, not NSFW, not voice text chats or threads, not
  excluded (`XpTracker.IsChannelExcludedAsync`); messages over a week old, 20–300 characters, no
  links, by someone still a member. Decoys come from the same stretch of history. The author can't
  play. Quoted inside an embed, so mentions in it are inert.
- **Temperature** refuses at the start when `PiHardware` can't read the CPU (on dev), cancels at the
  end when it can't or with fewer than two players.
- **Guess** (plus ou moins, from `/plynling play` in 8.10.0): 1–100, **six** tries, the modal
  `GuessModal` per guess (`num:try` → `num:m`). Halving finds 63 numbers in 100, so a win pays
  `NumberGuess.Payout` ×1.4 (~88 % back for a perfect player); keep that under 0.9 if the numbers
  change (the checks hold it). Stake 0–500, 0 allowed; **only a win that gains cailloux feeds the
  badge** (`NumberGuess.CountsForBadge`: a free game, or a stake of 1–2 that ×1.4 rounds back,
  could be farmed). Five idle minutes lose; opening the modal counts as activity (`WaitingGame.Touch`).
- **Boards**: morpion against her is a full minimax (she never loses); Puissance 4 is a depth-4
  negamax, beatable. One Puissance 4 game in five against her, she drops two pieces once (after
  move 6) with a `BoardCheatLines` line that denies it — the owner's call, like the duel. Stakes
  against her move only the human's wallet. Accepting pings the challenger, in a reply to the card. Five
  idle minutes on your turn loses.
- **Quokka** (`QuokkaRaidService`): 0–4 slots a day, one per distinct hour between 12:00 and 23:00
  Paris, computed from the date (`QuokkaRaid.SlotsFor`, nothing stored, restart-safe). A slot only
  fires on a server with the `quokka` feature on (home by default, `/config feature`) where a human
  spoke in a counted channel in the last 30 minutes (BotService feeds one clock per server). Posts in
  that server's bots channel (`BotsChannel.ResolveAsync`). **Quokka is a name**: « Quokka »,
  never « le quokka ». `/debug quokka` spawns one now.
