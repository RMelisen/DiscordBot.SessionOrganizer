# Economy — inventory: items, sets, forage places, tiers, icons, the book

Part of the economy subsystem: read `docs/agents/economy.md` (the index and the rules that
apply to all of it) first.

## Inventory

**It belongs to the person, not the Plynling.** `InventoryItem` rows are keyed on (guild, user,
`ItemCatalog` key) and survive every death and abandonment. **Item keys are stored — append-only.**
A row at quantity 0 is **kept**: it is what makes an item *discovered* for good, which is why a set
completes on discovery (not on holding all at once) and why trading or selling never undoes a set.
`CollectionCompletion` (unique index) is the once-only guard on the *discovery* reward; its `Count`
then counts every completion (see *Tiers and turn-ins*).

**`InventoryService`'s static `AddAsync` / `TakeAsync` / `GrantAsync` take a context and never
save**: every source (pantry feeding, gift, game, visit, forage) moves items in its **own** unit of
work, so the action and its items land in one `SaveChanges`. `AddAsync` pays a completed set into the
wallet in that same save. They check `Local` first, so two adds in one save don't create two rows.

**`/inventory shop` sells `ItemCatalog.Shop` and nothing else**: the four foods at their menu
price, then the care items (Savon 20, Médicament 30), all at `BulkPrice` (−10 % from 5). It is one
ephemeral card (`ShopCards`, static and measured by the checks project): `shop:pick` (the select)
redraws it with ×1/×5/×10 buttons `shop:buy:{key}:{qty}`, disabled when unaffordable. A purchase
that goes through redraws the card clean and confirms in its own ephemeral follow-up
(`ShopCards.Receipt`, owner's call: the redrawn card alone went unnoticed, and the next click erased
it); a refusal (too poor, unknown) is a notice on the card. Not a confirmation *before* buying. `InventoryService.BuyAsync(key, qty)` refuses any key not in
`Shop`, so a forged custom-id can't buy a collectible. A new buyable item is a line in `Shop`, not
a new subcommand.

**Collection packs** are the shop card's other line: `ItemCatalog.PackKey` is the select's value
and **never an item** (nothing called a pack is ever held). Picking it shows ×1/×5 buttons
`shop:pack:{qty}` (their own verb); `InventoryService.OpenPackAsync` takes `PackCost(qty)` (the
shop's `BulkPrice`, so ×5 is −10 %) and grants `PackSize` (3) `DrawCollectible` finds each through `GrantAsync`, in one
save, so a pack that completes a set pays it at once. Rolled inside the work, so a retry rolls
again. **`PackPrice` (150) is set by the checks' simulation, not by feel**: a find sells for ~4.5,
but set rewards (100 to 1 000, paid again on every turn-in) make it worth more; section 52 plays
5 000 packs with the best possible player and fails if a pack returns more than 70 % of its
discounted price by five (135). Re-run it after changing a set's reward, the rarity split or the catalog.

**Feeding serves from the pantry first** — one of that food for your own Plynling, two for someone
else's (the pantry's version of the double price) — and charges cailloux only when there isn't
enough. So `TooPoor` is only reachable with an empty pantry.

**Random streams are kept apart for testability.** A visit's item finds use their own `Random`
(`findRng`), separate from the scene's scripted draws. The gift's item share uses the *upper* half of
its roll (`>= GiftCaillouxShare`) because the existing cailloux checks roll low.

**Produce sells at its own price.** `ItemKind.Produce` items (the garden's `prod.*`, see `garden.md`) go
through `/inventory sell` like any item but pay `ItemCatalog.UnitSellPrice` (the product's price, not the
rarity table) and log `earn.produce`; they trade and give like any item. A new item kind that sells
at its own price goes through `UnitSellPrice`, never a second branch in `SellOnceAsync`.

**Trade offers are in memory** (`TradeOffers` singleton): a restart drops them and their buttons say
so. One open offer per proposer (a new one replaces the old). `Take` removes atomically, so two
clicks on « Accepter » can't both swap; the swap re-checks both sides inside one save. If the
*recipient* lacks the items, or the swap fails, the offer is restored (they may still get them, or click
again); if the *proposer* lacks them, it's withdrawn.

## Sets and the Champignons set

Six sets: five of 8 items (Insectes the latest) and **Champignons, 30 items**, found mostly by
foraging: `DrawForage` picks from it 60% of the time, every other source 10%
(`ForageMushroomShare` / `MushroomShareElsewhere`), or its 30 would crowd out the rest. A set over 10
items is laid out one embed field per rarity (`ItemCatalog.Sections`) — 30 lines of emoji markup
overflow a 1024 field.

## Forage places

`/plynling forage place:` and `;forage <place>` steer a forage (`Helpers/Economy/ForagePlaces`, checks
section 60). Five places of `docs/village-lore.md` § 5: la Sommeille, la Lisière, les Mouilles, le
Communal, la place du Puits. Keys are code-only, **never stored** (no migration); the typed aliases are a
contract with players — add, don't rename, and no alias may reach two places.

- **A place belongs to the item.** A set has default places (`SetPlaces`), an item may override them
  (`ItemPlaces`; Saisons has no default, each item says where it grows). **A new collection only lists
  its places**; the checks fail on a collectible with none, and on a place with no all-year commun in
  some season (an aimed forage must always be able to find something).
- **No place → exactly today's draw.** `ForagePlaces.Draw(rng, now, null)` calls `DrawForage` with the
  same random numbers (checked seed by seed), then names one of the item's places for the story (any
  place for food). So the 60 % mushroom share of a placeless forage, and the Champignons economy, stand.
