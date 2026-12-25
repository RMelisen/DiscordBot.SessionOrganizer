# Personality — listening: two-step messages, follow-up memory, reply context, cards, streaks, facts, answer stats

Part of the personality subsystem: read `docs/agents/personality.md` (the index and the rules
that apply to all of it) first.

### Two-step messages — `ChatListening`

« syncs ? » then « t'es en quelle version ? »: the Discord twin of her Minecraft body's call and
answered windows (`minecraft-orders.md`, *An order can come in two steps*). One singleton, per (channel,
person), in memory, `ChatListening.Window` (60 s).

- **A call** is her name or tag and nothing else (`MessageCues.IsBareCall`, shared with
  `McTalkReader.IsBareCall`: « syncs ? », « hé syncs », a bare tag), marked on the talked-about and
  mention paths. That person's **next message only** is read as a reply to her, whatever it is.
- **An answer**: every line she sends through `ReplyWithTypingAsync` keeps her listening to the
  person she answered. Within the window, a message is heard only when it plainly asks her
  something: a specific intent `TryIntent` answers, not mean, and not one the room shares
  (`RoomIntents`: a laugh, « peut-être », « t'as raison », a goodbye), a shutdown threat, or a
  follow-up to that answer (below).
- **Never** a message said to someone else (a reply to another message, another person, a role or
  everyone tagged), nor while hushed (Papa excepted) or during a breakdown. The one tag let through
  is the person asked about: « et @Luca ? » (`FollowOnAsk.Names`), not « et toi @Luca ? ».
- **Read as a reply, not a mention** (`HandleReplyToBotAsync`): the mention pools speak of being
  tagged. With no message replied to, it reads no post context and no yes-or-no. The streak treats a
  follow-up like any reply: it counts only if it wears her patience.

### Follow-up memory — `FollowOn`

« et Luca ? », « et samedi ? », « pourquoi ? » right after one of her answers. Pure rules in
`Helpers/Personality/FollowOn` (`Read` the message, `Plan` the answer from what the last one was
about), the chat side in `ChatterService.FollowOn`, section 96 of the checks.

- **What she remembers is an `AnswerTopic`**, set where the answer is built (`IntentPick.Topic`) and
  passed to `ReplyWithTypingAsync`. **An answer sent with no topic forgets the last one**, on purpose:
  after a condolence, Papa's hurt, a card or an offer, « pourquoi ? » must not get a quip about an
  older subject. A new kind of answer that « et X ? » should follow sets its own; any other pick
  counts as `Other`, which only « pourquoi ? » follows (`TopicOf`).
- **Two memories.** Per person (`ChatListening`, 60 s), and per message of hers (`_topics`, the last
  300): a reply to one of her answers picks up from that one, however old and whoever asks. A reply to
  someone else never does. Named or tagged, someone she hasn't answered picks up from her last answer
  there (`ChatListening.Nearest`).
- **Without her name, only while nobody else has spoken** since her answer (`ChatListening.Heard`,
  every author but her), « et … » only with a « ? », and after numbers or a session only for a name
  she finds; two members share it, and she asks for a tag (`FollowOnWhoLines`). Otherwise the room is talking to itself.
- **Sides are stored as `<@id>`** when they mean the asker (`AnswerTopic.Side`): « moi » said later,
  by someone else, is someone else.
- **The answer is the full question's**: same builders, same verdicts (`OpinionPick`, `SidesPick`,
  `TryShip`…), so « et la pizza ? » and « t'en penses quoi de la pizza ? » can't disagree. Asked about
  what she already ruled on (« et LoL ? » after choosing Valo over LoL), she stands by it: a why.
- **A why never claims a fact**, and follows how she feels about the subject (`Verdicts.Feeling`). The
  storm, the power cut and the restart keep their solemn lines, however often it is asked. From the
  third in a row (`FollowOn.PatientWhys`) she tires of it, except with Papa.
- **Numbers and sessions are read off the gateway**, and only what `/recap` and the card already show
  everyone. Someone who declined and someone who said nothing get the same line.
