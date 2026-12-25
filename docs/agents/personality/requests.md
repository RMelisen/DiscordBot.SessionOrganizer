# Personality — requests she acts on: `ChatterService.Requests`, `ChatRequest`, `ChatOffers`

A `Request` for a session, a `/tonight` call, a vote, a reminder or teams (`personality/intents/asks.md`,
*Request*), or one acting on what exists (a session answer, their reminders, a session they
organise), a giveaway or a quiz question, an undo, the daily, a payment, a game, a vote or a `/when`, is answered with the thing, not a pointer to the command. It hooks into
`TryAnswerFromRecords`, so all three paths (reply, mention, name) get it, off the gateway handler.

- **`Helpers/Personality/ChatRequest` reads the details, pure** (checks section 50). The time is the
  run of words `SessionTime.Parse` / `ReminderTime.Parse` accept that says the most (date words, a
  number breaking ties, then the tightest); a run never ends on a filler (« à 18h la lessive » keeps
  « la »), needs a letter, `:` or `/` (« 3 équipes » is no hour), and a lone chat word FrenchDate also
  reads as a day (« jeu », « sam », « mer »…) isn't one. The title is what's left once the request's
  own words are stripped from both ends, rebuilt from the original spans. Never a date parser of its
  own: a misread is fixed in `FrenchDate`, with its check.
- **A vote reads a question before options** (`ChatRequest.ReadQuestion`): « pour savoir qui
  voudrait participer au défi créatif » is the title « Qui voudrait participer au défi créatif ? »
  with Participe / Ne participe pas, from the verb (`WhoAnswers`: participer, venir, jouer, dispo,
  chaud, partant, présent, inscrit); a wish with none of those (« qui veut une pizza ») is Moi / Pas
  moi; « qui sera là » is Présent / Absent; any other « qui » question gets no options (« qui est le
  meilleur ? » needs names). « si … » and « est-ce que … » turn direct with Oui / Non (« On joue
  samedi ? »), or, when an « ou » makes it a choice, with what it chooses between (`IfOptions`:
  « on joue à Valo ou à LoL ce soir » → Valo / LoL, the trailing date dropped); « ou pas » stays
  Oui / Non. « quel / quand / où / comment / à quoi… » and « ce que » (→ « Qu'est-ce que ») give the
  title only. After a colon, any question closed on « ? » is the title as written, unless it's a
  short list (« : Valorant, LoL ? »); a question before the colon titles the options after it.
  « oui ou non pour X » is Oui / Non titled X; « pour X » with no options titles the wizard.
  Without a colon the question needs an asking word before it (« savoir », « demander »,
  « sur »…): straight after the vote word « qui » is a relative (« un sondage qui dure 2 jours »).
  Her offer then names it (« le vote **…** »).
- **A session reads more than its name and time** (`Helpers/Personality/SessionDetails`, run before
  the date and title, blanking what it reads): places next to their noun or « max » (« à 5
  joueurs », « 6 max », a closing « pour 4 » — never a bare « à 5 », which may be an hour), a
  length after « pendant » / « durée » or as a range (« de 21h à 23h30 »: the start stays for the
  date), « pour / sur / de Nh » only up to 6 h (« pour 21h » is a time), every week (« chaque
  samedi », « tous les samedis », « hebdo »), and its kind by a word (film → Movie, resto, bowling…
  → Activity; a game is the default, never read). The name is capitalised, and its tail keeps the
  generic nouns (« escape game »). Her offer lists what she read (« (5 places, 3 h, chaque
  semaine) ») and the click puts it in the draft over the person's last choices.
- **Stripping never eats what was asked.** An article with a capital mid-sentence starts a name and
  stays (« Les Sims », « A Way Out »). A reminder's head ends at the link after its verb (« de »,
  « d' », « à », « que »): what follows is theirs even when it reuses the asking's words (« de pas
  écouter Ina », « de me coucher », « de rappeler Paul »), and its end strips only politeness.
- **What would show in public is offered, never done**: her line (`RequestActionLines[topic]`, Papa
  `OwnerRequestActionLines`, `{2}` what she read) and one button, `chatreq:session:{id}`,
  `chatreq:vote:{id}` or `chatreq:tonight:{id}`. The offer is in `ChatOffers` (singleton, in memory,
  an hour, gone on restart: the click then says so and names the command). **Only the asker may
  press** (`RequestNotYoursLines`, private). A click that opens a form reads the offer (`Open`); one that
  does the thing takes it (`Take`), so of two clicks one does it, and puts it back when it was refused or
  failed (`ChatRequestComponentHandler.RunAsync` is all of that).
- **Her answer is public, so no flow may edit it.** A component's `DeferAsync` is an *update* of the
  message it sits on, and a modal opened from it updates that message on submit. So the session click
  answers with a new private message (`DeferLoadingAsync` then the preview, or the time step, or a
  « Lui donner un nom » step whose modal opens from that private message), and the vote click with
  the vote's own private wizard message (the review step straight away when she read a title and two
  options). `/tonight`'s card is posted in the channel; her button then greys out (« Appel lancé »).
