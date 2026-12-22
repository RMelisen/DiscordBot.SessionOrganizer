# Economy — cailloux, inventory, items, cosmetics, dashboard

`/work`, `/daily`, `/balance`, `/pay` (`EconomyModule`), `/inventory` (`InventoryModule`, its own group —
belongings outlive the creature). `/plynling forage` stays under `/plynling` (it's something the Plynling
*does*); only its find lands in the inventory.

**What a member earns alone (a shift, the daily, a forage) is `EarningService`**: done and put into words
there, for the slash command, the typed shortcut (`;work`, `;daily`, `;forage`: `plynling.md`, *Typed
shortcuts*), a reminder DM's button and an ask in chat, so a change shows in all of them.

This file holds what applies to the whole subsystem. The rest is split by topic under
`docs/agents/economy/`: read this file, then **only the topic file you are changing** (and
whatever it points to). A reference elsewhere to « economy, *Some section* » means the section of
that name in the file below.

| Topic | Sections | File |
|---|---|---|
| Cailloux: earning and spending, the daily commands, the dashboard | *Cailloux (pebbles)* (wallets, the passive cap, Patronage, `/pay`, `/bribe`, `/shoutout`, `/jar`), *The `/work` grace*, *The `/work` DM reminder*, *The `/daily` DM reminder*, *`/daily` — the streak*, *`/admin dashboard` — `EconomyDailyStat`* | `economy/cailloux.md` |
| Belongings | *Inventory* (the shop, packs, the pantry, trades), *Sets and the Champignons set*, *Forage places*, *Tiers and turn-ins*, *Item icons — application emojis*, *`/inventory collection` — a book* | `economy/inventory.md` |
| What a Plynling wears | *Cosmetics* (slots, accessories, styles, auras, retired cosmetics, collections, tiers, the weekly shop, the three-tab screen), *Crafting — Ouvrages and Chefs-d'œuvre* | `economy/cosmetics.md` |

A rule you add goes in the topic file it belongs to; only what binds every topic goes here.

## Concurrency tokens and `EconomySave`

**`PebbleWallet.Balance` and `InventoryItem.Quantity` are concurrency tokens.** Every write reads
the value, checks it, then saves a new absolute number, and commands run in parallel: two
`/inventory give` of the same 5 items to two people both read 5 and both landed, duplicating them.
Now the slower save throws `DbUpdateConcurrencyException` and its whole unit of work rolls back.
The player-facing entry points (`PebbleService`, `InventoryService`, `CosmeticService`,
`ArcadeService.SettleAsync`, `QuizService.RecordWinAsync`) go through `EconomySave.RetryAsync`,
which clears the context and runs the work again, so the loser re-checks and gets « pas assez »
instead of an error. It also retries a unique-index collision (two first spends of the day each
inserting today's `MemberDailyStat` or metric row): the re-run finds the row the other save committed.
Its work may run more than once: database work only, all reads inside.
`PlynlingService`'s feeding, care, play and gift paths are not wrapped: there a conflict fails that
one action with nothing saved. Never write a wallet or an item count any other way (no
`ExecuteUpdate` on them, no attaching a detached row), or the token stops guarding it.
