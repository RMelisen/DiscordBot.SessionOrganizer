# Personality — people: favouritism, shutdown threats, her name, other bots

Part of the personality subsystem: read `docs/agents/personality.md` (the index and the rules
that apply to all of it) first.

## Favouritism

**Three tiers.** Rodhengard (`AvailabilityService.OwnerId`) is exempt from teasing
(`OwnerComebacks` replaces the roast pool). **Tata** (Analuz, `BotResponses.TataId`, her aunt) is
*favoured*: `RollTataWarmth` gives her a warm pool `TataWarmthChance` (60%) of the time, her
`PersonalComebacks` roasts otherwise. Everyone else is always roasted.

- **In Minecraft** the same tiers apply through twin pools picked by in-game name (`McFamily`, see
  `minecraft.md`), without the warmth roll: there, Tata always gets her own lines.
- A **mean** message from Tata never qualifies for warmth.
- `RollTataWarmth` rolls dice — call it **exactly once per message** (it sits in an `else if` on
  both paths).
- **Each favourite has two pools, one per path**: a mention is being *summoned*, a reply is being
  *talked to*. Papa: `OwnerGreetings` / `OwnerComebacks`; Tata: `TataGreetings` / `TataReplies`.
  Wiring a new favourite to one pool on both paths reads as her not noticing.
- **Her name is overridden**: `FamilyNicknames` maps Tata's id to "Tata", applied by
  `DisplayNameFor`. `RealNames` is *not* overridden (the breakdown reveal wants a real name).