- **What stays private is done at once**: a reminder is saved (`/remindme`'s range and its 15-pending
  cap; « rappelle-moi demain 9h » with nothing to remind quotes the message's link) and her answer
  carries « Annuler » (`chatreq:remundo:{id}:{asker}`); teams are dealt in the asker's voice channel
  (`TeamCards.DrawAsync`, same card and « Remélanger »), or `TeamsNoVoiceLines`.
- **A reminder for someone else** (`Helpers/Personality/ChatRequest/ChatRequest.ReminderFor.cs`,
  checks section 50) **with a time**, said anywhere (« à 18h, rappelle à @Luca de… »). Verbs: « rappelle
  à X », « rappelle X de… » (without « à », only with a link straight after: « rappelle Paul demain »
  is calling Paul back), « préviens X », « réveille X », « fais penser à X de… », the noun (« mets /
  programme / fais un (petit) rappel pour X »: a typed name then needs what to remind, or « un rappel
  pour acheter du pain » is the asker's), behind « n'oublie pas de », « pense à », « tu pourras »,
  « j'aimerais que tu ». A time may also sit between the verb and X (« rappelle demain 9h à Luca
  de… »); a colon is a link (« à 18h : sortir le chien »); « et moi » / « moi et » adds the asker,
  as their own reminder. X is one of: up to five tags (« à @A, @B et @C », one reminder each, one « Annuler » for all,
  `chatreq:remundo:{id.id…}:{asker}`); « lui » / « -le » / « -la » in a reply, the replied message's
  author; or one to three typed words (a plain « @luca » typed without picking the tag counts),
  cut at a link, a time, « et » or politeness, and then followed
  by what to remind. Without a time it stays a relay (`Relay.Read` hands the timed shape over), and
  so does a « que » straight after X (« rappelle à @Luca que la game est à 21h » passes a message on
  now). Nobody: a pronoun, determiner, « tout le monde » or a time after the verb, or the asker
  reminded before it (« rappelle-moi de rappeler à Léa… » is theirs).
  - **The time may come first** (« dans 20 minutes rappelle-moi la pizza », `AsksReminderAfterItsTime`):
    nothing but words of a time before the asking, since « Luca m'a dit rappelle-moi demain » tells.
    « tu me rappelles dans 2h ? » needs its time (« tu me rappelles ton nom ? »); « rappelle-toi » never asks one.
  - **Reading it beats every topic**: `MessageCues.IsReminderForSomeone` (a timed reminder for someone,
    opening on the asking: `ReminderLead`, so « je vais rappeler à Luca… » tells) makes it a Request
    and a Reminder before anything else is read; and any request opening on a reminder verb is a
    Reminder (« rappelle-moi de voter ce soir » is no poll and no `/tonight`), except « préviens tout
    le monde… », an announcement.
  - **Typed names** go through `Helpers/Personality/MemberName` against the server's humans (nickname,
    display name, username, family nickname; accents, case and separators aside): a whole name
    (spaces aside), else a whole word of one, else a name or word cut short to three letters or more.
    The first tier with anyone wins, so « luca » is Luca even with a Lucas around; several in that tier
    is a conflict and she never guesses. Several words that match nobody are tried shorter (« Max
    Power » → « Max »). None or several → `ReminderForUnknownLines` / `ReminderForAmbiguousLines`
    asking for a tag.
  - Another bot gets `ReminderForBotLines`; her or the asker makes it the asker's own. Stored with
    `PersonalReminder.AskedById` (see scheduling), confirmed with `ReminderForSetLines` ({0} the
    people, muted) and « Annuler ».