- **A place → a tilt.** Same food chance; then `Tilt` (¾) of the collectibles come from the place's
  findable items, through the shared rarity roll `ItemCatalog.DrawAmong` (fallback to communs), the
  rest from `DrawCollectible`. The odds live in `DrawAmong` only.
- The reply is one pool per place (`BotResponses.PlynlingForaged`, `{0}` name, `{1}` the find after a
  colon: it must read for food too). The gift, games, visits and packs stay unaimed.
- Where things are found shows on each book page (one line under the progress bar) and on every
  recipe ingredient (`ForagePlaces.Whereabouts`: rarity, place, season).

## Tiers and turn-ins

**A set's first completion is its discovery; every later one is a turn-in.** « Déposer » on a
completed set's book page (`col:dep:{user}:{set}:{filter}`) opens an ephemeral confirmation naming
the last copies it would spend; « Confirmer » (`col:depok:{set}`, ephemeral, so the clicker is the
owner) runs `InventoryService.TurnInAsync`: one of each item taken, `Count + 1`, the set's reward
paid again. Every completion — discovery or turn-in — goes through `PayCompletionAsync`: wallet,
`item.set` + `earn.collection` (same source, so no new metric key) and today's bucket.

- **Tiers are derived from `Count`, never stored** (`Helpers/Economy/CollectionTiers`): Bronze 1,
  Argent 2, Or 3, Platine 5, Diamant 10. Moving a threshold needs no migration.
- **A tier-up is announced in the channel** (`PlynlingText.SetTierUp`, mentions off); a plain
  turn-in only answers the ephemeral.
- **`Count` is a concurrency token**, on top of the items' `Quantity`: a double-click loses the race,
  retries, and finds the items missing.
- **Totals + buckets**: `CollectionCompletion.Count` is the totals (the migration started existing
  rows at 1), `CollectionDailyStat` the per-day buckets behind `/leaderboard`'s Collections windows
  (see `xp.md`). The buckets started empty with 7.9.0.
- **Badges**: `CollectionTiers.Badge` shows the icon `badge.<set>_<tier>` once uploaded (emoji
  `b_<set>_<tier>`; `_` not `.`, since the rest of the key becomes the emoji name), else the tier's
  medal (🥉🥈🥇🏅💠) beside the set's icon. Dropping the 30 PNGs in `Assets/Icons/` is all the art
  needs — `ItemEmojis.IsIconKey` already accepts them.

## Item icons — application emojis

**The pictures are application emojis** (owned by the bot's application, so unlike reaction emotes
they work in any server), and **the bot uploads them itself**.

- Mushroom sprites ship in `ProjectSYNCS/Assets/Mushrooms/<slug>.png`, from the free *Mushroom
  Pack* by [Atelier Pixerelia](https://pixerelia.itch.io/) (128 px, ×8 from the pack's
  16 px without smoothing; copied to output and publish by the csproj). File names are the item keys
  (`col.<file name>`) — the harness checks both ways. `CREDITS.txt` is the pack's list with Latin
  names.
- Every other collectible, the six sets and every cosmetic have icons drawn in the same style:
  text grids in `tools/item-art/icons.py`, in the pack's palette (Pear36 + eight pack colours, and
  three violets of our own), 22×22 exported ×4 (88 px) to `ProjectSYNCS/Assets/Icons/<key>.png` (`<key>` = item key or
  `set.<set key>`).
- **Plynling traits and badges are drawn the same way** — traits as CK3
  tiles (`trait.<trait key>`), badges as a tier shield around a subject (`shield()`; a set's badge
  is a smaller drawing of its set icon, `SET_BADGE_SUBJECTS`), and Plynling badges as a prize rosette in the same tier colours
  (`rosette()`, `plbadge.<palier>_<tier>` / `plbadge.<moment>`, see `plynling/badges.md`). 22 is Discord's inline emoji size, so they show one art pixel per
  screen pixel. Only the mushroom pack and the `ui.*` marks are 16×16. Draw new ones at 22.
