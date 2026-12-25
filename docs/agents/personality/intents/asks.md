# Personality — intents: her data and her commands

Part of the personality subsystem: read `docs/agents/personality.md`, then
`docs/agents/personality/intents.md` (the order, where each intent is read, how a message is read)
first. Intents answered from her records, her commands or a message passed on.

- **`Relay`** (« dis à @Luca que… », « dis bonjour à @Luca »): she passes it on, pinging that one person
  only. See `listening.md`, *Messages she passes on*.
- **`Invite`** (« je t'invite », « t'es invitée », « viens jouer avec nous », « tu veux venir ? », « viens je
  t'attends ») and **`Uninvite`** (« on t'invite pas », « t'es pas invitée », « je te désinvite »,
  « personne t'invite », « on t'a pas invitée ? »): « t'invite » with a negator around it is the uninvitation
  (« plus tard » is no negator); « je t'invite à voter / à te calmer » urges (`_urgedVerbs`), and « t'invites
  qui ? » asks; the other invite
  phrases simply stop matching when negated. Twenty words at most. No bare « viens » (« viens voir »,
  and in game it's an order) and no « tu viens ce soir ? » (whether she'll be at the session, a
  `Question`). Touched and unable to come (no legs, a case in the attic, Minecraft the one game she
  plays); uninvited, petty: she organises every evening. Papa has twins for both. In `RoomIntents`:
  people invite each other. Not in game.
- **`Opinion`** (`Helpers/Personality/Opinion`): « t'en penses quoi de X ? », « ton avis sur X »,
  « X, t'en penses quoi ? », « tu aimes X ? » → `/rate`'s verdict on X (`Verdicts.Rate`, shared
  with the command, so chat and command agree), framed by `OpinionLines` (`{2}` = X, `{3}` = the
  verdict). « tu préfères X ou Y ? » → `PreferLines`, the side `Opinion.Prefers` ranks higher: fixed
  verdicts first (herself, Papa, then the ones she adores), the nemesis and the devil last, the rest
  by score, ties by the pair's hash — the same answer whichever side comes first. The subject is
  read on the raw text, so « de @Luca » keeps its mention; a mention at either edge (hers, on the
  mention path) is dropped when something is left. Sent with mentions muted (`QuotedMentions`): the
  reply ping stays, nothing quoted pings. The same for everyone, Papa included. « note X », « tu recommandes
  X ? », « que vaut X ? », « tu trouves X beau ? » ask it too, not « note bien l'heure », « note la recette » (writing
  down), nor « on s'en fiche de ton avis » (`ShutUp`).