- **Acting on what exists** (`ChatterService.Actions`, `Helpers/Personality/ChatActions`,
  `Helpers/Scheduling/SessionPick`, checks section 80), read in `ReadIntent` right after the
  reminder-for-someone test and counted under three appended `RequestTopic`s:
  - **`Signup`**: « inscris-moi (samedi) », « tu peux m'inscrire », « je m'inscris »,
    « désinscris-moi », « je me désinscris » are asks alone; « mets-moi en peut-être », « ajoute-moi
    à… », « retire-moi de… », « compte pas sur moi » need a session named; a statement (« je viens ce
    soir », « je viens pas samedi », « je peux pas ce soir », « je passe mon tour », « je serai de la
    partie ») needs that **and her name, and no « ? »**: under one of her posts about something
    else, or in passing, it's news, not an ask. « compte sur moi » needs a day or a session noun
    (« pour le gâteau » is none). A session is named by its noun, a day, an hour, « ce soir », or by
    a title after the verb (« ajoute-moi au valo », « je viens pas au valo »): then the read is
    `ByTitle` and the caller acts only if `SessionPick.Match` reports a title word matched (never
    the only-session fallback; « au groupe » names nothing). Pronouns and a few nouns (« pour toi »,
    « sur steam ») are never titles. Done at once through
    **`SessionAnswers`** (the card buttons' own rules, shared with `EventComponentHandler`), the card
    redrawn by `PostedCards`, her line linking it.
  - **`Reminders`** (their own and the ones they asked for someone): « mes rappels ? » sends
    `RemindCards.BuildListAsync` by DM; « annule / décale mon (dernier) rappel » picks it
    (`ChatActions.PickReminder`: the last set, the one sharing the most words, or the only one;
    then the one at the time or on the day the message names, « celui de 18h »; otherwise the list
    by DM); « annule tous mes rappels » cancels them all; « laisse tomber / plus besoin du rappel »,
    « t'as des rappels pour moi ? », « quels rappels j'ai ? » read too. A move reads
    `SessionPick.ReadMove` on the reminder's time (« à 19h » keeps its day, « de 10 min » shifts it),
    then any time `ReadReminder` finds. The only topic that also works in DMs.
  - **`SessionChange`**: « décale / avance / repousse la session (de samedi) à 22h | d'une heure »,
    « annule la session de ce soir », among the sessions the asker `CanManage`; by title too
    (« décale le valo de samedi à 22h »; a cancel by title needs a day: « annule le valo » could be
    anything), `ByTitle` as above, never a vote, a reminder or the like (`NotSession`).
  - **An infinitive is hers only when asked of her** (« tu peux décaler la session… », « tu peux
    annuler mon rappel ? ») or straight after her name: « on peut décaler la session à dimanche »
    is said to the others, « je vais annuler mon rappel » is news. Offered, never done:
    `chatreq:smove:{offer}` applies `SessionAnswers.MoveAsync` (the edit form's rules, time only;
    rights and state checked again at the click); `chatreq:scancel:{id}:{asker}` opens the card's own
    confirmation (`event:cancelyes`).
  - Which session (`SessionPick.Match`): the day the message names (Paris), then a title word said
    whole or by its first four letters (« valo »), else the only one coming. Several → « Laquelle ? »
    with up to five links; none → the topic's pointer line.
- **A giveaway and a quiz question are offered** (`ChatterService.Actions`): « lance un giveaway : un
  jeu Steam, 24h, 2 gagnants » from staff only (`ChatActions.ReadGiveaway`: the prize after « : » or
  « pour / de », the length rounded to `/giveaway create`'s nearest choice, an hour and one winner
  unsaid) → `chatreq:giveaway:{offer}`, staff checked again, the card posted where it was asked.
  « lance un quiz », « quiz ! », « une question de quiz ? », « on peut avoir un quiz ? » from anyone
  (`ChatActionKind.Quiz`, read with the actions so its phrasings are one list; never « comment
  faire un quiz ? », a `Help`) → `QuizMasterService.PostOnRequestAsync` checked first (no open
  round, not past the day's end or cap, two hours since the last) and again at the click
  (`chatreq:quiz:{asker}`); a question asked for takes one of the day's slots, so it can't farm
  rewards.
- **More asked in chat** (`ChatActions/ChatActions.Undo|Economy|Games|Polls.cs`, `ChatterService.Undo|
  Cailloux|Games|Polls.cs`, checks section 81), read with the actions and counted under six appended
  `RequestTopic`s. Tags fold to `tag{id}` words first (`ChatActions.FoldTags`), and a leading tag or
  « syncs » is an address, not the target.
  - **`Undo`**: « annule (ça) », « reviens en arrière », « ctrl z », « c'est pas ce que je voulais »,
    « tu t'es trompée », the whole message (« annule la réunion » is not). `ChatUndo` (singleton, in
    memory) keeps **each person's last action, ten minutes**: a session answer (`SessionAnswers.
    RestoreAsync` puts the previous one back, or removes them; the card's rules apply, so a session
    filled since is refused), reminders set (cancelled), cancelled (re-added if still ahead), moved
    (moved back), a vote cast from chat (the previous options back, under the poll lock). Replied
    under one of her answers, only that answer's action is taken back. An undo that throws leaves the action
    there to be asked again. Not undone: the daily, a
    payment, a game, an offer (its button is the confirmation). Works in DMs. `UndoneLines` + what,
    `NothingToUndoLines`.
  - **`Daily`**: « daily », « mon daily », « ma récompense du jour », « fais / claim mon daily »,
    « donne-moi ma récompense du jour », « je récupère mes cailloux du jour ». Private, so done at once, through
    `EarningService.DailyAsync` like `/daily`.
  - **`Pay`**: « donne 50 cailloux à @Luca », « paie @Luca 40 », « file-lui 20 cailloux » (a reply:
    « lui » is the replied author), a typed name through `MemberName` (« paie Luca 50 » only for the
    paying verbs), « fais un virement de… », « je veux donner… ». A bare number counts for « paie /
    paye / rembourse », a virement, a tag or « lui » (« donne 50 à @Luca », « file-lui 50 »); otherwise it
    needs « cailloux » (« envoie 2 messages à Luca » is not). « moi » is
    no target; « toi » (her) and themself are refused, with the minimum and the cap. **Offered**:
    `PayOfferLines` shows the tax and the total, green `chatreq:pay:{offer}` runs `PebbleService.
    PayAsync` (balance, cap and tax checked again), posts `EconomyCards.PayReply` publicly, muted.
  - **`Arcade`** (a game): « je (te) défie (@Luca) au morpion (pour 50) », « lance un puissance 4
    contre Luca », « duel contre @Luca », « tu veux jouer au morpion ? », « joue au morpion avec
    moi », « lance un qui a dit ça ». Games: duel (pierre-feuille-ciseaux), morpion, puissance 4,
    « qui a dit ça ». « on se fait un morpion ? » needs her name (said to the room otherwise). The
    game alone asked (« morpion ? », « un duel ! », « chifoumi ? ») is against her; « qui a dit ça ? »
    alone is a question about a message, so that game needs its article (« un qui a dit ça ? »). How a
    game works (« comment on joue au puissance 4 ? ») is never an invitation. No
    one named is against her. **Offered**: blurple `chatreq:arcade:{offer}`, handled in
    `ArcadeModule.Chat.cs`, which runs the command's own code (`StartDuelAsync`, `StartBoardAsync`,
    `StartQuoteAsync`), so stakes, balances and one game at a time are checked there; each says whether a
    game opened, and her button greys out only then.
  - **`Vote`**: « syncs je vote pizza », « mon vote c'est samedi », « vote LoL pour moi » (the
    statement needs her name: « je vote non » to the room is news). Against the guild's open polls
    (`Text` and `DateSlots`), through `Helpers/Scheduling/PollPick`: pieces split on « et / puis »,
    each must name exactly one option of the same poll (the label, a whole word of it, its first
    word from four letters; a date by day and hour, day, then hour). Several polls → `VoteWhichLines`
    with links; under a poll card only that one. **Done at once**, like a click (the vote is the
    person's own): under `SchedulingLocks.Polls`, `PollService.SetVotesAsync`, card redrawn, single
    choice moves the vote, undoable. **Under a poll's card no name is needed**: `ChatActions.
    ReadCardVote` (« samedi pour moi », « je vote pizza », « moi c'est Valo », « plutôt dimanche »,
    never the option alone) runs before `CardReplyService`; if it names that poll's options it is cast,
    otherwise the reply is read as any card reply. **Taking one back** (`ChatActions.ReadUnvote`: « retire /
    annule / enlève mon vote (pour X) », « je vote plus (pour X) ») is read as the same topic and goes
    first in `VoteAsync`: among the open polls they voted in (under a card, that one), the options
    named, or all their votes when only one poll has any; several → `VoteWhichLines`. Same lock,
    redraw and undo (`UnvoteLines`, `NoVoteToRemoveLines`).
  - **`Slots`** (a `/when`): « trouve un créneau pour un valo ce week-end », « lance un sondage de
    dates ». `ChatActions.ReadSlots`: the title after « pour » (`DefaultSlotTitle` otherwise); named
    days each with their hour (or the last hour said, the part of day, 21h); else a period
    (week-end Fri–Sun, next week, this week, the next 7 days). Under two slots → `SlotsWhenLines`.
    **Offered**: green `chatreq:when:{offer}` creates the poll with `PollSettings.Default` and posts
    its card where it was asked.
- **The leaderboard's top** is not a request: « qui est premier ? », « qui a le plus d'xp ? », « qui
  traîne le plus en vocal ce mois ? », « le top 3 ? » read as `MyStats` (`ChatActions.ReadTop`; never
  first person, never a game: « je suis où au classement », « premier au quiz »; after « premier » /
  « le meilleur » only the ranking, the server or a window, so « le premier arrivé », « le meilleur
  bot » are other questions; « qui mène ? », « qui a le plus haut niveau ? », « top 3 du mois ? »
  read too) and answer from
  `XpService.GetRankingAsync` with three medals (`TopLines`), and the asker's rank when below.
- **Snoozing one of her reminders** (`Helpers/Scheduling/ReminderSnooze`, hooked in
  `HandleReplyToBotAsync` after the card replies): a reply under her reminder (known by its
  « -# Demandé <t: » footer, the contract with `PersonalReminderService`) from the person it reminded
  (its leading tag; in a DM, whoever replies) that is only a time (« dans 10 min », « demain 9h »)
  (spelled ones too: « dans une demi-heure », « dans cinq minutes », and « dans 5 » as minutes) or a
  bare « plus tard » / « encore » / « snooze » (+10 min) saves the quoted text again as their own
  reminder, with « Annuler ». Stateless: it survives a restart.
- **Anything she can't do falls back to the pointer line** (`RequestLines`): no time she can read for a
  reminder, one out of range, too late for tonight, or a read that throws.
- These answers don't go through her reply watch (an edit of the request would strike through a line
  whose button still works) and count under `request:{topic}` in `/debug answers`.
