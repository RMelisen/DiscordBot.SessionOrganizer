# Personality — intents: small talk and the catch-alls

Part of the personality subsystem: read `docs/agents/personality.md`, then
`docs/agents/personality/intents.md` (the order, where each intent is read, how a message is read)
first. Greetings and goodbyes, and the readings that catch what nothing more precise did.

- **`HowAreYou` needs a `?`** in the raw text (or a message opening on « comment »): « ça va,
  merci » is an answer. Every phrase must close the message or its own question (« ça va ? tu
  viens ce soir ? »), or be followed by one of `_askingFollowers` (« toi », « bien », « et »…) —
  `IsClosingAsk`: « ça va être long ? », « comment tu vas faire ? », « ça va ce soir ? » and
  « ça va pour demain ? » (does a plan work) are about something else. « cv », « tranquille »,
  « bien », « forme » count only opening a reply of three words at most, followers only after them
  (« tranquille et toi ? »; « on fait une partie tranquille ? » is about the game). A hello opening the
  message is skipped first (`SkipHello`: « slt cv ? », « wesh bien ? »), and once greeted a short one
  needs no `?` (« wsh cv », « salut ça va »; not « salut ça va bien merci »), nor one ending « ou
  quoi » (« ça va ou quoi »).
- **No answer to wishes** (« joyeux noël », « bonne année », « joyeux anniversaire »): the owner had them
  removed, so they get her usual lines. « c'est mon anniv » is news of theirs (`Sharing`).
- « bien et toi ? », « nickel et toi » ask it back (`IsFineAndYou`: only words of how they are before « et
  toi »); « et toi ? » alone stays a `Question`.
- **Farewells are short** (8 tokens at most), and « à plus » / « à toute » / « à tte » count only
  opening or closing the message, never after « y », « en », « il »… (« y en a plus », « il a toute
  la nuit »). « a+ » and « @+ » are read as « à plus » before tokenizing. `_closingGoodbyePhrases`
  count only closing the message: « bon, j'y vais » leaves, « j'y vais aussi samedi » doesn't, and
  « allez salut » leaves while « salut » alone is a hello. « je te laisse », « je dois partir », « il faut
  que je parte » close only (« je te laisse gagner », « il faut que je parte à 22h »). « nuit » alone is
  goodnight.
  Going to sleep (`_sleepPhrases`: « je vais dormir », « dodo »…) closes the message or a sentence
  (`SentenceBreaks`), or comes before `_sleepFollowers`: « je vais dormir, à demain » goes to bed,
  « je vais dormir chez Luca demain » and « je m'endors devant le film » don't. Wishing it
  (« bonne nuit », « dors bien ») counts anywhere, except « dors bien » after « tu » (a question).
- **Goodbyes follow the clock** (`BotResponses.ClockIntentLines`, asked before the usual pools by
  `TryIntent` and `McTalk`): `Goodbye` is not in `IntentLines` but in `GoodbyeLines`, a `TimedPool`
  (« bonne journée » by day, « bonne soirée » / « à demain » by evening), Papa's in
  `OwnerGoodbyeLines`. A `Goodnight` in broad daylight (`DayParts.IsDaylight`, 8:00–18:00) is a nap:
  `DaytimeGoodnightLines` / `OwnerDaytimeGoodnightLines`; before 8:00 it is just a late night.
- **Greetings and goodbyes know the week** (`BotResponses.Replies.Week`): at a `WeekMoment`
  (`Helpers/Core/DayPart.cs`: Monday morning until noon, Friday, Saturday and Sunday evenings, the
  weekend days; the small hours belong to the evening before) `WeekMomentChance` (25%) of them come
  from that moment's pool (`WeekGreetingLines`, `WeekGoodbyeLines`, Papa's `OwnerWeek…` twins). Every
  greeting goes through `BotResponses.GreetingLines` (Discord and `McTalk`), every goodbye through
  `ClockIntentLines`; never pick `Greetings.Now` directly. A share, not all: every Friday greeting
  saying « week-end » would read as a script. Each moment sits in one `DayPart`, so its lines greet
  like that half (checks section 45).