- **`Ship`** (`Helpers/Personality/ShipAsk`, `ShipAskKind`) → `/ship`'s whole answer
  (`Verdicts.Ship`, shared with the command, so chat and command agree), muted mentions, the
  same for everyone, Papa included. « moi » is the asker and « toi » is her, as `/ship` reads them.
  Four kinds:
  - **`Pair`**: « ship X et Y », « le ship entre X et Y », « compatibilité entre X et Y », « love
    calculator X et Y », « tu me ship avec X ? », « X et Y, ça match ? », « Luca et moi on est
    compatibles ? », « X et Y en couple ? », « X et Y vont ensemble ? », « le couple X et Y » (only after
    « le » or opening the message), « Luca x Sandra ? » and « Luca ❤️ Sandra ? » (whole message, asked;
    no digit for the « x »), her opinion of two people (« tu penses quoi de @A et @B ? », « @A et @B,
    t'en penses quoi ? », « tu penses quoi de moi et Luca ? », « … ensemble ? »: one side tagged or
    « moi » / « toi » and the other person-like, else it stays an `Opinion` — « Minecraft et
    Fortnite », « moi et mes cheveux »), and two people tagged with a ship word and no « et » (« ship @A @B »: the
    last two distinct mentions). A leading « syncs », « est-ce que », « à ton avis »… is dropped. In
    `ShipChatLines`.
  - **`Us`**: « on irait bien ensemble ? », « on ferait un beau couple ? », « tu nous ship ? », « on va
    finir ensemble ? », « tu nous vois en couple ? », eight words at most. « on » is the person
    tagged, else the one replied to, else her (`ChatterService.OtherPerson`).
  - **`BestMatch`** / **`WorstMatch`**: « c'est qui mon âme sœur ? », « avec qui tu me ship ? »,
    « qui irait bien avec moi ? », « qui va m'épouser ? », « mon futur mari », « je vais finir avec
    qui ? » (closing only: « je finis avec qui en équipe ? » is a team), « trouve-moi l'âme sœur »,
    « mon pire ship », « avec qui je suis le moins compatible ? ». Every
    human on the server is scored through `Shipping.Ship` itself (`ShipMatch`), the highest or lowest
    wins, ties to the lowest id, so it is the answer `/ship` gives for that pair. In
    `ShipBestMatchLines` / `ShipWorstMatchLines`. Guild only.

  A random side is drawn from the server (`Verdicts.DrawSides`); in a DM there is no ship.
  **The guards are what keep it off gaming talk**: a side is three words at most and holds no subject
  pronoun (« toi et moi on joue ensemble ? » is not « toi » × « moi on joue »); plural
  « compatibles » only (« la manette et le PC c'est compatible ? »); no bare « ensemble », « ça
  marche » or « ça colle » (« vendredi et samedi ensemble ? », « samedi et dimanche, ça marche ? »);
  never « match » or « partenaire » for the server-wide search (« mon pire match » is a bad game,
  « trouve-moi un partenaire » a teammate); « on » forms need « bien », « compatibles » or « couple »
  (« on est ensemble ce soir ? »).
- **`NextSession`** (« c'est quand la prochaine session ? », « on joue ce soir ? », « qui vient ce soir ? »,
  « y a quoi de prévu ? »): asked only, a `?` or opening on « quand », « qui », « y a »…. Answered from
  the sessions themselves (`EventService.GetUpcomingOrRunningAsync`: not cancelled, not over), off the
  gateway handler like the records: the next one in `SessionNextLines` (`{2}` = « « Titre », <t:F> (<t:R>) »,
  `{3}` = `SessionRoster.Describe`, who said yes and how many « peut-être »), the one running in
  `SessionRunningLines`, none in `NoSessionLines`. Titles and names sanitised, mentions off. For
  everyone, Papa included; a DM or a failed read gets `IntentLines[NextSession]` (`/schedule list`).
  Never « la prochaine partie / game » (the game), never a proposal (« on lance une game ce soir ? »).
- **`MyStats`** (« je suis quel niveau ? », « j'ai combien de cailloux ? », « comment va mon plynling ? »,
  « mes stats ? »): their /recap numbers, all-time (`RecapService`), by `MyStatsTopic`, worded by
  `Helpers/Personality/MyStats` (`MyStatsLines[topic]`; no XP or no Plynling has its own pool). Asked only:
  a `?`, or a question word in the phrase; « mon niveau ? » only short and closing. « j'ai gagné 200
  cailloux » and « mon plynling a faim » tell (`Sharing`). Same read path and fallback as `NextSession`.
  The leaderboard's top is `MyStats` too (« qui est premier ? », « qui a le plus d'xp ? », « le top 3 ? »,
  `ChatActions.ReadTop`, read in `ReadIntent` before the other asks): three medals instead of their own
  numbers (`personality/requests.md`).
