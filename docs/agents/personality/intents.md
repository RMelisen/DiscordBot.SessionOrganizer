# Personality — listening: intents

Part of the personality subsystem: read `docs/agents/personality.md` (the index and the rules
that apply to all of it) first.

This file holds what binds every intent: their order, where each is read, and how a message is read.
Each intent's own rules are in a topic file under `personality/intents/`: read this file, then
**only the topic you are changing**.

| Topic | Intents | File |
|---|---|---|
| Answers from her data and her commands | `Relay`, `Invite` / `Uninvite`, `Opinion`, `Ship`, `NextSession`, `MyStats`, `Roll`, `TakeSides`, `RateMe`, `ShouldI`, `Joke`, `FunFact`, `Blame`, `Help`, `AboutHer`, `Request` | `intents/asks.md` |
| The conversation itself | `DemandApology`, `ShutUp`, `Yes` / `No` and open answers, `DoYouLoveMe`, `RememberMe`, `AreYouUpset`, the retorts, `Scam`, `Down`, `Grief`, missing her, `AreYouThere`, `AnswerMe`, `Crush`, `Bored`, `Thanks`, `Disbelief`, `Maybe`, `AreYouABot`, `YouAreRight` / `YouAreWrong` | `intents/conversation.md` |
| Small talk and the catch-alls | `HowAreYou`, farewells and goodbyes (the clock, the week), « ça faisait longtemps », `Laughter`, `Question`, `Sharing`, `LowEffort`, her temperature | `intents/small-talk.md` |

## Listening — intents, reply context, streaks, facts

What makes her answer the message rather than its mood alone. Four pieces, all in `ChatterService`.

### Intents — `MessageCues.ReadIntent`