- **Where it sits**: above the mood in the reply path (« et Quokka ? » asks about her rival, it isn't a
  roast's cue), after the hush and the breakdown everywhere. It wears no patience, but a conversation
  she ended stays ended. Counted as `follow:and` / `follow:why`.
- **`MessageCues.ReadFollowOn` gives way to any specific intent**: « et mon plynling ? » or « et si on
  jouait ? » already has its own answer. A new intent can take a follow-up over; section 96 says so.

### Reply context — `HerMessages`

A reply to one of her own posts is answered about that post (`ReplyContextLines`, keyed by
`ReplyContext`). Reached only for a non-mean reply that no specific intent caught, and never for
Papa, so each pool must also suit a « merci », a « bonjour » or an « ok ».

- **A greeting under the morning hello gets her bonjour back** (`BotResponses.MorningHelloGreetedPool`,
  by `HelloGreeter`): by day (`DayParts`), `MorningHelloGreetedLines`, and Papa, Tata and a chouchou
  their own twins (`Owner…`, `Tata…`, `Chouchou…MorningHelloGreetedLines`), always, no roll. This is
  the one context Papa is answered in. At night a « bonsoir » there gets her classic greetings
  (`GreetingPickAsync`, Papa his own), which follow the hour; so does any greeting anywhere else.
  Anything else under the hello gets `ReplyContextLines[MorningHello]`, where no line greets back. A
  « bonjour » to every reply was the misfire; checks section 58 holds the halves.
- **A reaction to the fun fact gets `FunFactReactionLines`** (« intéressant », « je savais pas »,
  « wow », « sérieux ? », « ah bon ? », 🤯: `MessageCues.ReactsToFact`, eight words at most), only
  under a hello that carries one (`MorningGreetingService.HasFunFact`; not the birthday's), never
  Papa. It outranks the intent fallbacks below and the plain hello pool, whose « T'as lu le fun
  fact ? » answered an « Intéressant » in the wild, and `Disbelief` (« sérieux ? » doubts the fact;
  Disbelief's lines deny something she never said). A greeting still gets her bonjour first. Counted
  as `context:MorningHello:fun-fact`. Its words are bare (« wow », « cool »), which is why it is read
  nowhere else.
  - **Its negation is its own, narrower than the mood's** (`_factNegators`): « non mais c'est fou »,
    « intéressant, non ? », « encore plus intéressant » are reactions, so « non » and « plus » don't
    cancel; « pas ouf », « moyennement intéressant », « intéressant ou pas » do, and « bof » or
    « mouais » anywhere does. « vraiment ? », « ah bon ? » count only as the whole message; « c'est
    vrai que… » is about her, not the fact.
- **Under the hello, the reply's intent comes first** (`ReplyContexts.YieldsToIntent`): a
  `Question`, `Sharing` or `LowEffort` gets that intent's lines, greeting or not, since the hello
  says nothing in particular. Every other post keeps its context line over those three
  (« j'arrive dans 5 min » under the late call is about the call).

- **`HerMessages`** (singleton) remembers what she posted on her own, by message id, bounded at 500
  and lost on restart by design. Each sender calls `Remember` right after its send: the welcome and
  rush line (`Welcome`), the late call (`SessionCall`), the recap (`SessionRecap`), the weekend poll
  card (`WeekendPoll`; not its result or dead line), the level-up embed (`LevelUp`), idle and
  self-correcting idle lines, the voice spectator and the kick lines (`Lonely`), the wake lines and
  the router return (`Wake`). A new proactive post that people answer gets its `Remember` line.
- **Some kinds need no memory.** The morning hello is recognised by its text
  (`MorningGreetingService.IsMorningHello`, the same first-line match its restart scan uses), so it
  survives a restart; her cards by their buttons (`Poll`, `Session`, `Tonight`, `Giveaway`; see
  *Under her cards*); any other slash-command result by its `InteractionMetadata` (`CommandResult`).
  The cards are checked before `CommandResult`: `/tonight` and `/giveaway` cards carry metadata too,
  and « le verdict est définitif » doesn't answer a « merci » under a giveaway.

### Late replies — `LateReply`

A reply to one of her messages written 6 h or more ago (`Helpers/Personality/LateReply.MinAge`)
gets, half the time (`LateReply.Chance`), `LateReplyLines` (Papa: `OwnerLateReplyLines`) with `{2}`
saying when she wrote it (« il y a 7 heures » the same Paris day, « hier », « il y a 3 jours », « la
semaine dernière », « il y a 2 semaines », « il y a des mois »). Counted as `late-reply`.

- **Only in place of a stock comeback**: it sits after every branch that answers something (intents,
  context, nice, greeting, sharing, questions, open answers) and before the reference roll, Tata's
  warmth and the comebacks. Never on an insult, which is roasted.
- **About her own old words, never the person's timing**: no « enfin », no « en retard » (checks
  section 47). Why they answer late is theirs, as with « ça faisait longtemps ».
- Every `{2}` reads with all the phrasings (« J'ai dit ça {2} », « C'était {2} », « commencée {2} »):
  never « de {2} » (« de hier »).

### Edited or deleted after she answered — `ReplyWatchService`

Every reply `ChatterService` sends (its `ReplyWithTypingAsync`) is watched for an hour
(`ReplyWatchService.Window`, in memory, 300 at most), with the text she answered and whether she read
it as mean (`MessageCues.IsMean`). `BotService` feeds it `MessageUpdated` and `MessageDeleted`.
She then rewrites her reply after 1.5–3.5 s: her old words struck through, line by line, and under
them one line (`EditReading.Struck`; just the new line past 2000 characters), mentions off.

| What happened (`EditReading.Read`) | Everyone | Papa |
|---|---|---|
| Deleted | `EditDeletedLines`: she read it, now she answers nothing | `OwnerEditLines` |
| Rewritten | `EditRewrittenLines`: suspicious | `OwnerEditLines` |
| Turned mean | `EditTurnedMeanLines`: pout or anger | `OwnerEditMeanLines`: hurt |
| Was mean, softened | `EditCoveredUpLines`: too late, she read it | `OwnerEditLines` |

- **Only a real change** (`EditReading.IsRealChange`, checks section 48): case, accents and spacing
  aside, a third of the text moved and at least 3 characters, or a negation or a yes/no appearing or
  going (« je viens » → « je viens pas »). A typo or a link preview loading (Discord reports it as an
  edit, same text) keeps the watch for the next edit. The mean reading turning either way always counts.
- **One rewrite per reply**: the watch is taken under the lock before anything is sent.
- Her old words are the line she meant (sticker marker stripped), not what a glitch made of it. The
  glitch's own restore could overwrite a rewrite landing in its few seconds: accepted, both are rare.
- Not during a breakdown in that channel. Only replies through `ChatterService`: the other services'
  answers (verdicts, cards, the 3 a.m. scolding) are not watched.

### Under her cards — `CardReplyService`

A reply under a poll, a vote, a session, `/tonight` or a giveaway card is usually not said to her:
people rally the room, say they voted, ask when it is, or answer in text. **The card is recognised
by its buttons' custom-ids** (`Helpers/Scheduling/CardRefs`: `poll:vote|close|tosession:{id}`,
`event:*:{id}`, `tonight:*:{id}`, `giveaway:enter|leave:{id}`), which carry the row's id, so it
survives a restart and needs no lookup. A card that lost its buttons (drawn, cancelled, started,
expired) is not recognised and reads like any reply. Renaming one of those custom-ids breaks this.

`MessageCues.ReadCardReply` (`MessageCues/MessageCues.Cards.cs`) reads `CardReplyIntent`, first match wins:

- **`Repost`**: « remonte-le », « republie », « re-poste », « bump », « reup », « up » (three words at
  most); « renvoie », « ramène », « remets », « rebalance », « redescends » only about the card (a
  pronoun next to them, the card named, or closing the reply: « ramène des chips », « remets la
  musique » are not; a noun after a possessive is someone's own, « remets ton vote »); a place verb
  with a place (« mets-le en bas », « remets-le à la fin »); buried (« on le voit plus », or the card
  named as « tout en haut », « noyé », « perdu », but not of a person: « je suis perdu avec ce
  sondage »). Never right after a subject (« tu remontes à quelle heure ? », « on remonte la pente »)
  or an auxiliary (« je l'ai remonté », « il a été remonté »: « remonté » reads « remonte »). A
  negator after cancels (« le remonte pas »), not before (« tu peux pas
  le remonter ? » asks). She replies, then `PostedCards` posts the card again at the bottom of the
  channel, so it is the last message.
- **`Rally`**: « votez », « faut voter », « venez », « bougez-vous », « personne a voté », « et
  vous ? » anywhere; the singular (« vote », « viens », « clique », « et toi ») and asking whether
  they did (« t'as voté ? », « tu viens ? », « t'es chaud ? ») only with another human tagged, and
  the imperatives never after « j' », « a », « le »… (`_notRallyAfter`: « voté » reads « vote »,
  « le vote » is a noun). Tags and nothing else (« @Luca @Sandra », « @Luca 👀 »), or a short
  question to someone tagged (« @Luca chaud ? », four words at most), point people at the card too.
  She names the tagged people who haven't answered the card (`CardRallyNamedLines`), says they all
  have (`CardRallyAllDoneLines`), or with nobody tagged quotes the count (`CardRallyLines`). One
  rally line per card every 5 minutes: three people urging the room get one backing, not a chorus.
- **`Done`**: « j'ai voté », « c'est fait », « c'est voté », « j'ai coché », « je me suis inscrit·e »,
  « on a tous voté », or bare « voté », « fait », « c'est bon », « voilà », a ✅ alone (bare only
  when nobody is tagged: « @Luca a voté » is about Luca). Checked against the card:
  `CardDoneSeenLines`, or `CardDoneLiarLines` while it is open.
- **`Status`**: « c'est quand ? », « qui vient ? », « on en est où ? », « qui a gagné ? », « y a
  combien de votes ? », « alors ? » alone; unasked only opening a reply of six words at most (« c'est
  quand », « qui vient ce soir »). Each phrase names the card's own business: no bare « quand »,
  « combien » or « quelle heure » (« il est quelle heure ? », « t'as fait combien de kills ? »), and
  « résultat » never as an opener (« résultat, je suis mort »). → `CardStatusLines`, `{2}` the card
  in words (poll: voters and the leader; session: time and `SessionRoster`; `/tonight`: chauds,
  peut-être, time; giveaway: entries and the draw).
- **`TextAnswer`**, not asked, ten words at most: « samedi pour moi », « je peux pas », « dispo »,
  « j'y serai », « compte sur moi », « ça me va », « moi », « pareil », « +1 », « go ». « chaud »
  is keen except after « fait », « est », « être » (the weather, « c'est chaud »); « je peux
  voter / cliquer… » asks. A day counts only among the words of a choice (« plutôt dimanche »,
  « samedi ou dimanche », « ça va ce soir »), never said in passing (« je dors chez Luca ce soir »,
  « à demain »). `CardTextAnsweredLines` if they clicked too, else `CardTextClickLines`.

**The same repost asked with no card replied to** (« syncs remonte le sondage », « @SYNCS remets la
session en bas », or under one of her other posts) goes through `MessageCues.ReadNamedRepost`: a
`Repost` as above **with the card named** (`sondage`/`vote`/`poll` → a poll, `session`/`tonight`/
`event` → a session or `/tonight`, `tirage`/`giveaway`/`concours`, `carte` → any). « remonte-le » or
« up » alone points at nothing outside a reply. `CardReplyService.TryRepostNamed` takes the newest
open card of that kind **in this channel only** (by message id) and answers as if it were a reply
under it; none there → `CardRepostNoneLines`. **Asked for every one** (`NamedRepost.All`: the noun
in the plural, « remonte les sondages », or « tout » / « tous » / « toutes » within two words of
the verb, « remonte tous les sondages », « remonte-les tous », « tu peux tout remonter », which alone
means any card), she brings back every open one there, oldest first so they keep their order,
after one `CardRepostAllLines` line (`{2}` the count); each card keeps its own 5-minute gate, and all
of them fresh → `CardRepostTooSoonLines`. « tout » as a determiner or adverb doesn't count
(« remonte tout le monde », « remets-le tout en bas »), nor « pour tous » far from the verb. Never from another channel: moving the weekend poll is the `/… list` menus'
job. On the name path it needs `AddressesHer` (« syncs a remonté le sondage » is news); on the
mention path it runs before Papa's branch and respects a « chut » for everyone else.

**`dotnet run --project tests/ProjectSYNCS.Checks -- --card-review`** lists the everyday sweeps'
messages that would read as a card reply; each must be one a card reply would really be.

Any intent but `Status` on a card that is over gets `CardClosedLines`. **It sits right after the
hush gate**, before the breakdown roll and the streak gate: someone rallying the room is not in a
conversation with her. A mean reply skips it and is roasted; a reply it doesn't read goes on down
the path, where the card's context line is the fallback. Papa gets the same as everyone (facts and
reposts are the same whoever asks). The DB read runs off the gateway handler; titles are sanitised
and everything goes out with mentions muted (the reply ping stays). Counted `card:<Intent>`.

**`PostedCards.RepostAsync`** (`Services/Scheduling/`) is the one repost path, shared with the
`/when list`, `/vote list`, `/schedule list` and `/giveaway list` menus (`scheduling.md`). Open to
anyone, like the menus; a repost that throws gives the 5-minute gate back.
- **NightLines are not registered**: `AmbientService` answers a reply to the 3 a.m. line itself,
  before `ChatterService` sees it.
- `Wake` replies are someone checking on her after a stop: one of the existential nerve's places.

### Conversation streaks — `ConversationStreak`

Per (channel, person), pure, self-locking like `CooldownGate`, in memory. It counts **what wears her
patience, not how much someone talks**: replies and mentions that are mean, or read as nothing or as
a low-effort word with nothing else to answer them (`ConversationStreak.Wears`). Real talk is free,
because a real question or a thanks shouldn't end in « conversation over »: a specific intent, a
generic question, news, a kind word, a greeting, a line about her own post, an answer to her question,
a character from her robot heart. A free message neither adds to the count nor keeps it alive. A gap
of more than `Gap` (3 min) between counted messages starts it again. Her name said untagged isn't
counted either (that path answers once and listens; see `people.md`).

- The **3rd** gets `StreakNudgeLines` whatever it would have got, **in the gate**, so every ending
  has had its warning. The **5th** gets `StreakEndLines` and closes the conversation for `Closed`
  (10 min): until then that person, in that channel, only gets a `StreakSulkReactions` emote, no
  words, free messages included.
- **`{2}` is how many of those messages, not how many messages**, so a line never says « d'affilée »
  or « de suite » (the Checks project pins it): they may have said something else in between, and
  people do count. **At most one nudge in four quotes the number**; the rest pout or hold the grudge.
- **Papa is never counted**, never nudged, never refused. Shutdown threats and « Inabot » are still
  answered while a conversation is closed: they come before the gate.

### Her records, quoted — fact lines

The fallback of both paths (a roast, or `Interrogations`), in a guild and never for Papa, rolls
`FactChance` (15 %) and claims a per-person `CooldownGate` (6 h). On a win:

- The read runs **off the gateway handler** (`Task.Run`): `BotService`'s fan-out awaits every
  handler in turn, and `RecapService.GetAsync(…, StatsPeriod.AllTime)` is several queries on the Pi.
  It opens its own scope, as a singleton must.
- `Helpers/Personality/ChatFacts.Pick` gathers every fact the numbers clearly show and draws one;
  `ChatFactLines` has a pool per `ChatFact`. `{2}`/`{3}` arrive as finished words (« 1 session » /
  « 3 sessions », « 14 h », a sanitised Plynling name), so no line agrees anything with them.
  **Every fact must be true**, like the fun facts.
- **The good-bot count is never quoted**, only hinted at: her treasure is never shown off
  (`docs/syncs-voice.md`). Bad-bot counts are the grudge list, and are.
- Sent with `AllowedMentions.None` (a Plynling name is hostile input). Nothing applies, or the read
  throws: the claim is released and the line it would have replaced goes out instead.

### Requests she acts on

Moved to `personality/requests.md`: everything she does when asked in chat (a session, a vote, a
reminder, teams, a sign-up, an undo, a payment, a game…).

### Messages she passes on — `Relay`

`ChatIntent.Relay` (`Helpers/Personality/Relay`, `ChatterService.TryRelay`), read first of all intents: « dis à @Luca que c'est un caca »,
« tu peux dire à @Luca qu'il est en retard ? », « répète à @Luca : t'as gagné », « dis à @Luca de venir »,
« préviens @Luca que… », « rappelle à @Luca que… » (with « à » only: « rappelle @Luca demain » is a reminder,
and « rappelle à @Luca de… » with a time is a reminder for Luca, above),
« dis bonjour à @Luca », « passe le bonjour à @Luca de ma part », « fais un coucou / envoie des bisous à
@Luca », « souhaite bonne nuit / un bon anniversaire à @Luca », « dis merci à @Luca ». « dit » counts as
« dis » (how it's typed); one target only (« à @A et @B » would need « vous dire »). The target is
a **tag**, never a name typed out; never a past tense (« j'ai dit à @Luca que… » tells). She delivers
it (`RelayLines`, `{2}` = the target's tag, `{3}` = the words as said, keeping their « que » / « qu' » / « de » / « d' », or
« : « … » » after a colon, so `{3}` always follows « dire » / « dise »; greetings in
`RelayGreetingLines`, `{3}` the greeting alone, inside « »). **Pings that one person only**
(`AllowedMentions` with that user id, nothing else, whatever the words tag) and sanitises the words:
she is nobody's way of mass-pinging. Words that read as mean (`Analyze` on the words alone) are
refused (`RelayRefusedLines`, the target shown muted): she won't carry an insult, and must not roast
the one who asked (Papa gets these too). Not to her, the asker, a bot or someone not tagged in the
message, and not when another person's tag opens the message (said to them). The same for
everyone; 300 characters read at most, 200 passed on, every pattern on a timeout. Not in game.
The words sit inside her own sentence rather than in a `MessageFormat.Quote` block: every line
names who sent them, which is what the blockquote is for elsewhere.

On her name path the relay is read before `AddressesHer` (the tag is who to tell, not who is
spoken to), when her name opens or closes the message; on a reply or a mention, like any intent.

### Answer stats — `/debug answers`

What people say to her, so the owner can see which intents to add or widen. Owner only, so absent
from `/help` and the README.

- **Every chat answer of `ChatterService` is counted** by path (`ChatPath`: reply, mention, name) and
  kind (`Helpers/Personality/AnswerKinds`): each intent, reply context and fact, the mood pools and
  fallbacks, streak nudge / end / sulk, shutdown, Inabot, rescue, breakdown. The ambient eggs
  (quoicoubeh, Tron) and the rival level-up line are not chat answers and aren't counted.
- **Kinds and paths are stored keys, so append-only.** The builders put an enum's *name* in the key
  (`intent:Love`), so `ChatIntent`, `ReplyContext` and `ChatFact` may be reordered, never renamed.
  A new kind needs nothing else: it shows up once it's counted. A fact line that falls back is counted
  as the line it replaced.
- **Totals + daily buckets** (`ChatAnswerStat` / `ChatAnswerDailyStat`, `ChatAnswerService`), the root
  pattern; GuildId 0 is DMs. **Counted in memory** (`ActivityCounter.CountAnswer`, from
  `ChatterService.Count` and `CardReplyService`) and written by `ActivityFlushService` every 5
  minutes (see admin): never a database write per answer, and a count can never cost one. The view
  lags by up to 5 minutes.
- **The examples are kept 30 rolling days** (`UnansweredExample` rows; rules in `UnansweredLog`): the
  messages whose answer `AnswerKinds.IsUnrecognised` (the plain fallbacks, and the fact and nudge
  lines standing in for one). Batched with the counts; the flush that writes them also prunes
  anything older — `Day` is an int, so the delete and
  the window run in SQL. **No author is kept**, at the owner's request: only what was said,
  whitespace collapsed, 200 characters at most. The examples view follows `period` (7 or 30 days;
  « depuis toujours » is the 30 kept).
- The view (`AnswerStatsCards`, static): one embed, a field per family, rows by count with the
  split by path, and *Pistes* (the unrecognised share per path, the intents never hit in the
  period). Every key on every path measures about 3,300 characters, under the 6000 cap; fields are cut
  at 900. The examples go out as a `.txt` file.
- **Ephemeral**, owner's eyes only, under an `OwnerReportLines` line (her reporting for duty to
  Papa). Sent with `AllowedMentions.None`.

