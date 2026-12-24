# Economy — cosmetics and crafting

Part of the economy subsystem: read `docs/agents/economy.md` (the index and the rules that
apply to all of it) first.

## Cosmetics

**Cosmetics are items; what a Plynling wears is six keys on it.** `CosmeticCatalog` holds the 138
(`cos.<slot>.<name>`, stored, **append-only** — four retired, see below) with slot data (a thème's accent, a titre's
two genders, an accessoire's article, a cadre's two sides). Each is also an `ItemInfo` of
`ItemKind.Cosmetic`, so give, trade, autocomplete and inventory handle them unchanged; they belong to
no set. `Plynling.ThemeKey`, `TitleKey`, `AccessoryKey`, `Accessory2Key`, `GraveKey`, `AuraKey` are read and written only through
`CosmeticSlots`. **`CosmeticSlot` is append-only**: the shop seeds each slot's draw on its number. The
order players see is `CosmeticCatalog.SlotOrder` (Thème, Titre, Accessoire, Aura, Cadre); the Garde-robe's
slot row is then 5 buttons, a row's maximum — a sixth slot needs a select there. Wearing uses nothing up; a dead row keeps its keys (its grave shows its cadre).
**Two basics in every slot but the Aura** (always on sale, 300 for a titre or accessoire, 500 for a
thème or cadre), so a newcomer has a choice; checks section 61 pins the two.

- **Losing the last one takes it off**: `InventoryService.TakeAsync` clears the key from the owner's
  *living* Plynling in the same unit of work.
- **Cosmetics cannot be sold** (`GiveOutcome.NotSellable`) — a buy-back price invites loops.
- **On the card no cosmetic costs a component**: a thème is the accent and the place the Plynling stands in,
  accessoires and aura are **drawn on its picture**, titre and accessoires ride in the heading's text (see
  `plynling/art.md`, *Décors*). **A new thème needs its place first**: `backdrop/<short key>.webp`, drawn in
  `tools/plynling-art/places/` (checks section 92 fails without it; the bot would show the clearing, which everyone has for free), with
  the colours that stay lit at night in that file's `LIT`, then `python export.py air` (section 94 fails without its lights).
- **Three accessories** (two in 8.9.0, three in 8.16.0): a Plynling wears up to `AccessoryFit.MaxWorn`
  (3), in `AccessoryKey`, `Accessory2Key`, `Accessory3Key`, never one under an empty earlier slot (the
  Accessoire slot is one slot with a picker per worn item plus one for the next:
  `CosmeticCards.AccessoryPickerIds`). Each accessory has an `AccessoryCategory` (`AccessoryFit.Category`):
  Chapeau, Sur la tête (sided), Yeux, Cou, Mains, Tenu (sided). Two in the same non-sided category clash
  and the newcomer **replaces** the other; a sided category holds at most two, one per side: wearing one
  on the occupied side **moves** the other across, and a third (both sides taken) **replaces** the one
  on its side. An item is never worn twice. A try-on with every slot full and no clash replaces the
  last slot. The Garde-robe says so in a notice (replaced, moved). **The slot rules live in
  `AccessoryFit`**, which works on a list of any length up to `MaxWorn` (checks section 71 walks every
  reachable outfit); the only place that writes the slots and the saved styles is `CosmeticSlots.Apply`
  (read them through `CosmeticSlots.Accessories` or `Outfit.Items`). The card line reads « Porte A, B
  et C ». A new accessory needs a category in `AccessoryFit.Category`. **A fourth slot** is a column
  pair, `MaxWorn`, one entry in `AccessoryPickerIds` (and a handler verb) and `PlynlingLook` — but the
  Garde-robe's worst case is 37 of 40 components (section 59 prints it; the gaps between
  pickers cost two): measure it before adding a picker, it may need the pickers on their own view first.