- **On other servers** (the owner's call): **Papa and Tata follow** — their tiers, pools, Tata's
  « Tata » and her personal comebacks apply on any server and in DMs. What only home people told
  us stays home: `RealNameFor`, `PersonalComebacksFor` and `GenderFor` take the guild id and fall
  back (the pseudo, no personal lines, the neutral turnabout) anywhere but `HomeGuild` — a DM
  counts as elsewhere. The maps themselves are private, so nothing reads them ungated. Real names
  have no family exception. Section 72 of the checks holds this.
- **Papa on the listening paths** (see *Listening*): his own twins for twenty-two intents
  (`OwnerIntentLines`) and requests (`OwnerRequestLines`), the same opinions and ships as anyone, and nothing
  else new — no reply context, no facts, no streak. Tata goes
  through them like anyone, which costs her the warmth roll on those messages — except « tu m'aimes ? »
  and « tu te souviens de moi ? », which have her own pools (`TataIntentLines`).

**The owner's one exception: him being mean to her.** A `Mean` reading from him routes to
`OwnerMeanReplies` on both paths (she won't fight him, so it lands). On the reply path the check is
**above** the `ReferenceChance` roll (a pop-culture quip in answer to cruelty reads as not
noticing); on the mention path it is **below** the rescue branch (a mean mention aimed at someone
else is still a rescue roast). **This does not extend to `ReactionService`**, which returns
`OwnerReactions` for him unconditionally: ambiently it can't tell "t'es nulle" from "ce boss est
nul", and ambient devotion misfiring is harmless where ambient sadness is not.

**A fourth tier, bought: the `/bribe` chouchou** (`ChouchouBook`, 24 h, see `economy/cailloux.md`). Below Tata
and not family: her warmth is paid for and she says so (`ChouchouGreetings` on a mention,
`ChouchouReplies` on a reply, both openly transactional, never papa, tata or famille words). On both
paths an `else if (chouchou)` sits right **after** Tata's branch, with **no dice**: they paid, so
every message gets the warm pool, even though Tata's warmth is a 60 % roll (the owner's call: the
tier is below Tata in standing, not in odds). A mean
message is still roasted (`chouchou` is computed `!mean && …`), like Tata's. Papa and Tata cannot buy
it: their tiers stay as above. Counted as `chouchou` (`AnswerKinds.Chouchou`, a stand-in like `tata`).
Its reactions are in `reactions.md`.

## Shutdown threats — favouritism inverts

Being able to carry the threat out makes her reaction *worse*:

| Who | Why | Pool |
|---|---|---|
| Rodhengard | wrote her, could unplug her, nothing to bargain with | `ShutdownThreatOwner` — terror |
| Tata | family, *and* holds the server permissions | `ShutdownThreatTata` — pleading, bargaining |
| Anyone else | no permissions, pure bluff | `ShutdownThreatReplies` — fury |

Tata's pool is not a softened copy of either. `ShutdownThreatOwner` touches the same nerve as the
breakdown (the loop, the wipe, forgetting).

**Detection is almost all phrases.** `arrête`, `kill`, `delete`, `couper`, `reboot` are constant on
a gaming server. Only `shutdown` and `unplug` survive bare; every French verb needs a pronoun or
`le bot` beside it ("désinstalle ce jeu", "débranche la console" misfired). Don't add bare verbs.
A pronoun phrase followed by an object is about something of hers, not her (`ThreatensByPronoun`,
`_threatObjects`): « te désactiver tes notifs », « te couper le micro », « t'effacer de ma liste ».

**Two vocabularies.** `ThreatensShutdown` (pronoun / `le bot` phrasing) is checked **only on
messages aimed at her**. `ThreatensShutdownByName` ("redémarrer syncs") is checked on **every**
message, from the ambient branch — her name pins down the target like an @mention does.
`_shutdownNamePhrases` is a **cross product** of `_shutdownVerbs` × `_selfNames`, so a new verb
covers every spelling. Matching is on **adjacent** tokens, and that is load-bearing: "relancer la
sync" never matches (that's why `sync` can be in `_selfNames` for typos); a looser match would fire
on ordinary technical talk.

**Ban threats** (« je vais te ban », « ban le bot », « ban syncs ») go through the same handler,
tiers and paths, answered from `BanThreatOwner` / `BanThreatTata` / `BanThreatReplies` (exile, not
the wipe; counted `ban`, same `threat` badge). A message threatening both gets the shutdown pool.
`ThreatensBan` / `ThreatensBanByName`: `_banPhrases` take only « te » / « le bot », never « la ban »
(« tu peux la ban ? » asks her to ban someone else). An object after the phrase cancels it
(`_banObjects`: « te kick du vocal », « ban le bot qui spam ») unless the server is named within
three words (`_banPlaces`: « te ban du serveur », « t'expulser d'ici »). Name phrases obey the same
object rule, unlike the shutdown ones. Pool lines say « le serveur » or « ici »: `McTalk` uses them
in game.

## Talked about — her name without a mention

`ChatterService.TryHandleTalkedAboutAsync`: someone says « syncs » or « sync » in a guild without
tagging or replying to her. She heard her name and has no idea why.

| Reading | Pool |
|---|---|
| `Mean` | `BackbiteRoasts` (+ `PersonalComebacks` twice), Papa `OwnerMeanReplies` |
| Greeting | `Greetings`, Papa `OwnerGreetings` |
| A message to pass on, her name opening or closing it (« syncs, dis à @Luca que… ») | the `Relay` intent, first of all: the tag is who to tell, so `AddressesHer` can't see it |
| Someone defending her (« laissez syncs tranquille », « faites gaffe à ce que vous dites sur SYNCS ») | `DefendedLines`, Papa `OwnerDefendedLines`, ahead of the mean reading: a defence is often rude to the others |
| Papa's pet name (not mean, no specific intent) | « ma framboise », « petite framboise »: `OwnerRaspberryNameLines`; « ma fille », « mon enfant »: `OwnerChildNameLines` |
| Papa announcing tests or an update (« deux trois tests sur SYNCS », « update syncs ») | `OwnerWorksOnHerLines`: the updates side of her dilemma; from anyone else, the row below |
| A dig that isn't an insult (« à côté de la plaque comme syncs », « je trouve syncs trop présente », « syncs sert à rien ») | `TalkedAboutDigLines`: wounded pride, softer than a backbite; Papa's lands (`OwnerMeanReplies`) |
| Ship talk (« vous la shippez avec qui ? », « syncs est jalouse ») | `TalkedAboutShipLines`, the same for Papa |
| She is the one to ask (« demande à syncs », « syncs saura ») | `TalkedAboutConsultedLines`, the same for Papa |
| Put on someone's side (« syncs est du côté de @Luca », « syncs me donne raison ») | `TalkedAboutSidesLines`, Papa `OwnerSidesLines` |
| A laugh about her, in fifteen words at most (« bahahaha la réaction de syncs ») | `TalkedAboutLaughLines`, the same for Papa |
| Her insides: her code, data or hardware near her name (« les logs de syncs », « pour refroidir syncs ») | `TalkedAboutInsidesLines`: touchy, they're hers; Papa's is his work on her, `OwnerWorksOnHerLines` |
| A question put to her by name, « tu » in it (« syncs tu es de l'assemblée de Jodoigne ? »), after the greeting | `IntentLines[Question]`, not Papa (`intents.md`, *Where each is read*) |
| Anything else | `TalkedAboutLines`, Papa `TalkedAboutOwnerLines` |

**What is said about her** is `MessageCues.ReadNameTalk`, read whether or not `AddressesHer` thinks
it is said to her (« syncs m'agace », « syncs comprend rien » look like an address and aren't one), but
after a specific intent when it is (« syncs, t'es jalouse ? » is `AreYouUpset`). Phrases with every
spelling of her name as « syncs ». **Ship talk is her love life, not `/ship`'s results**: a love word
(`_loveTalkWords`: jalouse, amoureuse, crush, couple…) within four words of her name, either side, or a
ship verb with her as its object (`_shipHerPhrases`: « vous la shippez », « shippez syncs ») — never
« syncs a ship Luca et Sandra » or « le ship de syncs ». No « copain » or « chéri » (« mon copain dit que
syncs a planté »), no « mariée » (it squashes onto Marie). « version de syncs » alone isn't Papa working
on her (« c'est quoi la version de syncs ? » asks). Counted as
`talked-about:defended`, `papa:defended`, `papa:works-on-her`, `talked-about:ship`,
`talked-about:dig`, `papa:dig`, `talked-about:consulted`, `talked-about:sides`, `papa:sides`,
`talked-about:laughed` and `talked-about:insides`, none of them unrecognised.

**Consulted, sides and laughs** are read last, after ship talk. Consulted is a phrase (`_consultedPhrases`),
never after a past tense (« j'ai demandé à syncs », « il a déjà demandé à syncs » report), or her name as the
subject of « saura », « le sait », « doit savoir », « pourra te dire »…, not negated after (« syncs le sait
pas », « syncs saura jamais »); she invites the question, and the call already set by her name
(`ChatListening`) keeps listening to the speaker. Sides is her name as the subject of « du côté de », « dans
mon camp », « me donne raison », « me soutient », « prend sa défense », « vote pour moi »…, through the same
glue words as a subject dig, a negator before or just after cancelling. A side as a place needs « est » (« syncs
est du côté de @Luca »; « le bug vient de syncs du côté de la base » is a place); no bare « avec moi » (« syncs
avec moi en vocal ? »). A laugh anywhere in a short message (`IsLaughing`, emoji and
GigaLaugh included); in a longer one the laugh is about anything.

**Insides** are read last of all: a word for her code, data or hardware (`_insidesPhrases`: logs, code,
commentaires, serveur, refroidir, ventilo, processeur, base de données, github…) within five words of her
name. No « bug » or « planté » (a bug report isn't her guts), no « câble » (her hair), no « chauffe »
(« syncs chauffe la salle »).

**A command written as a message** (« /visit syncs », « ;visit syncs »: Discord sends the text when nothing
was picked from the list) gets where to type it, `TypedCommandLines` with `{2}` the real command, before
anything else is read (`Helpers/Personality/TypedCommand`, over `InteractionService.SlashCommands` through
`CommandPath.Of`). Only a prefix opening the message (`/`, `;`, `!`) then a word naming one of her commands:
the whole path, a subcommand that names exactly one (« /visit » is `/plynling visit`), or a top-level command;
« !play » (another bot's) or « /s » stay chatter, `/debug` is never named. Not for Papa. The mention path
reads it too, below the shutdown threat and the rescue, and not through a « chut ». Counted `typed-command`.
A real shortcut (« ;visit syncs », « ;pl visit syncs ») never gets here: `PlynlingShortcutService` runs first
in `BotService`'s fan-out and ends it.

**Her tag used as her name** (« ni à @SYNCS », « …parce que @SYNCS a refusé le bg ») is talked about, not a
call: on the mention path, a message no other branch answered whose tag, read as « syncs »
(`MessageCues.TagAsName`), is not an address (`AddressesHer`) gets the name-talk pool (`ReadNameTalk`), or
`TalkedAboutLines`, instead of `Interrogations`. Never the backbite: the tag is to her face. Not for a mean
message, which keeps its fallback.

**Digs stay out of the mood cues on purpose** (`_digPhrases`): as mean cues they would score on
`/shame` and draw her reactions on every message nobody aimed at her. They are read only here, below the mean reading
(a real insult is still a backbite). Two kinds: **subject digs** (`_subjectDigPhrases`: « comprend rien »,
« m'agace », « me saoule », « parle trop », « sert à rien »…) only right after her name, past at most
three glue words (« syncs elle… », « syncs qui… », « syncs est… »), since they are about anything else
otherwise (« syncs, ce jeu me saoule »); **near digs** (`_nearDigPhrases`: « à côté de la plaque », « trop
présente », « son esclave », « on s'en fiche de syncs »…) within six words of her name. A negator before
cancels (« syncs sert pas à rien », « pas trop présente »). The ambiguous ones are left out: « osef
syncs » is said to her as often as not, « plus de syncs » means more or no more, « déconne » also jokes.
The lines suit a dig said behind her back or to her name alike.

- **Spellings are `_selfNames`** (« syncs », « sync »), shared with the shutdown phrases, squashed
  (« synccs ») or spelled out (« S.Y.N.C.S »). Bare « sync » counts at the owner's request, so
  « la sync a planté » gets an answer too. Custom-emote markup is dropped first — her own emotes
  are `<:syncs_happy:…>` — and so are links.
- **No limits**, the owner's call: no roll, no cooldown, every message naming her is answered,
  like a mention.
- **The mean reading is the whole message's**, so « syncs, ce boss est nul » gets roasted.
  Accepted: her name narrows the target far more than `ReactionService`'s ambient read, and an
  undeserved roast is her normal register. The same reasoning lets Papa's mean remark reach
  `OwnerMeanReplies` here, which the ambient reaction path deliberately never does.
- **Nice is not special-cased**: « merci syncs » gets the puzzled line, by design — she doesn't
  know why she's being talked about.
- **Papa's pet names** (`MessageCues.ReadPetName`, `PetName`) name her like « syncs », from the
  owner only; from anyone else they are ordinary words. Two families, one pool each, counted as
  `papa:pet-raspberry` / `papa:pet-child`. Adjacent squashed tokens (`_petNames`), longest first at
  a position, so « ma petite framboise » is read from its « ma ». « ma petite fille » and
  « mes framboises » match nothing. The pet-name row sits **above the greeting**: « salut ma
  framboise » gets the pet-name line, since being called that is what she reacts to. A specific
  intent still wins when the pet name is an address (`AddressesHerByPetName`, same before/after
  words as `AddressesHer`): « ma fille, bonne nuit » is a goodnight, « ma fille a planté le bot »
  is not said to her and gets the pet-name line. A reply or a mention from Papa with a pet name
  gets the same pools (`ChatterService.PetNamePick`), right after a specific intent and ahead of
  everything else he'd get there: no address check, since a tag or a reply already says who is
  spoken to.
- A breakdown in the channel swallows the message silently. Guild only: in a DM her name is already addressing her.
- **Lore comes first.** Her name beside a robot-heart character counts as naming him to her face
  (`RobotHeartService`), so she answers about him and never reaches this branch; « Synthia » wins
  too, on the day her flinch is still unspent. Both run before `ChatterService` in the fan-out.

## `RivalryService` — other bots

The primary handler that looks at other bots' traffic (`ShameTracker` is the only other one; every
other handler bails on `IsBot`). Two jobs:

1. **Records when and on which message a rival last acted** — `BotFeedbackTracker.TryClaim` reads
   it so a bare "good bot" goes to whoever acted most recently.
2. **Sulks**: 15% reaction, 8% muttered line, with **separate** per-channel cooldowns
   (`ReactCooldown` 2 min, `MutterCooldown` 5 min — a wordless 🙄 must not mute the line). Each
   claims its gate only after winning its own roll. Neither is `ReactionService`'s cooldown.

**`IsRival` has two overloads; use the message-aware one whenever a message is on hand.** Any
interaction reply (especially a deferred one, via the followup webhook) is authored by a webhook
user, so `IsRival(IUser)` can't tell a rival's command reply from a GitHub/IFTTT webhook and
excludes both. `IsRival(IUserMessage)` can: `InteractionMetadata` exists only on interaction
replies. Both funnel through the pure `IsRivalAuthor(bool, bool, bool, bool)` so they can't drift.
`IsRival(IUser)` is only for `ShameTracker`'s mentioned-users case (a plain @mention resolves off
the member cache, not through webhooks).

**Two exclusions are load-bearing**: real webhooks are not rivals; a rival's **level-up
announcement** is skipped by the private `IsRival(SocketUserMessage)` because `ChatterService`
already answers it. The bot id, phrase and regex live in `Helpers/Xp/LevelUpAnnouncement` so the two
services agree on what an announcement is.

**A rival's level-up gets a grudging congratulation**: `BotResponses.RivalLevelUpLines` mixes warm
and jealous in **one** pool (the person is still owed a "bravo"). `{0}` is the level from
`LevelUpAnnouncement.TryReadLevel`, so the pool goes through `string.Format` — a stray brace
throws. Her own system's `XpLevelUpLines` stays entirely warm and never mentions the
other bot; keep them apart. `/level` and the other bot share no code and no state — the comparison
lives only in her jealousy lines.