- **`ApplicationEmojiService`**, on the first Ready, lists the application's emojis, uploads any
  missing sprite (from both folders via `ItemEmojis.Sources`), and records the markup in the static
  `ItemEmojis` map. Names: mushrooms `shroom_<slug>`, the rest `ItemEmojis.EmojiName`'s short
  prefixes (`c_`, `s_`, `th_`, `ti_`, `ac_`, `gr_`, `au_`, `tr2_`, `b_`, `pb_` for Plynling badges, and `ui_` for interface marks,
  `Helpers/Core/UiIcons`) — Discord caps names at 32 chars. Each
  application (dev, prod) gets its own copy with no manual step.
- **An existing emoji is reused by name, never replaced** — to change a picture, delete the emoji in
  the developer portal and restart. To redraw a few icons, add their keys to `ItemEmojis.Revisions`
  (name + `_v2`, bumped on each redraw); to redraw a whole family, change its prefix instead (traits:
  `tr_` → `tr2_`) **and add the old one to `ItemEmojis.RetiredPrefixes`**. Either way the new names
  upload on their own. The checks verify every revised key is a shipped sprite with a valid name.
- **Stale emojis are deleted on start**, right after the sync: `ItemEmojis.StaleNames` is every
  application emoji named with one of the bot's prefixes (today's, `shroom_`, or retired) that no
  shipped sprite claims — earlier revisions, old family prefixes, retired items. A name outside
  those prefixes is never touched, so **don't upload a hand-made application emoji whose name
  starts with one** (`c_`, `s_`, `th_`, `ti_`, `ac_`, `gr_`, `au_`, `tr_`, `tr2_`, `b_`, `pb_`, `pr_` (the garden's retired produce icons), `ui_`, `shroom_`).
  Nothing is deleted when a sprite folder is missing or yields no sprite, so a broken publish can't
  wipe the list. Messages already posted with a deleted emoji show its `:name:` instead.
- **Emoji properties are computed**: `ItemInfo.Emoji`, `CollectionSet.Emoji`, `CosmeticInfo.Emoji`,
  `TraitInfo.Emoji`, a thème's `Banner` and a cadre's `GraveLeft`/`GraveRight` use the uploaded
  icon, else the stored `DefaultEmoji` — so nothing breaks before or without the upload.
- **Autocomplete is plain text**: go through `ItemCatalog.TextEmoji`, which drops custom markup.
- **A select option must get `EmoteMarkup.Parse(emoji)`, never `new Emoji(emoji)`** (Discord
  rejects custom markup there).
- **Foods share their collectible twin's picture** (`ItemCatalog.SharedPictures`: Champignon →
  Champignon de Paris, Shiitake → Shiitake, Morille → Morille conique, Truffe → Truffe noire), so
  `ItemInfo.Emoji` looks up `PictureKey(Key)`. The Nourrir menu shows them only once uploaded (no
  icon rather than 🍄 four times).
- **Shiitake is the one name a food and a collectible share** (collectible key still
  `col.lentin_chene`). Wherever they could meet — autocomplete, gifts, trades, sales — print
  `ItemCatalog.ClearName`, which suffixes « (nourriture) » / « (collection) » to shared names only.
- **A custom emoji costs ~35 characters where Unicode costs 2.** That's why `/inventory view` is four
  pages (`InventoryPage`, `inv:page:{page}`: items, the garde-robe in two, then « Récoltes », the garden's produce, one field per plot type) — on one page, a full
  inventory reached ≈ 7 100 of the 6 000 cap. **Measure anything new that lists many items with every icon uploaded.**

## `/inventory collection` — a book

An overview page, then one page per set picked from a **select menu** (overview + six sets is seven,
a row holds five buttons), with a Tout / Trouvés / Manquants filter row on set pages, and on a
completed set's page a row-2 « Déposer » button (see *Tiers and turn-ins*). State is in the
custom-ids under two verbs — `col:set:{user}:{filter}` (menu), `col:fil:{user}:{set}:{filter}`
(buttons) — handled by `InventoryComponentHandler`; every click re-reads the inventory. « Trouvés »
means *discovered*: an item traded away shows « ×0 » and still counts. « Déposer » shows only when a
turn-in is possible. A completed set's bar counts what is in hand toward the next turn-in, Diamant
included (a turn-in still pays). A rarity-split page
leaves the rarity out of each line so twelve lines fit in 1024.