`ChatIntent`, read on messages aimed at her: `Relay`, `Grief`, `Love`, `DemandApology`, `Apology`, `ShutUp`, `DoYouLoveMe`,
`HowAreYou`, `AreYouThere`, `AnswerMe`, `WhoAreYou`, `RememberMe`, `MyStats`, `AboutHer`, `AreYouABot`, `AreYouUpset`, `WhatsYourProblem`, `Crush`,
`WhatAreYouDoing`, `Ship`, `TakeSides`, `Opinion`, `RateMe`, `Blame`, `NextSession`, `ShouldI`, `Roll`, `Joke`,
`FunFact`, `Uninvite`, `Invite`, `Help`, `Request`, `Down`, `Bored`, `Goodnight`, `Goodbye`, `Scam`, `Disbelief`, `Maybe`,
`Yes`, `No`, `YouDontKnowMe`, `BackAtYou`, `YouAreRight`, `YouAreWrong`,
`Thanks`, `Laughter` (the **specific** ones, which outrank a reply's context), then `Question`,
`Sharing` and `LowEffort` (which only catch what nothing more precise did). First match wins, in that order —
**the order is load-bearing**: `Grief` before all but the short messages (« mon chat est mort, je l'aimais »),
`DemandApology` before `Apology` (« dis pardon » holds « pardon »),
`MyStats` before `AboutHer` (« mon niveau » is theirs), `TakeSides` before `Opinion`, `NextSession`
before `ShouldI` (« on joue ce soir ou pas ? ») and `Request` (« tu peux me dire c'est quand la prochaine
session ? »), `Roll` before `Request` (« tu peux lancer un dé ? »), `AboutHer` before `Opinion` (« tu aimes quoi comme jeu ? » would rate
« quoi comme jeu »), `Love` before `Crush` (« t'es mon crush » declares), `Ship` before `Opinion`
(« tu penses quoi de @A et @B ? » asks about a pair) and before `Request` (« tu peux ship X et Y ? »),
`Love` and `Apology` before `DoYouLoveMe` (« je t'aime, tu m'aimes ? » declares, « désolé, tu m'en veux ? »
apologises), `WhoAreYou` before `RememberMe` (« c'est quoi ton nom » is hers),
`Bored` before `Maybe` (« je sais pas quoi faire »), `Joke` and `FunFact` before `Request` (« tu peux me
raconter une blague ? » wants the joke), `Invite` before `Request` (« tu peux venir jouer avec nous ? »),
`Relay` before everything (what is passed on is someone else's words, like a quote), `Down` before `Bored` and the farewells (« journée de merde, je
vais dormir » is the day, said), the farewells before `Thanks` (« merci, bonne
nuit » says goodnight), `Disbelief` before agreement and disagreement (« mais oui c'est ça », « mais
non, fais genre »), `Scam` before `Disbelief` (« mais c'est truqué » accuses), and agreement before `Thanks` (« je suis d'accord, merci » agrees; the politeness
says less). Pools: `IntentLines`, keyed by intent
(`Opinion`, `Ship`, `Help`, `AboutHer`, `Request`, `ShouldI`, `Blame`, `FunFact` and `Relay` have their own, in the topic files). Since the names are
stored keys for `/debug answers` (`intent:Thanks`), reorder freely, never rename.

**Minecraft reads chat with the same cues and answers from these same pools** (`minecraft.md`,
*Talk*), cleaned for the game by `McChat.Game`, which leaves out what only Discord can show. A line
written about tags, salons or a slash command simply isn't said in game; check what a pool keeps
with `dotnet run --project tests/ProjectSYNCS.Checks -- --mc-review`.

**Where each is read.** A reply to her: every intent. A mention: the specific ones and `Question`
(a bare tag is `Interrogations`). Her name said untagged: the specific ones only — she may not be
the one asked a question — save a `Question` plainly put to her (`MessageCues.AsksHerByName`: a « ? »,
her name opening it, past an « hé » or a « dis », or closing it, and « tu » / « t' » in it: « syncs tu es
de l'assemblée de Jodoigne ? »; not Papa's), answered after the name talk and the greeting — and only when `MessageCues.AddressesHer`: her name used at least once as
an address (not after « avec », « à », « la », « que », « c'est »…, and not the subject of a
third-person verb or « qui »: « syncs a posté le sondage », « c'est syncs qui gère ça ») and nobody
else tagged. « @Luca, discute avec Syncs quand tu peux » is said to Luca and gets a talked-about
line. A tag inside an `Opinion` or `Ship` subject doesn't count: « Syncs, tu penses quoi de @Luca ? »
asks her about Luca, and gets the verdict. A `Relay` opened or closed by her name is said to her
whatever it tags (`ChatterService.TryHandleTalkedAboutAsync` reads it before `AddressesHer`). A mean message reads no intent on any path
(a `Relay` excepted: the words are someone else's, and she refuses an insult herself; and
`MessageCues.IsMean` lets `Disbelief`, a `Down` or `Grief` said to nobody, `DoYouLoveMe` and `RateMe` through,
`intents/conversation.md`). A reply that is only a Discord sticker has no
text to read; it is answered as `LowEffort`, like an emote alone.

### Reading a message — every intent

- **A short message that means one thing said alone, and another inside a sentence, goes in
  `MessageCues.WholeMessage`** (`ReadWholeMessage`, read first of all): « c'est toi » (retort; « c'est toi
  qui organises » isn't), « je pars », « moi aussi », « pourquoi ». Three lists: whatever its
  punctuation (`_alone`), only asked (`_aloneAsked`), only said (`_aloneSaid`). An entry there can never
  take a longer message, so it is the safest place to teach her a new short one.
- **Phrases, not bare words**, like the mean side; every cue survives `TypedText.Words` (« t'es qui »
  is `t es qui`). Chat spellings are listed explicitly (« jtaime », « tes qui », « sava », « jvais
  dormir », English loans): squashing only collapses repeated letters, it doesn't restore a dropped
  apostrophe. Mentions, custom emotes and links are dropped first, or `<@id>` would count as a word.
  « œ » and « æ » are spelled out by the tokenizer (« cœur » is `coeur`): they have no
  decomposition, so accent-stripping alone left them in.
- **What isn't the message is dropped before reading.** Quoted speech (« … », "…", Discord's `>`
  lines) when something is said outside it: « il a écrit « je t'aime » à sa copine » declares nothing.
  Her name as an address at either end (`MessageCues.StripAddress`: « syncs, organise une
  session », « merci syncs »), so the rules on the first or last word see the message — not when the
  name is the subject (« syncs a raison »), except an order by name without a comma
  (`IsNameLedOrder`: « syncs organise un valo samedi 21h », « syncs lance un sondage… », a request
  after it, no « ? », no habit like « chaque » or « le samedi », no generic « les sessions »), which
  `AddressesHer` too; and « syncs » alone stays nothing (the talked-about line)
  while « syncs ? » is `AreYouThere`. `Opinion` and `ShipAsk` trim trailing emoji, emotes and
  « syncs » (`Opinion.TrimTail`), their patterns being anchored to the end; an opinion subject is
  never a bare joiner (« <@1> et <@2> » minus its edge tags is not « et »), nor one opening on a
  question word (« tu aimes qui comme perso ? » names nothing; « tu préfères quel jeu, X ou Y ? »
  drops the « quel jeu, » and compares X and Y).
- **Chat-reading patterns must stay fast on hostile text.** They run on whatever anyone sends, on
  the gateway task, so a slow match freezes the whole bot. `Opinion` and `ShipAsk` squeeze every
  whitespace run to one space first: patterns that put `\s+` next to `.+?` or
  `[\s,]+` backtracked for minutes on a 900-character run of spaces. `ShipAsk` reads nothing longer
  than `MaxLength` (200), and every `[GeneratedRegex]` in both carries `MatchTimeoutMs`, a timeout
  reading as "no question". A new pattern there takes the timeout too; the Checks project times
  hostile inputs.
- **Negators cancel**: around a declaration (« je t'aime pas », « je suis pas amoureux de toi »),
  just before an apology (« pas désolé », « c'est pas ma faute »). « plus que » after a phrase is the
  comparative, not a negation (« je t'aime plus que tout »). « Pardon ? » alone is a `Question`.
  « oups » and « je voulais pas » apologise only as a reply of three words at most (« oups j'ai raté
  le boss », « je voulais pas venir »).

### Papa

- **Papa has twins for twenty-eight intents** (`OwnerIntentLines`: ça va, tu fais quoi, je t'aime,
  pardon, bonne nuit, peut-être, t'es un bot, t'as raison, t'as tort, t'es là, réponds-moi, merci, je m'ennuie,
  t'as un crush, son âge et sa maison, fais genre, sa journée, un coup de mou, oui, non, tu m'aimes,
  tu te souviens de moi, t'es fâchée, excuse-toi, chut, je t'invite, on t'invite pas, un deuil) plus `OwnerRequestLines` (his requests and his help); an
  opinion, a ship, a yes-or-no, a blame, a joke, a fun fact, the schedule, his numbers, a roll, a
  side taken, a message to pass on and his own rating are the same for him as for anyone. Any other intent from him goes on to his usual pools; he never
  gets `Question` or `LowEffort`.