- **Accessory styles** (`AccessoryStyles`): some accessories have one or two choices — a colour (nœud,
  fleur, écharpe, casquette, ballon, moufles, bonnet, éventail, and since 8.22.1 tulipe, sucette, lanterne,
  bonnet de nuit, lunettes en cœur, nœud papillon, kanzashi; the glace's choice is « Parfum », the
  haut-de-forme's « Ruban »), a place at the neck (écharpe, collier, médaillon), and
  the **side** of the sided ones (« Côté » for nœud and fleur, « Main » for held items). A side is a
  style, not a slot. The first option is the default. The picked options are one string per
  worn accessory (`AccessoryStyle`, `Accessory2Style`, `Accessory3Style`; « bleue_haut », null = default), written by the
  Garde-robe's style selects (`CosmeticService.StyleAsync`, free) and cleared when that slot's
  accessory changes. **Styles are remembered per accessory per Plynling** in `SavedAccessoryStyles`
  (`SavedStyles.Parse`/`Format` are the format): putting an item back on restores its last colour and
  side. `Outfit` carries all of it, and a try-on of another accessory shows its remembered style or
  default. Option keys are stored: append-only, never renamed, never containing « _ »; a new option
  needs its drawing first (checks section 62 compares the two). **A choice may be added in front of
  existing ones** (8.22.1 put a colour before the side of five items): `Resolve` reads stored parts in
  choice order, giving a skipped choice its default, so an old « droite » reads « rouge_droite ». That
  only holds while no option key is shared between two choices of the same accessory.
- **Auras** (8.6.0, `cos.aura.*`): an animated effect drawn around the Plynling, worn **with** the
  accessory — `Outfit.With`/`Without` on one never touch the other. Thirteen: Scintillements
  (the look the rarer species lost in 8.5.1, now for anyone) and Bulles in the weekly rotation — one a
  week (`RotatingCount`) — and **one per
  season**: Pétales, a *Chef-d'œuvre* from primevères and cerises, **spring-only** (a recipe mixing seasons
  can't be measured by section 61, which simulates one season), then Lucioles d'été (summer; the crafted cadre took « Lucioles », and section 61 wants
  a crafted name unique), Feuilles mortes
  (autumn, key `cos.aura.feuilles`: `cos.grave.feuilles` is the cadre) and Flocons (winter), seasonal shop
  items (8.17.0). Mouches (commun), Confettis (peu commun), Éclairs (épique) and Étoiles filantes
  (légendaire) joined the rotation with the Gentleman batch, Carpes koï (épique, `cos.aura.koi`) with
  Soleil-Levant, Petits cœurs and Gouttes de pluie (peu commun; key `cos.aura.averse`, renamed before
  release because « Entouré d'averse » read wrong — a name must read after « Entouré de ») in 8.21.0.
  Since 8.22.0 Mouches is the Aura's one *Ouvrage* and Étoiles filantes a *Chef-d'œuvre* (around the
  Météorite); both left the rotation, which now holds seven. `Label` is
  « Aura X » like « Thème X »; the card says « 🫧 Entouré de bulles » under the accessory line, « d' » before a vowel
  (« Entouré d'éclairs », `AccessoryNotices.StartsWithVowelSound`). Not drawn on
  the sick and frozen faces: the try-on then says « Son aura ne se voit pas tant qu'il est malade ou gelé. »
  Art and file cost: `plynling/art.md`. **A new aura costs ~126 layer files**: draw it in
  `auras.py`, add its key to `AURAS`, **draw it again filling a card's place** in `air_auras.py` (`AIR`; section 94 fails without it, and the
  card would show the small one), `python export.py layers`, a 22×22 icon in `tools/item-art/icons.py`, a catalogue
  line, and its `Entry` in section 64. A new accessory or style likewise costs only its layers: draw it
  in `accessories.py`, `python export.py layers`. **A new hat, held item or cap item needs a second, bigger drawing for the card**, in
  `big.py` (`HATS` or `HELD`, its colours in `SWAPS`) or `big_head.py` (`HEAD`, `TONES`): checks section 93 fails without it, and the card would show the small one.
- **Retired cosmetics**: the sac à dos and the casque audio left the catalogue in 8.5.0; the data
  migration `RetireBackpackAndHeadphones` refunded 1 200 cailloux a copy and took them off. The
  Citrouilles cadre (`cos.grave.citrouilles`, autumn) left in 8.8.0, the owner's call;
  `RetirePumpkinGraveFrame` refunded 2 400 (the seasonal price) the same way and cleared `GraveKey`
  on any Plynling, dead or alive. The baguette magique (`cos.accessory.baguette`) left with the
  Gentleman batch, the owner's call; `RetireMagicWand` refunded 2 400 (the rare price it always sold
  at), cleared it from all three accessory slots and moved the later ones up so no slot sits empty
  in front of a filled one. To retire another accessory, copy that one; checks section 62
  (`RetireWandMigration`) runs it on a real SQLite. A retired key still occupies its slot until
  then. Their keys stay retired — never reuse them, and add them to `AccessoryArtChecks.Retired`.

**Collections** (`CosmeticCollections`): a code-only label, each cosmetic in at most one, shown
only as one « Collections » line on `/inventory view`'s second garde-robe page. **The garde-robe is
two pages** (`InventoryPage.Wardrobe`: thèmes, titres, auras; `Wardrobe2`: accessoires, cadres and
the Collections line), because one page with everything owned had already gone icons-only. Each
page splits a slot past 1024 into « (suite) » fields and drops its names past 6000 on its own.
With all 129 owned and every icon uploaded they measured 3 933 and 3 579 characters, names kept
(138 since 8.21.0); checks section 23 fails if either loses a slot's names. Growing past that: split a page again, by
slot (`WardrobeSlots` / `Wardrobe2Slots`). The newest collection, Soleil-Levant (Japan and East
Asia, 12 pieces, all rotating), has the sugegasa drawn by code from each cap (`accessories.sugegasa`).
Batch 3 (8.21.0) added loose rotating pieces to thin collections instead of a new one; its
auréole (`cos.accessory.aureole`, légendaire) floats over the cap but is a **Hat**, so it clashes
with hats, and joins no collection.

**Six tiers** (`ItemRarity`, never stored): commun … rare, **épique**, légendaire, **mythique** — the
new two cosmetics only. `TierPrice` (600 / 1 200 / 2 400 / 3 600 / 5 000) prices rotating **and
seasonal** items (seasonal: peu commun or rare). **Mythique is never sold**: Chefs-d'œuvre only;
Ouvrages are peu commun. Checks section 61 `Rarities` pins it.

**The shop is a function of the week, not state.** `CosmeticCatalog.Shop(now)` = the basics, then
`RotatingCount(slot)` (2, the Aura 1) per slot drawn with `new Random(week * 10 + slot)` (seeded: same for everyone,
across restarts; per slot, so a count change reshuffles no other slot), then the season's items. The week is the Paris ISO week (`WeekKey`, `yyyyww`),
turning Monday 00:00 Paris. The shop select and the buy buttons carry their week and `BuyAsync`
refuses any other week, so a shop left open over the weekend can't buy what rotated out.

**One screen, three tabs** (`CosmeticCards`, static and measured by the checks, section 59): Garde-robe,
Boutique, Fabrication, in one ephemeral Components V2 message. `/inventory cosmetics` opens it on the
shop, `/plynling wardrobe` on the wardrobe (`/inventory craft` was folded into it in 8.5.0). Every
click defers, then `CosmeticComponentHandler` re-reads everything (`CosmeticCards.LoadAsync`) and
redraws in place.

- **The try-on is the real card head.** `PlynlingCards.CardHead` (colour, picture in its place, heading)
  is shared by the card and the screen; the screen passes a copy of the `Outfit` with the picked item
  put on (`Outfit.With`), so a preview never writes to the tracked Plynling. Anything that changes
  how a worn cosmetic shows goes through `Outfit`, so the card and the try-on stay identical. A cadre
  previews as the grave's first line (`PlynlingCardUi.GraveFirstLine`), since a living Plynling has
  no death date for `GraveLine`.
- **A wardrobe pick is worn at once** (wearing is free); a shop or recipe pick is only tried on, and
  opens the item view: « Acheter » / « Acheter et porter », « Fabriquer » / « Fabriquer et porter »
  (disabled until affordable or ready, a recipe naming what it lacks: `CosmeticCards.Missing`), or
  « Porter » for one already owned. **« …et porter » wears it in the purchase's own `EconomySave`
  unit** (`CosmeticResult.Worn`); a Plynling that died meanwhile leaves the purchase standing, worn
  by nobody, and the notice says so.
- A purchase that goes through redraws clean and gets the same ephemeral receipt as
  `/inventory shop` (`ShopCards.Receipt` around `CosmeticCards.Bought`). A craft keeps its notice on
  the card: it is not a purchase.
- **Custom-ids use the `cosm:` prefix**, one verb per control: `cosm:tab:{tab}`, `cosm:slot:{slot}`,
  `cosm:pick:{tab}:{week}` (the shop's select; the wardrobe's « Aucun » is `none:{slot}`). **A select
  holds 25 options, so every list select pages** (`Helpers/Core/SelectPages`): past 25, pages of 23
  with « ◀ » / « ▶ » options valued `page:{page}:{slot}:{picked}` (`CosmeticCards.PageTurn`), one
  select whatever the count — a split would cost 2 components a select, and the Garde-robe has three
  to spare. A select opens on the page of its default option; `CosmeticView.PagedSelect` says which
  select's page was turned. The Fabrication tab keeps one select per group (`:0` Ouvrages, `:1`
  Chefs-d'œuvre; the handler reads that segment for a page turn); wardrobe ids end in `:0`. The shop
  (per section) and the recipes (per group) list by `CosmeticCatalog.SlotRank`. Checks section 59
  measures it with everything owned and walks a paged select. **The Fabrication overview (every
  recipe, one line each) shows only while nothing is picked**: a picked recipe's view replaces it,
  the selects staying above. Its lines are short on purpose (a titre in its masculine form, an owned
  recipe just ticked): 36 lines plus a recipe's view passed a V2 message's 4 000 characters.
  `cosm:buy`/`cosm:buyw:{week}:{key}`, `cosm:make`/`cosm:makew:{key}`, `cosm:wear:{tab}:{key}`,
  `cosm:back:{tab}`, `cosm:pick2:{i}` and `cosm:pick3:{i}` (the second and third accessory pickers), `cosm:style:{choice}:{key}` (the worn accessory's colour, place or side, on the Accessoire
  slot; refused if that accessory is no longer worn). The view (tab, slot, picked key) lives only in the
  ids, so a restart loses nothing.
  The old screens' `cos:` ids answer nothing, on purpose: a new prefix keeps every wildcard clear of them.
- Without a living Plynling the screen still opens: shop and recipes work, the head is a plain title (under the
  empty place of a thème being tried on, `PlynlingArt.EmptyPlace`),
  « …et porter » and « Porter » are hidden, and the wardrobe lists what is owned.

### Crafting — Ouvrages and Chefs-d'œuvre

36 recipes, each made **once per person** (`AlreadyOwned`). `CosmeticInfo.Trophy` splits them, and the
Fabrication tab lists them in that order:

- **Ouvrages** (19: Thème 2, Titre 5, Accessoire 4, Aura 1, Cadre 7, ~100 cailloux; the per-slot counts are pinned
  in `CraftingChecks.OuvragesPerSlot`): commons (at most one peu commun) found at **one place**, every
  place served, for the duplicates. Three titles are named after their place (Sommeillant, Mouillé,
  Puisatier). **Band: 10–25 aimed forages.**
- **Chefs-d'œuvre** (17): aimed hunts. **Band: 60–150 aimed forages.** Their cailloux follow the
  effort: **200 under 90 forages, 300 up to 115, 400 above** (`CraftingChecks.TrophyPrice`).
- **A shop item can become a recipe** (8.22.0 moved eight: Le Gourmet, the Petite couronne, the
  Chapeau-champignon, the auras Mouches and Étoiles filantes, the cadres Plumes, Bonhomme de neige
  and Couronne de fleurs). The source is never stored, so nothing migrates: owners keep their copy,
  only its tier label changes. A crafted name must be unique among items and cosmetics, so the
  cadre became « Guirlande de fleurs » (the accessory had the name; the key stays).
- **The bands are enforced** (checks section 61, `CraftingChecks.ExpectedForages`: 300 seeded runs from
  nothing, aiming each time at the place covering the most missing units, in the ingredients' season or
  mid-April). A recipe outside its band fails the checks: retune it, never widen the band to fit.
- **« Any commons of a set »** is an ingredient (`Recipes.AnyCommon(set)`, key `any:<set>`, never stored):
  any of the set's communs, counted together. La Lisière's Ouvrages must use it (12 common mushrooms
  dilute any named one); some of le Communal's do too. **A recipe never names an item its « any »
  ingredient also counts** (checks section 61): `ItemsReady` counts each ingredient whole, so the
  overlap would read ready and craft short. **A craft takes from the largest stack, one unit at a
  time** (ties: catalog order), so the single copies a turn-in needs go last. All ingredient logic lives
  in `Recipes` (`Have`, `Take`, `Lacking`, `ItemsReady`, `Where`): the craft, the tab and the checks
  share it.
- **« Il a tout pour fabriquer… »** — a forage whose find completes a recipe's items (not owned, not
  ready before) adds a line to the reply (`Recipes.NowReady`, `PlynlingText.NowReady`). Forage only;
  cailloux never announce one.