- **`Roll`** (« lance un dé », « 1d20 », « un jet de d20 », « jette deux dés à 20 faces », « un nombre
  entre 1 et 100 », « random entre 1 et 100 »):
  `Helpers/Personality/Dice`, the same for everyone and in game. « d20 » only rolled or nearly alone
  (« d4 » is Diablo), the die word only after a count and before nothing but a closer (« lance un dé de
  tes sorts »), « un nombre » never « le nombre » (« le nombre de joueurs »), and nothing told in the past
  (« j'ai lancé un dé »). Capped at 20 dice of 1000 faces; past that it's no roll.
- **`TakeSides`** (« qui a raison, moi ou @Luca ? », « tranche entre moi et Luca », « départage-nous »,
  « à ton avis, qui a raison ? », « dis-lui que j'ai raison »):
  `Helpers/Personality/TakeSides`, then `Opinion.Prefers` on the two sides, so Papa wins every argument
  and Quokka none (`TakeSidesLines`, muted). One side only: the asker against whoever is tagged or
  replied to; nobody there, she asks against whom (`IntentLines[TakeSides]`). Not in game.
- **`RateMe`** (« note-moi », « je vaux combien ? », « je suis beau ? », « tu me trouves comment ? »):
  `/rate`'s verdict on « moi » (`RateMeLines`), so Papa and Tata get their fixed verdicts. The adjective
  closing and asked only; « je suis nul ? » stays `Down`.
- **`ShouldI`** → `/yesno`'s coin flip and its `YesLines` / `NoLines`, the same for everyone: « je
  devrais… ? », « je l'achète ? », « j'y vais ou pas ? », asked only and never with an open question word
  (« je lui dis quoi ? »). « X ou Y ? » with nothing else (`MessageCues.ReadChoice`: « Valo ou LoL ? »,
  « je joue ou je dors ? », « pile ou face ») flips between the sides, quoted as written, in
  `ChoiceLines`. Each side is one to four words; not « … ou pas / quoi ? », not a side opening on « tu »
  or a question word (« tu dors ou quoi », « c'est vrai ou faux ? »).
  Without a « ? », one word against one word (« valo ou lol »), never a day, a number or « plus ou moins »,
  which answer her; « j'hésite entre X et Y » and « je prends quoi, X ou Y ? » are choices too. A vote
  written as its title (« petit sondage pizza ou burger ? ») is a `Request`, read first. « tu préfères X ou Y ? » stays an
  `Opinion`, read first. A pick among more (`Helpers/Personality/ChoiceList`, read early in
  `ReadIntent` so tags survive and « tirage au sort » isn't a giveaway): « choisis / tire au sort /
  pioche / désigne entre X, Y et Z » (two options are enough after the verb, tags allowed:
  « tire au sort entre @A et @B »; « tu choisis quoi entre X et Y ? »), a list after a colon whose
  head picks or asks which (« choisis : X, Y ou Z », « on joue à quoi : X, Y ou Z ? », never with a
  vote word: « fais un sondage : … » is a vote), or a bare « X, Y ou Z ? » (three or more). Options of up to five
  words, none repeated, none opening on a pronoun, none holding a question word, never « moi » /
  « toi » (that's `TakeSides`); « tranche / départage entre » stays `TakeSides`. Answered with
  `ChoiceManyLines` ({3} the others, already quoted).
- **`Joke`** (« raconte une blague », « fais-moi rire », « une blague ? ») → `IntentLines[Joke]`, the
  same for everyone; never a bare « blague » (« c'est une blague ? », « sans blague »). **`FunFact`**
  (« un fun fact ? », « apprends-moi un truc », « dis-moi un truc » closing) → `MorningFunFacts`.
- **`Blame`** (« c'est la faute de qui ? », « c'est qui le coupable ? ») → `/blame`'s draw among the
  humans in the asker's voice call, and its pools with `{0}` moved to `{2}`. A roll on Papa can't be
  edited away in chat, so it goes out as one of the dodge lines that strike his name through
  (`~~…~~`); keep at least one of those in each dodge pool. Guild only.
- **`Help`**: « comment ça marche ? », « tu sais faire quoi ? », « aide-moi », « help »; « je suis
  perdu », « comment on fait », « je comprends rien » only closing a message of six words at most
  (« je suis perdu dans le donjon », « comment on fait pour battre ce boss » are the game, « … qu'il
  m'a dit, je comprends rien » is about someone else). No « j'ai rien compris »: one message, not how
  she works. « comment on fait / je fais / lancer / mettre… » anywhere, but only with one of her
  features named (`_featureWords`: sondage, rappel, session, giveaway, quiz, commandes) — never the
  wider request topics, whose « partie », « raid », « équipe » are the game (« comment on fait pour
  finir le raid ? »). `HelpLines`, `{2}` = the
  command for the topic the message names (`MessageCues.ReadTopic` → `HelpCommands`: like
  `RequestCommands`, but the quiz points at its leaderboard, which anyone can open), `/help` when
  none. A request that names a topic stays a `Request` (« tu peux m'aider à lancer un sondage ? »).
  « c'est quoi un plynling », « comment on gagne des cailloux ? » (`AsksAboutAThing`: only what the server
  has and nothing else does) are Help too. Papa gets `OwnerRequestLines` with the same `{2}`.
- **`AboutHer`**: her age, birthday, home and favourites (`HerTopic`, `MessageCues.ReadHerTopic`;
  « ton X préféré » is a possessive then « préféré » within three words; « t'aimes quel X »,
  « tu préfères quoi comme X », hobbies, passions and loisirs are favourites too — read before
  `Opinion`, which would rate « quel jeu »; « tu préfères quel X » stays out, it's `PreferLines`).
  `AboutHerLines[topic]`;
  the age is `{2}` = days since her first commit (`MorningGreeting.DaysOld`). The lore stays hinted
  (`docs/syncs-voice.md`): a date, never « anniversaire » in her mouth; favourites lying around.
  **Her version** (`HerTopic.Version`: « t'es en quelle version ? », « c'est quoi ta version ? »,
  « t'es à jour ? ») has `{2}` = `AppInfo.Version`, and is the one topic Papa gets the number for too
  (`OwnerVersionLines`: he asks to check a deploy). Read first, and only closing the message or its
  question, or before `_versionFollowers` (« syncs », « actuellement »…): « t'es en quelle version de
  Minecraft ? », « ta version des faits » are something else.
- **`Request`**: a marker (« tu peux », « stp »…, not followed by a negator) or an imperative
  opening the message (« organise », « lance »…), then `MessageCues.ReadRequestTopic` names what for
  (`RequestTopic`: session, tonight, poll, reminder, teams, giveaway, quiz, moderation, other, and the
  actions: signup, reminders, session change, undo, daily, vote, slots, pay, arcade).
  **Without a topic word**, a session verb (`_sessionVerbs`: « organise », « lance », « programme »…,
  never « fais ») with a day or a time is a Session (« lance un valo samedi »), and so is a proposal said
  to her (`_sessionProposals`: « on se fait », « ça vous dit »…) with one, except for tonight (« on lance
  une game ce soir ? » is an invitation, a Question), with « quoi » (« on fait quoi samedi ? ») or with
  « ou » (a choice). « Une date » is `ChatRequest.HasWhen`: the same readers as `/schedule create`.
  « fais-moi penser à » is a Reminder. **Session, Tonight, Poll, Reminder, Teams and the actions are acted on**
  (`personality/requests.md`, *Requests she acts on*); the others get
  `RequestLines[topic]`, which points at the command, and so does an action that can't be done (no
  readable reminder time, too late for tonight); « ce soir » wins over « session » (`/tonight`'s job);
  a message opening on asking for a vote (`VoteLead`: « lance un vote… », « tu peux faire un petit
  sondage… ») is a Poll whatever it's about (« … qui veut ban Luca », « … pour ce soir »), since the
  topics are read in a fixed order and moderation and tonight come first;
  moderation is her mute-rights grievance. Papa gets `OwnerRequestLines` with the command as `{2}`
  (`RequestCommands`). An imperative without a topic is no request (« fais gaffe »). Markers that
  carry their own « pas » are listed whole (« tu veux pas… », « tu pourrais pas… »), since the
  negator check would otherwise cancel them. A marker right after « quand », « si », « que »,
  « comme » is a condition, not a request (« quand tu peux », « dès que tu peux »). No « réveille » imperative: « réveille-toi » is said to her.