- **« Ça faisait longtemps »** (`ChatterService.GreetingPickAsync`, Discord only): every greeting she
  answers first asks whether that person was away three weeks or more (`Helpers/Personality/LongAbsence`,
  from their last `MemberDailyStat` day before today with XP, a reaction or a voice minute;
  `XpService.LastActiveDayBeforeAsync`). If so, `ReturningGreetings` (Papa: `OwnerReturningGreetings`)
  counted as `returning`. **Glad only, never how long or where they were**: nobody knows why someone
  was away, and a hard stretch is a reason too. She is happy, or pretends not to be and fails; Papa
  gets pure joy. Checks section 46 refuses a duration in those lines. Someone never seen is not back. The read is
  gated once a person a day (`ReturnCheckEvery`), so it never fires twice on the day they come
  back, and by the next look their last active day is that one. A restart can let it fire a
  second time that day; accepted. Someone active earlier today without greeting her still gets
  it on their first greeting: true enough.
- `Laughter` is the whole message or nearly (5 tokens at most): a laugh word (raw, shortened —
  « jpppp » is « jpp » — or squashed), a « haha »-run on the squashed token, villain laughs included
  (« bahaha », « bwahaha », « mouahaha », « muahaha », « mwahaha », « gnahaha »; four letters at least,
  so « bah » stays `LowEffort`), « hoho », 😂🤣😆😹💀😄😁🤭, the `GigaLaugh` emote (by id), or a phrase saying she was funny
  (« t'es trop drôle », « je suis pliée »), which that pool answers better than a plain compliment.
  No bare « je pleure »: it cries as often as it laughs.
- `Question` is a `?` with two words or more (or one that is no low-effort word: « pourquoi ? »,
  « vraiment ? »; « ok ? » stays `LowEffort`), or an unmarked question of three words or more opening
  on « pourquoi », « comment », « combien », « qui », « où », « est-ce », « c'est quand », « quelle
  heure », « tu sais si »… (`_questionOpenerPhrases`) — never a bare « quel » (« quel plaisir »), a bare
  « quand » (« quand tu veux ») or « ou alors » / « ou bien ».
- `Sharing` is someone telling her about their day: a first-person statement (« j'ai mangé de la
  soupe », « on a perdu la game », « hier je suis allé au ciné »), three to twenty words, no `?`, once
  opening fillers and openers are skipped (« bon », « du coup », « hier », « en vrai », « devine quoi »,
  « tu sais quoi »…). The subject is « je » / « j' » (SMS forms glued to the verb too: « jsors »,
  « jrentre »), « on » + a verb of what people do, « nous avons / sommes », or a possessive followed
  within three words by a verb (« mon chat a vomi », « ma sœur m'a offert un jeu » — not « mon avis
  c'est que… »: an opinion noun or « c'est » describes). Not after « je » + an opinion, a wish
  or « te » (« je pense », « je préfère », « je t'envoie le lien »), not « j'arrive », « j'y vais »,
  « j'en ai rien à faire », and never with « toi », « tu » or a question word in it (« je suis pas
  amoureux de toi » answers her, « on joue à quoi ce soir » proposes). « on s' » only as « on s'est ».
  Like `Question`, it comes after a reply's context (« j'ai joué tout l'après-midi » under the late
  call gets the late call's line; under a card, « j'ai voté pour samedi » never gets here, see
  `listening.md`, *Under her cards*). She is interested half the time (`IntentLines[Sharing]`) and « euh… ok ? » the other
  half (`SharingShrugLines`, `SharingInterestChance`); Papa always gets interest. Not read on her name.
- `LowEffort` is no letters at all (emotes, « ? », « ... ») or up to three words all from a short list
  (« ok », « ah bon », « bah oui », « d'accord »), or the whole message an acknowledgement past an « ah »
  or an « ok » (`_lowEffortPhrases`: « vu », « noté », « je vois », « tant pis », « c'est ouf »). Not
  an agreement (« ça marche », « comme tu veux »: that answers what she proposed) nor praise (« cool »:
  `IsBarePraise`, `cues.md`). It is not read on mentions: a bare tag is `Interrogations`' job.
- **« ça va ? » quotes her real temperature** half the time on the Pi (`HowAreYouTempLines`, `{2}` =
  `PiHealth.Celsius`), only below `PiHealth.HotMilli`: those lines call the number fine.
