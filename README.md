# Project S.Y.N.C.S.

**S**chedule **Y**our **N**ights & **C**oordinate the **S**quads — a Discord bot for
planning gaming sessions, activities and movie nights, and letting people sign up
in one click. It also keeps score: XP and levels, emote and verdict leaderboards, a
wall of shame, and a pop quiz. The bot's user-facing language is French.

**Members' guide (in French): <https://rmelisen.github.io/DiscordBot.SessionOrganizer/>** —
sources in [`guide/`](guide/), linked from `/help`.

- [Commands](#commands)
- [Sessions](#sessions) · [Polls & votes](#polls--votes) · [Giveaways](#giveaways) · [Game nights & tools](#game-nights--tools)
- [Levels & XP](#levels--xp) · [Leaderboards & stats](#leaderboards--stats) · [Wall of shame](#wall-of-shame) · [Pop quiz](#pop-quiz) · [Plynlings](#plynlings) · [The garden](#the-garden) · [Arcade](#arcade)
- [Staff & owner](#staff--owner) · [Personality](#personality)
- [Tech stack](#tech-stack) · [Project layout](#project-layout) · [Configuration](#configuration) · [Running locally](#running-locally) · [Deployment](#deployment)

## Commands

| Command | What it does | Who |
| --- | --- | --- |
| `/schedule create · list · edit · cancel` | Plan and manage sessions | everyone |
| `/when create · list · delete` | Vote on time slots | everyone |
| `/vote create · list · delete` | Vote on free-text options | everyone |
| `/giveaway create · list · delete` | Prize draws | staff (`delete`: organiser or staff) |
| `/level [user]` | Your card: level, rank, progress, badges (« Succès » button) | everyone |
| `/recap [user]` | Your recap over 7 days, 30 days or all time | everyone |
| `/leaderboard` | Server ranking — six views (Plynlings included), three windows | everyone |
| `/emotestats` | Most-used emotes | everyone |
| `/goodbot` | Who praised or scolded the bot | everyone |
| `/yesno [question]` | A coin flip, delivered with conviction | everyone |
| `/rate <thing>` | A score out of 10, the same every time | everyone |
| `/ship <a> <b>` | How well two things go together, out of 100 | everyone |
| `/blame` | Whose fault it is, among the people in voice | everyone |
| `/minecraft help · status · where · inventory · stats` | Her Minecraft manual, and what she's doing and has done on the server | everyone |
| `/minecraft link · invite` | Link your in-game name (a code whispered to her), then bring her onto the server for an hour | everyone (`invite`: linked) |
| `/wouldyourather` | A two-button dilemma, revealed after 10 minutes | everyone |
| `/confess <texte>` | An anonymous, numbered confession in the confessions channel | everyone |
| `/tonight` | Who's up tonight — becomes a session once enough people are in | everyone |
| `/teams` | Split a voice channel into teams | everyone |
| `/remindme · /reminders` | A reminder by DM later; list or cancel yours | everyone |
| `/arcade duel · heist · race · crash · blackjack · bomb · quote · temperature · guess · puissance4 · morpion · lottery` | Her games, mostly for cailloux | everyone |
| `/shame` | The wall of shame | everyone |
| `/quiz leaderboard` | Who wins her pop quiz | everyone |
| `/plynling adopt · view · list · journal · relations · play · visit · passion · forage · train · wardrobe · freeze · thaw · abandon · graveyard · help` | Adopt and look after a Plynling (feed and pet it from its card). `/pl` is a shortcut for every one of them | everyone |
| `/inventory view · collection · shop · cosmetics · give · trade · sell` | Your items: pantry, collection, cosmetics, harvests, swaps | everyone |
| `/garden view [user]` | Your garden (or someone's): sow, harvest, buy and enlarge plots, give a neighbour a hand | everyone |
| `/garden stats [user]` | A garden's history: harvests and quantities per crop, value, spending, balance, neighbours | everyone |
| `/work · /balance · /pay` | Earn cailloux; see your balance (and switch on a DM for when `/work` is ready, or a morning DM for `/daily`); give cailloux to someone (10 % tax) | everyone |
| `/daily` | A daily reward that grows with each day in a row (up to 100 cailloux, sometimes an item); a missed day starts over | everyone |
| `/bribe favourite · shame` | Pay her off: 24 h as her favourite, or one `/shame` hit erased (100 cailloux, doubling with each bribe in the same week) | everyone |
| `/shoutout bid · status` | Bid for a dedication in tomorrow's morning hello (bids close at 20:00; an outbid bid is refunded) | everyone |
| `/jar give · status` | Pour cailloux into the server's jar; each goal reached unlocks a reward for everyone | everyone |
| `;pl · ;pl @someone · ;pl visit @someone · ;forage [place] · ;work · ;daily` | Typed shortcuts, sent as a plain message: your card (or someone's), a visit, a forage (`;forage riviere`), a shift, the daily reward. `;pl forage`, `;pl work` and `;pl daily` work too, `;visit @someone` is `;pl visit`, and SYNCS's name stands for her tag (`;visit syncs`) | everyone |
| `/shame user:@someone` | Put someone on it | staff |
| `/config` | Per-server settings, no redeploy | staff |
| `/admin xp add · remove` | Manual XP adjustment | staff |
| `/admin pebble add · remove` | Manual cailloux adjustment | staff |
| `/admin stats` | The server's economy at a glance | staff |
| `/admin dashboard` | The economy day by day: flows, activity, finds | staff |
| `/report sessions · polls · community · syncs · activity · commands · incidents · quiz · plynlings · emotes · sleeping · minecraft` | Her reports: attendance, polls and `/tonight`, the server's life, her own health, peak hours and channels, her commands and who uses them, what went wrong, the quiz, the Plynlings, the emotes, members gone quiet, her evenings in Minecraft | staff |
| `/report help` | What each report shows | staff |
| `/admin warn · warnings · unwarn` | Formal warnings, sent to the person by DM | staff |
| `/admin mute · unmute` | Discord timeout, saying what's missing when it can't | staff |
| `/admin plynling rename · resurrect · passion-reset · cure`, `/plynling freeze/thaw user:` | Manage someone's Plynling | staff |
| `/debug tell · dm · absent` | Speak through the bot; flag yourself away | owner |
| `/debug message delete · react`, `/debug confession` | Delete one of her messages or make her react to one, by link; see who wrote a confession | owner |
| `/debug garden show · ripen · level · helps · reset` | Garden test tools: raw numbers, ripen every crop now, set a garden level, forget today's helps, wipe a garden | owner |
| `/debug silence` | Silence mode: she only answers commands, nothing on her own initiative | owner |
| `/debug quiz` | Post or close a pop quiz, or crown the week, now (tests) | owner |
| `/debug quokka` | Make Quokka show up in the bots channel now (tests) | owner |
| `/debug minecraft` | Her state on the Minecraft server (with her body's last log lines), everything she carries, or what her body is doing right now and how its process copes; send her in / take her out now, or allow / forbid her joining at all | owner |
| `/health` | Her check-up: the Pi's temperature and power, her memory, the Discord connection, storage, the outage log | everyone |
| `/help` | In-Discord usage guide: commands, cailloux & items, how-tos | everyone |

"Staff" means Administrator or Manage Server, the bot's owner, or a configured
moderator role. Staff-only commands are visible to everyone but refuse politely.

## Features

### Sessions

- **`/schedule create`** — in one line: `title` and `when` (« samedi 21h », « 25/12 20:30 »,
  « demain », « ce soir », previewed as you type) post the card at once; `category`, `places`,
  `duration`, `voice` (the session's voice channel) and `description` are optional. Without a
  title and a time, a private form asks for the name and the date at once (the one-click times
  are behind « Changer l'heure »), then shows the real card as a preview: category,
  places, duration, voice channel and « Chaque semaine » are picked there, it warns when another
  session overlaps, and « Publier » posts it. It starts from the person's last choices.
- **Weekly sessions** — `weekly:True` repeats the session every week, same day, same time (Paris
  time, across the changes of time); each one is posted three days ahead and is an ordinary
  session you can edit or cancel on its own. « Arrêter la série » stops it.
- **`/schedule list`** — the server's active sessions and weekly series; lets you republish a card
  into the current channel.
- **`/schedule edit <id>` · `/schedule cancel <id>`** — for sessions you organized, with the id
  autocompleted. Cancelling asks for confirmation and notifies signed-up participants by DM.
- Session cards show the date, length, voice channel, description and roster with a fill bar,
  and carry **Join / Maybe / Decline** (until the start) plus **Gérer**, a private panel for the
  organizer and staff: edit (name, date, places, length, description), cancel, republish, remove
  the Discord event, stop a weekly series.
- **Native Discord events** — the organizer can link a session to a real entry in
  the server's *Events* tab; it stays in sync (time, title, location, participants)
  and is removed when the session is cancelled.
- **Lifecycle** — at start time a card flips to **🔴 In progress** (buttons
  disabled), then to **✅ Finished** at the end of its length (2 h by default).
- **Reminders** — signed-up participants get a DM before the session starts, with the organizer,
  the voice channel and a link to the card. About an hour
  before, whoever is still on **Maybe** gets a DM asking them to pick a side (only while the
  session has room).
- **Waiting list** — when a capped session is full, **Maybe** is the waiting list: as soon as a
  place opens (someone leaves, or the organizer raises the cap), every « peut-être » gets a DM with
  the card's link, and the first to click **Join** takes it.
- **Roll call** — for a *Game* or *Movie* session, she watches who turns up in voice. Ten
  minutes in, she pings the people who signed up and aren't there yet (once someone is); when
  the group scatters she posts the tally — who came, who was late, and how many never showed
  (a count, no names). She's usually first in voice herself, a couple of minutes before the
  start, and while the session runs its title shows under the voice channel's name.

### Polls & votes

- **`/when create`** — propose several time slots (up to 10, typed in one go as « ven 21h, sam
  21h » or added one by one); everyone votes for *all* the slots that work for them. The
  most-voted slot is highlighted on close and can be turned directly into a session, with everyone
  who voted for that slot signed up as « peut-être »; the closed card then links to it.
- **`/vote create`** — same idea with free-text options (games, movies, …), one per line, or
  typed in one go as `title` and `options` (« Valorant, Among Us »).
- Both take a length (2 days by default), **single choice** and **anonymous** (counts, never
  names). Cards show a bar and a percentage per option, and **Mes votes** shows yours. **Gérer**
  lets the organizer close, rename, extend, or add and remove options.
- **`/when list` · `/vote list`** — list and republish active polls/votes.
- **`/when delete <id>` · `/vote delete <id>`** — delete one you created, with the id autocompleted.
- Polls and votes **close on their own** at the time on their card, and she replies under it with
  the result, pinging the organizer; for a time slot, her reply carries the button that turns it
  into a session.
- **Weekend poll** — every Wednesday evening she posts her own poll for Friday, Saturday and
  Sunday at 21:00, unless a session (or a weekly one) is already planned that weekend or someone's
  poll is still open. When it closes with one clear winner (at least two votes), she creates the
  session herself (staff can edit it), with its voters as « peut-être ». Otherwise she announces
  the winning evening(s), and anyone who voted for one can turn it into a session.
- **Replying under a card** (a poll, a vote, a session, `/tonight`, a giveaway) — she answers
  about that card: she backs up whoever tells the others to vote, naming the people they tagged
  who still haven't clicked; checks a « j'ai voté » against the card; says how it stands when
  asked « c'est quand ? » or « qui vient ? »; reminds anyone who answers in text that only the
  buttons count; and on « remonte-le » or « up » she posts the card again at the bottom of the
  channel.

### Giveaways

- **`/giveaway create`** (staff only) — a prize, a duration from a fixed list (10 minutes to
  7 days), and optionally a description and a winner count (1 by default, 10 max).
- The card carries **Participer / Ne plus participer** buttons and lists the
  entrants — capped at 20 names with the rest summarised, since an embed field holds
  1024 characters and a giveaway draws a bigger crowd than a session.
- A **1-minute sweep** draws the winners at random when time is up, closes the card
  and announces the result in the bot's own voice, pinging the winners (users only —
  never roles or `@everyone`). The end time is an absolute instant, so a restart loses
  nothing and anything that came due while the bot was down is drawn on the next pass.

### Game nights & tools

- **`/tonight [game] [time] [minimum]`** — a lighter call than a session: « qui est chaud ce
  soir ? » (21:00 by default). People answer **Chaud / Peut-être / Pas ce soir**. When enough are in
  (4 by default) she pings them once, and the organizer (or staff) can click **Créer la session** to
  turn it into a real session, with everyone already signed up. One open call per server at a
  time; it closes at midnight.
- **`/teams [teams] [channel] [mode]`** — splits a voice channel (yours by default) into 2 to 4
  teams, at random or **balanced** by level (the most even of many random deals, so a reshuffle
  still changes the teams). **Remélanger** draws again from whoever is in voice now.
- **`/remindme when what`** — a reminder by DM, in her voice: `10m`, `dans 2h`, `dans 1h30`, `3j`,
  `21h30`, `demain 9h`, `ce soir 9h` (21:00), `samedi 14h`, `25/12 10:00`… (« 21h » alone is a time; a duration in hours
  needs « dans »). Up to 60 days ahead, 15 pending at most. If your DMs are closed she pings you
  in the channel where you asked. **`/reminders`** lists yours and cancels one.
- **`/rate thing`** — a score out of 10, hashed from the text: the same thing always gets the same
  score, whoever asks. A few names get a verdict of their own.
- **`/ship a b`** — how well two things go together, out of 100: people, games, food. Hashed like
  `/rate`, so the same pair always gets the same score, in either order, with a couple's name when
  it's an ordinary pair. Some pairs get a verdict of their own, especially when she's one of them.
  `@random` (or `au hasard`) on either side, or leaving `b` empty, draws someone from the server.
- **`/blame [what] [channel]`** — whose fault it is, drawn from the people in a voice channel
  (yours by default). Quokka is always a suspect, even when he isn't there.
- **`/wouldyourather [a] [b]`** — a « tu préfères… » with two buttons: one of her dilemmas, or your
  own two options. Votes stay hidden for 10 minutes, then she reveals the split, who chose what,
  and her own pick. Open dilemmas don't survive a restart.
- **`/confess texte`** — an anonymous confession: she posts it, numbered, in the channel set with
  `/config confess-channel`, and only you see the confirmation. One every 10 minutes per person.
  Mentions never ping. The owner alone can look up who wrote one, to deal with abuse.
- **Free Steam games** — every 3 hours she checks Steam for paid games at 100 % off (yours to keep,
  not free weekends, free-to-play or DLC) and posts each new one, with its normal price and a link,
  in the channel set with `/config freegames-channel`.

### Minecraft

She plays Minecraft with you: a real player on the server (Java Edition, offline mode), named
`SYNCS` by default.

- **She joins on her own** when at least 4 players are on the server, or when the owner is. She
  checks every minute, from the server's status (nothing to install on the server).
- **She leaves** once 2 players or fewer (besides her) have been on for more than 3 minutes. While
  the owner is on, she stays.
- **She talks in the game's chat**, in her own voice: a hello and a goodbye, every kind of death
  (creepers, falls, lava, mobs, friendly fire, her own), advancements, nightfall, and whoever hits
  her. A few lines at most: one per kind every 30 seconds.
- **She takes orders**, with her name in the message:
  - « syncs viens » (she walks to you), « syncs suis-moi », « syncs reste là » or « syncs stop »;
  - « syncs va 120 64 -300 » (or just x and z): she walks there, up to 1500 blocks;
  - « syncs protège-moi »: she follows you and fights the monsters around you;
  - « syncs va chercher 10 bois » (also pierre, charbon, fer, cuivre, or, diamants, terre, sable):
    she gathers it within 48 blocks and drops it at your feet. Stone and ores need a pickaxe: give
    her one (drop it next to her);
  - « syncs récolte le blé » (also carottes, pommes de terre, betteraves, melons, citrouilles, or
    just « syncs récolte »): she harvests what's ripe around her, replants, and brings it to you,
    with what was already lying in the field; « syncs coupe le bambou » (also la canne à sucre, les
    cactus) cuts everything above the bottom block, which grows back;
  - « syncs occupe-toi de la ferme »: she stays at the field, harvests whatever ripens, replants,
    and stores it in the chest next to it (she needs one within 10 blocks);
  - « syncs occupe-toi des animaux » (or « nourris les vaches », « fais de l'élevage »): she stays
    at the pen, breeds the animals, shears the sheep, keeps each kind at eight (never a named animal
    or a baby) and stores the wool, leather and meat in the chest next to it;
  - « syncs monte le camp » (Papa and Tata only): she builds a small open camp nearby, round a
    campfire: two benches, a crafting table, a furnace, a chest, a bed and torches on posts, on
    ground she treads into a path, crafting it all and gathering the wood, stone and coal she's
    missing (the bed from wool, sheared if need be, else a straw bed from hay or wheat she carries,
    else none); « syncs démonte le camp » takes down only what she built and keeps it;
  - « syncs dodo »: she goes to bed. She also goes on her own when someone does at night, since the
    night only passes when everyone sleeps;
  - « syncs vide tes poches », « syncs donne-moi ton poisson » (or ta pioche, tes armes, ton fer…):
    she hands you what she carries; « syncs range tes affaires » puts it in the chest nearby, keeping
    her tools;
  - « syncs ramène-moi du fer du coffre », « syncs va chercher 20 pains dans le coffre »: she takes
    it from the chests nearby and brings it to you;
  - « syncs fabrique-moi une pioche en fer », « syncs fais-moi 16 torches » (or an axe, a sword, a
    bow, a rod, shears, planks, sticks, a crafting table, a chest, a furnace, ladders): she crafts it
    and hands it over, cutting the wood and gathering the stone she's short of (iron, gold,
    diamonds, coal and string she must already have); « une pioche » alone is the best she can make;
  - armour you give her, she puts on (and thanks you); « syncs enlève ton armure » takes it off and
    keeps it, « syncs mets ton armure » puts it back on, « syncs rends-moi ton armure » hands it over;
  - « syncs t'as quoi sur toi ? », « syncs montre ton inventaire »: she says what she carries, the
    biggest stacks first; « syncs t'as combien de fer ? », « syncs t'as du bois ? »: how much she
    has of that;
  - « syncs va pêcher »: she fishes in the water nearby until told otherwise (she needs a rod) and
    keeps the catch for you;
  - « syncs cuis la viande », « syncs fais fondre le fer », « syncs fais du verre »: she puts what
    she carries in a free furnace nearby, with her own fuel, and brings the result back;
  - « syncs surveille la base »: she guards the spot instead of a player, and fights the monsters
    that come near;
  - « syncs retiens ici : maison », then « syncs va à la maison », « syncs rentre », « syncs
    montre-moi le chemin vers la mine » (she leads, and waits when you fall behind), « syncs où est
    la mine ? », « syncs tes lieux », « syncs oublie la mine »: up to 20 places each, kept across
    restarts. Everyone has their own (« maison » is yours); « syncs emmène-moi à la maison de
    Bob » or « syncs guide-moi chez Bob » uses someone else's. Only its player, whoever
    saved it, or the family can move or forget a place;
  - « syncs préviens-moi dans 5 min » or « syncs rappelle-moi dans 10 min de sortir le fer »: a
    reminder, up to two hours;
  - « syncs tu fais quoi ? »: she says what she's doing, an order or her own life;
  - « syncs t'es où ? », « syncs assis », « syncs saute », and « salut syncs » (she waves back).

  She never digs through or builds on anything on the way: when gathering, she breaks only the
  blocks she was sent for (and a tree's own leaves to reach its logs), and takes wood only from real
  trees. She places nothing but a seed where she just harvested, her camp, and a crafting table to craft
  with when there's none nearby, which she takes back after. She eats when hungry
  and wears the best armour you give her. She never hits a creeper, whatever she's doing: she shoots
  it with a bow if she has one with arrows, and otherwise keeps away (and warns you when guarding),
  then goes back to what she was doing. A monster attacking anyone near her gets her help, even when
  she's busy; badly hurt, she backs off to heal.
  After an errand (handing something over, putting her things away, fetching, crafting), she goes back to the farm, the fishing
  or the guarding she was at. Whisper an order (`/msg SYNCS syncs viens`) and she whispers back. Say
  just « syncs » and she answers « oui ? »: your next message is heard as an order, no name needed
  (« syncs » … « suis-moi »).

  She works for one player at a time: while she's busy with your order, others are told to wait
  and only you can stop her, for up to 10 minutes. The owner and Tata always come first. When she
  arrives she walks up to the owner (or Tata), or to where she last saw them.
- **Between orders she lives her own life.** Save a farm, a fishing spot, an animal pen and a home
  among her places (names like « ferme », « champ de blé », « étang », « enclos », « maison »): by
  day she works at the farm and the fishing spot in turns, sees to the animals morning and evening
  (bred and sheared twice a day), and at dusk she goes home. With none of them, she keeps near the
  owner or Tata. Any order comes first; « syncs reste » keeps her put for ten minutes, and « syncs quartier libre »
  (« fais ta vie », « tu peux y aller ») sends her back to her own life at once. After dying
  she goes back for her things; she picks up what drops from the monsters she kills; she warns
  anyone with a creeper behind them; she says when a tool is wearing out or broke, or what she
  lacks (a rod, shears, arrows, room). She looks at whoever talks to her, turns her back on
  whoever hits her, and crouches when the owner or Tata walks up.
- **She swims.** In deep water she treads, and swims up for air before it runs out. Following you,
  she dives after you, comes up to breathe and goes back down, and takes water columns and
  waterfalls up or down after you (bubble columns too); if you sit in a boat with a free seat, she climbs in as your
  passenger and gets out when you do.
- **On Discord**, `/minecraft help` lists every order she understands with phrasings that work;
  `/minecraft status`, `where`, `inventory` and `stats` show what she's doing, where she is, what she
  carries and what she's done since the start. `/minecraft link` ties your Discord account to your
  in-game name (you whisper her a code); once linked, `/minecraft invite` brings her onto the server
  for an hour, whatever the player count. The owner's and Tata's names can only be linked by them,
  and a name already linked stays its holder's.

She joins nothing until the owner allows it with `/debug minecraft` (« L'autoriser à jouer »);
the choice survives restarts, and « Lui interdire de jouer » takes her out at once.

Set it up with the add-on options `minecraft_host` (empty turns it off), `minecraft_port` (leave
25565 for an address given without a port), `minecraft_username`, `minecraft_owner` (your
in-game name) and `minecraft_tata` (Tata's in-game name). In game she talks to her family as she
does on Discord. If the server has a whitelist, add her name to it. On a Minecraft version newer than
the one she speaks, she connects with an older client: the server then needs the ViaBackwards
plugin. `/debug minecraft` says so when it happens.

### Levels & XP

Her own leveling system, entirely independent of the server's other leveling bot —
same vocabulary, no shared state, no cross-reference.

**Earning XP**

| Source | Rate |
| --- | --- |
| Talking | one grant per ~60 s |
| Reacting | its own ~60 s cooldown |
| Replying to or mentioning her | bonus on top of the message grant |
| A genuinely-recorded good/bad-bot verdict | bonus, its own 30 s cooldown |
| Time in a voice channel | once a minute, if eligible — see below |

Voice XP needs **someone else present**, and you **not self-muted or self-deafened**.
Muted people don't count as company either, so being the only unmuted person in a
channel earns nothing. The AFK channel never earns, and some channels are excluded
entirely.

The voice rate **tapers over the day**: the first hour pays the full 10 XP/min, then
steps down every half hour (8, 6, 5, 4, 3, 2) until it settles at 1, resetting at
local midnight. A normal session is worth what it always was, an evening-long one
still pays, and idling all day doesn't. Minutes are still counted in full, so the
Vocal leaderboard stays honest about time actually spent.

**Seeing it**

- **`/level [user]`** — a card: avatar, level, rank, and a progress bar toward the
  next level, then a line of every badge earned, at its tier. A **Succès** button
  opens a private view of all the member's badges in four tabs (collections, tiers, moments,
  secrets); some badges stay secret until earned. No filters — it's a profile, not a ranking.
- **`/recap [user]`** — a personal recap over **30 days** (default), **7 days** or **all time**: XP
  (with level and rank all-time), reactions and voice time, time in voice with her, good/bad bot,
  sessions joined and attended, `/tonight` answers, quiz wins, the current Plynling and its graves,
  cailloux, and the wall of shame — then one line from her about what the numbers say.
- **`/leaderboard`** — the ranked list, five per page, every row carrying that
  person's real avatar. Six buttons switch what it ranks — **Niveaux** (XP),
  **Réactions** (reactions added), **Vocal** (eligible time in voice), **Collections** (sets
  completed, turn-ins included), **Mécènes** (cailloux given to the jar), **Plynlings** (the
  Plynlings themselves by their hidden score, each shown as itself, or its memorial once gone) — and three more
  switch the window: **all time** (default), **30 days**, **7 days**. In a window the
  XP view ranks by XP earned in that window and drops the level, which is a lifetime
  figure and can't be recomputed for a week. A `/level` card's "Voir le classement"
  button opens it in place.
- Crossing a level gets an unprompted card in her own voice: your avatar, the levels
  you went from and to, and a line she picks herself. Earned in voice, it's announced
  in that voice channel's own text chat rather than in the server's main one.
- **Level roles**: staff can tie a role to a level (`/config level-roles`). Reaching it gives
  you the role along with the card, and the next tier's role replaces it.

Both surfaces are built with Discord's *Components V2* rather than embeds, so nothing
is rendered or uploaded — Discord loads the faces itself.

### Leaderboards & stats

- **`/emotestats`** — the server's most-used emotes, written *and* as reactions,
  paginated, with three filters: **30 days** (default), **7 days**, **all time**.
- **`/goodbot`** — who has told the bot *good bot* or *bad bot*. Same three filters,
  but **all time** is the default here, since verdicts are rare enough that a rolling
  window is often empty.

She notices either verdict: praise earns a silent reaction, a scolding earns a reply.
**Reacting to one of her messages** counts as the same verdict without her answering
back. Not just 👍 / 👎: a curated set of the server's own emotes counts too — the
cheerful ones (:adorablefrog:, :10sur10:, :giga_laugh:, hearts, a laugh) as praise, the
pointed ones (:gooseknife:, :veryangry:, :staring:, a knife, sad faces) as a scolding.
Only on what she *says*, not on session cards or leaderboards, where a thumb means
something else — and only the **first** reaction each person puts on a given message,
so stacking three approving emotes is still one opinion, and 👍 followed by 🔪 stays
praise. It only counts when it follows something she actually said or reacted
to, and only once per person per thing she did, however they phrase it.

**`good girl` / `bad girl`** count the same on the tally but get a different answer:
praise in that register draws a rather different set of emotes, and a scolding gets its
own flustered reply rather than the wounded-professional-pride one.

Verdicts resist gaming. *"bad good bot"* and *"not good bot"* are cancelled by what
precedes them, and one that is merely quoted, supposed or self-referential
(*"this sentence is false → good bot"*) isn't counted at all.

> The rolling windows on both commands only cover data recorded since daily buckets
> were added; all-time still includes everything counted before that.

- **`/yesno [question]`** — an even coin flip, delivered as a verdict in her own voice
  rather than as a bare "oui"/"non". The optional question is echoed above the answer so
  the ruling stands on its own in the channel; without one it's just the verdict. She
  never hedges — the whole point is that she decides.

### Wall of shame

**`/shame`** — five titles on one page, with the same three filters as the other
rankings (**30 days** by default, **7 days**, **all time**). Built with *Components V2*
like `/level`, so each title shows its current holder's real avatar beside their name;
the runners-up are plain text beneath.

**Le Malfaisant** — hostility, scored from every message.
One hit per human it was aimed at, counting an explicit `@` or the person it replies
to. Roles and `@everyone` never count, other bots never count, and being mean to *her*
does. That half is uncapped, so a message aimed at four people is worth four. A mean
message aimed at **nobody** counts too, as a single point, rationed to one per person
per channel per minute so a rant can't run away with the title.

> Be aware the untargeted half is noisier: complaining about a *game* ("ce boss est
> nul") reads as hostility too, since nobody was named for her to tell the difference
> by.

**Le Banni** — voted, via **`/shame user:@someone`**, announced publicly in her voice.
Voting is **staff-only**, which is what makes the title a deterrent rather than a game.
A target takes at most **2 votes a day from everyone combined**, so nobody gets
dogpiled; there's no per-voter quota. You can vote for yourself; you cannot vote for a
bot, and least of all for her.

**Le Perfide** — consorting with the competition: replying to another bot, mentioning
one, or running one of their slash commands. She can't see the command itself, but the
rival's reply names whoever invoked it. Rationed to one hit per person per channel per
minute, so it ranks how often you *turn to* another bot rather than how chatty that bot
is. Ephemeral replies and old-style prefix commands (`!play`) leave no trace and go
uncounted.

**L'Hystérique** — shouting: a message long enough to be a sentence, written almost
entirely in capitals. Short all-caps words — `LOL`, `OK`, `MDR`, `GG WP` — are simply
how people write those words and never count, and neither does emphasising a word or
two mid-sentence. Rationed like *Le Perfide*, because shouting arrives in bursts and
one argument would otherwise decide the title forever.

**L'Indigne** — abandoning a Plynling with `/plynling abandon`. One point each, never
rationed: it's rare, and deliberate — you have to type its name to do it.

Every counter starts at zero the day it ships and nothing can be backfilled.

### Pop quiz

Up to four times **a day** she posts a question in the server's quiz channel, and the **first
right answer wins** cailloux: 25, 40 or 60 depending on difficulty. Off until staff pick
a channel with **`/config quiz-channel set`** (the bots channel suits it well).

- **When:** one slot in each of 10:30–13:30, 13:30–16:30, 16:30–19:30 and 19:30–22:00
  (Paris), each kept one time in two, so 0 to 4 a day, 2 on average. A slot waits until
  someone has spoken anywhere on the server in the last hour, so she never asks while
  everyone is away, and two questions are at least 2 hours apart.
- **Multiple choice** (A/B/C/D buttons): **one click per person**. A wrong click is told
  privately and that person is out of the round.
- **Open questions:** type the answer in the channel. Case, accents, punctuation and small
  typos don't matter, and the answer can sit in a sentence (« je pense que c'est backrub »).
  A message listing several guesses doesn't count.
- After **1 hour** with no winner she closes it and gives the answer, with a comment.
- About 125 questions: tech, video games, general knowledge, absurd riddles and a few about
  her. Many come from her morning fun facts. Nothing repeats until the whole bank is used.
- **`/quiz leaderboard`** — wins over 30 days, 7 days or all time (with each person's fastest
  winning answer).
- **Grosse tête de la semaine:** every Monday at 10:00 she gives a role and 150 cailloux to last
  week's best answerer (most wins, then the harder questions, then speed; each one gets the purse
  on a tie) and announces it in the quiz channel. Off until staff set the role with **`/config quiz-role create`**.

### Plynlings

A **Plynling** is a small mushroom creature each member can adopt — one at a time, free.
Its species is rolled among seven mushrooms, all equally likely.
Each one is a boy or a girl, and the bot's French follows suit: *un* or *une Plynling*.

The bot has one of her own: **Ping-Qilin**, a girl Amanite whose passion is naps. Anyone can see
her with `/plynling view user:@SYNCS`, pet and feed her from her card, and take their own Plynling
to visit with `/plynling visit` (nobody chosen means her) — she answers the door herself, and picks her Plynling's reaction. She never dies: SYNCS
looks after her — her meals and cuddles count on Ping-Qilin's card, stats and badges, and a badge she earns
that way gets one line in the bots channel — and dresses her each morning in one of her outfits, a different
one every day. Up to twice a day, between 10:00 and 20:00, SYNCS also takes Ping-Qilin to visit a random
Plynling: its owner is pinged in the game channel and answers like any visit.

- **Hunger** empties in 3 days and **happiness** in 36 hours. At 0% hunger it **dies** — really.
  Both are looked after from its card (`/plynling view [user]`): **Nourrir** (Champignon,
  Shiitake, Morille, Truffe) costs **cailloux** — anyone can feed anyone's, but someone else's
  costs double; **Caresser** is free, every 4 hours, and anyone can pet anyone's.
- **Hygiene** empties in 3 days, and a forage (−10 %) or a game (−5 %) dirties it a little.
  Below 33 % it is *sale*: its happiness drains 1.5× faster and its card says so. **Laver** on
  its card washes it (+60 %), free, every 6 hours, for its owner only. While the free bath
  waits, a **soap** (20 cailloux) pays for an extra one: the button then reads « Laver · utilise
  1 savon » and uses one from the pantry. A dirty Plynling wears mud,
  stink lines and a fly on its card picture.
- **Sickness:** each morning at 5 am a Plynling may fall **malade** — rarely when clean, much more
  often the dirtier it is — and its owner gets a DM. Sick, it eats half as well, will not play or
  visit, and cannot be self-frozen. **Soigner** on its card gives one dose a day (from the pantry,
  or 30 cailloux; `/inventory shop` stocks up). Treated daily it recovers in a few days;
  left untreated, from its third sick morning it may die of it. Staff can cure one with
  `/admin plynling cure`.
- **Mood matters:** a happy Plynling (above 80 % happiness) gets 15 % more out of every meal,
  and the first time its owner looks at it each day it has a one-in-two chance of having found
  5–15 cailloux for them. A sad one (below 30 %) gets 25 % less. At 0 % it sulks and refuses to
  eat until someone plays with it or pets it — unless it is starving, when hunger wins.
- **Play:** `/plynling play` starts one of six quick mini-games at random with your own Plynling,
  all played with buttons — cache-cache (find it behind one of three rocks, two tries),
  pierre-papier-ciseaux (first to two), le sac de cailloux (call the next numbered pebble higher or
  lower, three right in a row), mémoire (four mushrooms to repeat in order), le dernier caillou
  (take 1 to 3 pebbles in turn; whoever takes the last wins) or la chasse au trésor (find the
  buried acorn on a 4×4 grid in three digs, with « brûlant / chaud / froid » hints). Once an hour; it always
  cheers it up (+15 % happiness), and a win adds +10 % and a few cailloux.
- **Visits:** `/plynling visit [user]` sends your Plynling to someone's (Ping-Qilin's if you choose nobody). One message holds the whole
  visit: a little scene somewhere in the village (skimming stones on the river, the queue at the
  oven, sheltering from the rain…) chosen for their relationship, the hour and their ages, and what your
  Plynling does there — you pick from two to four options. The message then knocks at the other
  owner's door with their Plynling's reactions to that choice; picking one within two hours is
  accepting the visit. How it goes depends on luck and on their characters: each choice is judged by
  the other Plynling's personality. The message ends with both Plynlings side by
  side — happy, content, sad, or angry (a face only visits use) — what each of them did, and what
  the visit changed. Both get +20 % happiness. Once a day per pair, and no cailloux. A boy and a
  girl who are very close sometimes get one more option, « 💌 Lui avouer ses sentiments »: a
  confession scene, and the other's answer.
- **Passions:** every Plynling is born with one of twelve passions (cooking, music, video
  games, stars, gardening, pebbles, stories, dance, painting, sport, insects, naps), shown on
  its card. `/plynling passion` lets its owner teach it a second one in their own words
  (« la pêche », « les trains ») — once a day, cleared by leaving it empty, and cleared by
  staff with `/admin plynling passion-reset` if it is inappropriate. A typed passion that names
  one of the twelve becomes that passion.
- **Badges and the journal:** each Plynling earns its own badges. Eleven are ladders of five
  tiers (Bronze, Argent, Or, Platine, Diamant), like the member badges: how long it has lived,
  games played and won, visits made and received, meals, pets, meals from friends, drills, its
  RPG level and its best body stat. Seven are earned once: saved from starving at the last
  moment, back from the dead, a first friend, a best friend, a couple, a first recovery, and
  three accessories worn at once. Each tier pays its owner a few cailloux, once.
  `/plynling journal [user]` shows its stats, each ladder at its highest tier with the progress
  toward the next, and its dated moments (adopted, grew up, first win, badges…), for the living
  and the dead alike.
- **Stats:** `/plynling stats [user]` shows a Plynling's whole life in numbers on five tabs (Vie,
  Soins, Jeux, Social, Collection): meals food by food, cailloux spent on it, pets, baths, each
  game played and won, drills stat by stat, forages and finds, visits made and received, its
  partner and best friend, how many of the server's Plynlings it met, confessions, events (and how
  many it decided alone, its luckiest challenge), badges, its biggest fan… The Vie tab reads the
  score's daily history: points this week, best day, the last 14 days as bars, and its streak of
  active days. Headline numbers carry its rank among every Plynling of the server, the dead
  included (« 1er / 14 », « 4e / 14 »; a win rate ranks from 10 games). Add `vs:` for a duel: two
  Plynlings side by side, opened by what they are to each other when they have met, the better
  number in bold on each line and the leader in the footer (fewer sicknesses and less stress win).
  The card carries no emoji, buttons included.
  Many counts started on 26/11; an older Plynling's are marked « * », and a duel line marked « * »
  is not a contest when only one of the two was born by then.
- **Relationships:** every accepted visit plays out well or badly — usually well,
  sometimes a squabble — and each pair has a hidden compatibility, so some click and some never
  will. They become *amis*, *meilleurs amis*, or *rivaux* and *ennemis*; a boy and a girl who
  are very close may confess their love and become a couple (or suffer a heartbreak), and a
  couple that keeps arguing breaks up. The closer they are, the happier a visit makes them;
  between enemies it makes them sadder. A best friend or partner grieves when the other dies
  or is abandoned. `/plynling relations [user]` lists the living ones, highest affinity first (a « 🪦 » tab
  shows the dead), the card shows its partner
  (« 💞 En couple avec … »), and the journal names the partner and the best friends.
- **Sleep:** every Plynling sleeps from 1 am to 5 am (Paris time), with its own sleeping
  picture. It can be fed but not petted, and it never dies in its sleep — a death due at
  night happens at 5 am instead.
- **The card** (`/plynling view`) opens with a wide picture of it in its current mood, standing in a
  forest clearing or in its thème's own place — gently animated, each species fidgeting in its own way — with its hunger, happiness and hygiene bars and **Caresser** / **Laver** /
  **Nourrir** buttons.
- **Growing up:** *bébé* for its first week, *ado* until 14 days, *adulte*, then *ancien*
  after 6 months — counted in time actually lived, so a freeze pauses it. The card names the
  stage, every species has its own baby picture, and ado and ancien wear the adult one.
- **Personality:** every Plynling gets traits as it grows — one childhood trait as a *bébé*, two
  personality traits as an *ado*, a fourth as an *adulte* — adapted from Crusader Kings III (Courageux,
  Timide, Gourmand…). Its traits and its passion shape five stats (Diplomatie, Intendance, Sagesse,
  Ruse, Courage) and a little title (« Piquante et intrépide »). The card shows them; « 📜 Personnalité »
  details them privately.
- **Training and levels:** from *ado* on, a Plynling also has five body stats — Force, Agilité,
  Endurance, Intelligence, Vitesse — from a die, a lean of its species and its traits.
  `/plynling train drill:` works one of them: it costs **Énergie** ⚡ (refills in 24 h; a Plynling
  born sturdier has more) and gives XP, and rarely the stat grows for good. Each **level** (up to
  100, about a year of steady play) gives a point its owner places in a body stat, for good. The
  drill's answer is private; only a new level is announced. The card shows « Niv. · ⚡ ».
- **Events:** about once a day, something happens to each Plynling — a little scene with two or three
  choices, some needing a trait or a stat, some a challenge with its odds shown. Its owner chooses
  privately from « ✨ Événement » on the card; after 24 h it decides on its own, in character, at no
  cost. Choices give a stat a boost for a few days — rarely for good — and its *ado* years lean its
  adult trait. Every outcome is told as a
  paged story in the game channel.
- **Stress and moods:** forcing a choice against its nature stresses it; care and mornings soothe it.
  Past 100, 200 and 300 its happiness drains faster, its stats dip, and it has a little breakdown — an
  event that may leave it a coping habit. Some choices give a mood for a few days (inspired, grumpy,
  well rested…). Stress only ever comes from its owner's choices.
- **Together:** some events involve another Plynling — a declaration, a race challenge, a best-friend
  pact, making peace. The other owner answers from their own card (or their Plynling answers in
  character after a day). Events also follow life: a welcome on adoption, growing up, an object left
  behind after a visit, a friend's passing, falling sick, getting better — and some come back days later.
- **Holidays:** `/plynling freeze` stops everything for up to 14 days, as long as it isn't
  already hungry; then a week before it can be frozen again.
- **Death** is announced to the whole server, after a private warning about 3 hours
  before (at 11 pm the evening before, if that would fall at night). `/plynling graveyard` lists every grave, newest or longest-lived first — and the better a
  Plynling was looked after over its life, the grander its memorial, from a simple cairn to a statue
  in its likeness.
- **A hidden score** grows with everything a Plynling does and has done for it: meals (finer
  food counts more), pets, baths, games, visits, forage, training and its levels, events it saw
  through, collections and cosmetics, badges, growing up, the bonds it forms (rivals included) and
  mornings it starts well kept. Never shown on its card, it is what picks its memorial, and
  `/leaderboard`'s **Plynlings** view ranks every Plynling by it — the departed too, under their
  memorial.
- **Abandoning** (`/plynling abandon`) — you type its name to confirm, and it leaves for
  good: no grave, no coming back. The whole server hears about it, it counts towards
  *L'Indigne* on `/shame`, and you wait 30 minutes before adopting again.
- **`/plynling list`** shows every living Plynling on the server, oldest first.
- **Items and collections:** every member has an inventory, kept whatever happens to their
  Plynling. `/plynling forage [place]` sends it out once every 4 hours to bring back a collectible —
  or, one time in five, a food for the pantry. A place of the village steers the find (about three
  in four from there): la Sommeille (pebbles, shells), la Lisière (mushrooms), les Mouilles
  (insects), le Communal (nature) or la place du Puits (trinkets); with none it is today's
  random find, and the reply says where it went. `;forage riviere` works too. Items also turn up in half of the happy gifts,
  in one won game in five and, for each owner, in 15 % of the good visits. The 70
  collectibles form five sets of eight (Cailloux, Nature, Trésors, Saisons — found only in its
  season — and Insectes) and one big set of 30 **Champignons**, pictured in pixel art and found
  mostly by foraging (morille in spring, truffe noire in winter). Within each set the rarer
  items are the harder finds; `/inventory collection [user]` opens the book — an overview of
  every set's progress, then a page per set picked from a menu, filtered to everything, what
  was found or what is still missing (« ??? » with its rarity and season) — and completing a
  set pays 100 to 1000 cailloux and its **Bronze** badge. Anything ever held stays discovered, so
  trading an item away never undoes a set.
- **Collection tiers:** a completed set can be completed again by **turning it in** (« Déposer »
  on its page in the book, after a confirmation): one of each of its items is spent, its reward
  is paid again, and the completions climb the tiers — **Argent** at 2, **Or** at 3, **Platine**
  at 5, **Diamant** at 10. A new tier is announced in the channel; the badges show on `/level`,
  and `/leaderboard`'s **Collections** view ranks the collectors.
- **The pantry:** `/inventory shop` opens the shop card — food, soap and medicine, picked from a
  menu and bought 1, 5 or 10 at a time (10 % off from five). Feeding serves from
  the feeder's pantry first — one of that food for their own Plynling, two for someone
  else's — and only charges cailloux when there isn't enough.
- **Packs:** the shop also sells **sachets de collection**, 150 cailloux for three random
  collectibles, opened on the spot (one or five at a time, 10 % off the five). A pack can complete a
  set, which pays the set at once. Every purchase that goes through (here and in the cosmetics
  shop) is confirmed in a private message under the card.
- **Swapping:** `/inventory give` hands items to someone, `/inventory trade` posts an offer the
  other person can accept for an hour (both sides are checked again at the moment of the
  swap), and `/inventory sell` turns items into cailloux (2, 5, 15 or 50 by rarity; harvests sell at
  their own price).
- **Cosmetics:** 138 things a Plynling can wear — a **thème** that recolours its card and gives
  it a place to stand in (a beach, a throne room, a starry hill; without one, a forest clearing), a **titre** under its name (in its gender), up to three **accessoires** (« porte 🧣 une
  écharpe, … et … », from different categories, a clash replaces the other; two held items at most,
  one per hand), drawn on the Plynling's
  picture — some in a colour, a place or a side you pick for free in the wardrobe, and remembered
  for next time — an **aura** worn with it, animated around the Plynling (twinkling
  stars, soap bubbles, buzzing flies, confetti, lightning, shooting stars, koï carp, rising hearts, rain, and one per season: falling
  petals, fireflies, autumn leaves, snowflakes), and a **cadre** for its grave. `/inventory cosmetics` is one screen
  with three tabs: the **wardrobe**, the **shop** (two basics per slot always on sale, auras aside, two items per slot
  that change every Monday, and seasonal ones, 300 to 5 000 cailloux) and **crafting**: nineteen
  *Ouvrages* made from duplicates of one place's common finds (a week or so of foraging), and seventeen
  *Chefs-d'œuvre* that are real hunts (a few weeks of foraging in the right place). Each recipe
  lists what is missing and where each ingredient is found, and a forage that completes one says
  so. Some ingredients are « any common mushrooms » or the like. Picking anything
  **tries it on** your Plynling's real card before you pay, and « Acheter et porter » /
  « Fabriquer et porter » put it on at once. `/plynling wardrobe` opens the same screen on the
  wardrobe. Cosmetics belong to you, not the Plynling: they
  stay yours when it dies (its grave keeps what it wore) and dress the next one; they can be
  given and traded, but not sold. Many belong to a themed collection (Gentleman, Soleil-Levant…);
  `/inventory view` lists what you own on two wardrobe pages, with your progress in each collection.
- **Cailloux** come from `/work` (every 4 hours; once a day she lets a shift through up to
  5 minutes early, with a pout), from `/daily` (once a day: 10 on the first
  day, more each day in a row up to 100, with a growing chance of an item; missing a day starts
  the streak over, and your best streak earns the « Assiduité » badge) and, as a small bonus, from chatting,
  reacting and voice (45 a day at most). `/balance` is private; its 🔔 button switches on a DM
  that tells you when your next `/work` is ready. The DM's « Travailler » button does the shift
  right there; it is also posted in the Plynling channel, and the DM links to that post. Its
  « Travailler et fouiller » button (when you have a living Plynling) does the same shift and a
  `/plynling forage` (no place) in one click. Its second button switches on a morning DM for
  `/daily`: sent right after her morning hello (around 10:30 on a server without one), once a day,
  and only while today's `/daily` is unclaimed; its « Réclamer » button claims it from there, posted
  in the Plynling channel the same way.
- **Giving and spending:** `/pay member amount` gives someone 10 to 2 000 cailloux a day; a 10 %
  tax is added on top, paid by the giver, and simply disappears. Cailloux given to the jar (and nothing
  else) count toward the « Mécène » badge and `/leaderboard`'s **Mécènes** view.
- **Bribes:** `/bribe favourite` makes you her chouchou for 24 h (warm answers when you tag or reply to
  her, warm reactions; an insult still gets roasted); `/bribe shame` erases one of your `/shame` hits
  (ban votes included). A bribe costs 100 cailloux, doubled by every bribe you already paid this week.
- **Dedications:** `/shoutout bid amount` bids for a dedication in tomorrow's morning hello (from
  50, each bid at least 10 more; bids close at 20:00, and later ones go to the day after). The winner gets a ping and a big-up:
  either a dedication line instead of the usual greeting, or the usual greeting ending on a credit to them; outbid bids are refunded at once. On her birthday or a quiet
  day the dedication waits for the next morning.
- **The jar:** `/jar give amount` pours 10 to 100 000 cailloux into the server's jar; `/jar status`
  shows how full it is, the next reward and the top givers. Each goal reached (1 500, then 500 more
  each time up to 5 000) unlocks the next reward for everyone, in turn: `/daily` pays double for a
  day, a truffle for every living Plynling, then a giveaway of 150 cailloux for three winners.
  Double `/daily` starts the next day. Each unlock is announced in the bots channel.

`/plynling help` explains it all in Discord.

### The garden

`/garden view [user]` opens a personal garden (public, so a posted one invites help): an overview of
the plots, each with an « Ouvrir » button for its own card (sow, harvest, enlarge, help, who helped).
Everyone starts with a free **Potager** plot; a plot grows one crop at a time, from 8 hours to 5 days,
picked when sowing. Sowing costs cailloux: each crop has its own seed price, scaled with the plot's size
like the harvest (always well under what the harvest sells for). Nothing ticks and nothing withers: a ready harvest waits as long as it must, and the
quantity is fixed at sowing.

- **Plots and levels:** eleven plot types (Potager, Jardin d'aromates, Basse-cour, Champ, Parterre de
  fleurs, Verger, Rucher, Vigne, Élevage, Pêcherie, Jardin de simples) opened by garden level (unlocks from 1 to 20, from harvest and
  helping XP; the level itself has no cap and keeps climbing past 20); Verger and Rucher open together, as do Élevage and Pêcherie. The Champ also grows the
  Potager's crops, and the Jardin de simples three of the herbs (romarin, thym, sauge). Each type has a real area (m², ares, trees, hives…). Plots are bought with cailloux,
  each half again the last (2,560 for the second, then 3,840, 5,760…), and enlarged up to size 6 for
  bigger harvests (2,560, 10,240, 20,480, 40,960 then 81,920 cailloux, any type; size 6 yields ×3.5).
- **Neighbours:** from a plot's card on someone else's garden (or a garden card its owner posted, where
  the plot's card opens privately), one help per garden per
  Paris day on a growing crop cuts 10 % of its remaining time; a crop takes at most three. A helper's
  first five helps of the day earn garden XP; every help counts for the **Bon voisin** badge
  (5/25/75/200/500).
- **Produce** (102 crops: vegetables, herbs, medicinal plants, poultry, grain, flowers, fruit, honey, grapes, meat and
  milk, fish) is counted in real units (« 16 kg de carottes », « 20 boîtes d'œufs ») and lands in the
  inventory's « Récoltes » page; it sells at its own price per unit, set per type, and trades like any
  item. Plynlings do not eat it.
- **Stats:** `/garden stats [user]` (or « Statistiques » on the garden card) shows a garden's history:
  harvests, quantity, value and seeds per crop, crops tried, favourite and most profitable crop,
  cailloux spent on seeds, plots and enlargements, the balance, and helps given and received with the
  time they saved and the best neighbour. Per-crop figures and spending are counted from 9.5.0; the
  harvest count and the helps go back to the start.
- The garden gives no member XP and no Plynling score. It earns about what `/work` does at first and
  several times more after months; plots getting dearer keep it slow.

### Arcade

Games for cailloux, under **`/arcade`**. Nothing is taken while a game runs: everyone pays or
gets paid at the end, so a restart mid-game costs nobody anything (its buttons then say the game
is gone).

- **`/arcade duel opponent stake`** — rock-paper-scissors (🗿 📄 ✂️) for 10 to 500 cailloux each.
  The opponent has 10 minutes to accept; then both pick in secret. A tie replays (up to four
  rounds, then it's a draw and nobody pays). The winner takes the loser's stake minus 10 % for
  the referee. You can challenge her, too. Good luck.
- **`/arcade heist`** — gather a crew (up to 8, 25 cailloux each) to rob Quokka's stash. The
  crew leaves after 25 minutes, or when the organizer gives the signal. A bigger crew is likelier
  to succeed (30 % alone, up to 75 %) but splits the loot, so it's a gamble at any size. One heist
  at a time, and Quokka stays on alert for 6 hours after.
- **`/arcade race`** — 3 to 6 of the server's living Plynlings (awake, not frozen, not dying) line
  up; for 30 minutes people bet 10, 25, 50 or 100 on one of them. Courage and happiness make a
  Plynling a favourite, the dice do the rest. Pari-mutuel: whoever backed the winner shares the
  pool minus 10 %, and the winner's owner gets 15 cailloux. No Plynling is changed by racing.
- **`/arcade crash`** — a rocket takes off after a minute of boarding (10 to 100 each); the
  multiplier climbs until it explodes, at a point nobody knows. **Encaisser** locks in your
  multiplier; whoever's still aboard at the explosion loses their stake. About one rocket in ten
  never takes off.
- **`/arcade blackjack stake`** — one hand against her: she stands on 17, a blackjack pays 3:2,
  doubling on the first two cards. Fair: she teases, she doesn't cheat.
- **`/arcade bomb`** — hot potato for 20 cailloux each, 3 to 8 players. The bomb lands on someone;
  only they can pass it on, at random. The hidden fuse burns 20 to 60 seconds; whoever holds it at
  the end loses the stake, shared among the others minus 10 %.
- **`/arcade quote`** — she digs up an old message (over a week old, from a channel everyone can
  read, not NSFW, not excluded, by someone still on the server) and offers four names. First right
  guess wins 15 cailloux; one try each; the author can't play. Ten minutes, then she tells.
- **`/arcade temperature`** — guess her CPU temperature (10 each, 10 minutes, at least two
  players): the closest guess takes the pot minus 10 %. Only on the Pi, where she can feel it.
- **`/arcade guess [stake]`** — plus ou moins: she thinks of a number from 1 to 100 and you have six
  guesses, each answered « plus » or « moins ». Stake up to 500 cailloux (or nothing): found, she
  pays back 1.4 times the stake. Five idle minutes lose.
- **`/arcade puissance4 [opponent] [stake]`** · **`/arcade morpion …`** — against someone (who
  accepts first) or against her. Five minutes per move, or you lose. At morpion she never loses.
  At Puissance 4 she's beatable — though one game in five she might drop two pieces at once, and
  she'll deny it.
- **`/arcade lottery [tickets]`** — the weekly lottery: 20 cailloux a ticket (up to 500 at a time,
  as many as you like), paid when you buy. The draw is on Sunday at 9 p.m. (Paris), in the bots
  channel; the more tickets, the better your odds. She holds one free ticket that adds 20 to the
  pot. The winner takes 75 % of the pot and the rest disappears; if her ticket wins, all of it
  does. Without `tickets`, it shows the pot, your tickets and your odds.
- **Quokka's visits** — up to four times a day, between noon and 11 p.m., when someone has spoken
  in the last half hour, Quokka sneaks into the bots channel. The first to hit him wins 10 to 30
  cailloux; after two minutes he's gone.

### Staff & owner

- **`/config`** — per-server configuration, applied without a redeploy:
  - `setup` — the guided setup (see *Inviting her to a server*); `show` — everything on one card,
    opening with the health check;
  - `feature enable|disable` — the home features a server can have (morning hello, ambient life,
    weekend poll, Quokka's visits, voice spectator, member welcome): on at home, off elsewhere
    until enabled, except the welcome;
  - `moderator-role set|clear` and `shame-voters add|remove` — who may vote with `/shame`;
  - `excluded-channels add|remove` — channels where nothing counts (no XP, ignored by the wall);
  - `game-channel set|clear` — where Plynling deaths, comebacks and event stories are announced;
  - `bots-channel set|clear` — where her unprompted, low-stakes posts go (Quokka's visits, the 3 a.m. line); by
    default the server's « spam-bots » channel, else the game channel;
  - `levelup-channel set|clear` — where level-up cards go; the bots channel when unset;
  - `quiz-channel set|clear` — where her pop quiz goes; no channel, no quiz;
  - `confess-channel set|clear` — where `/confess` posts; no channel, no confessions;
  - `freegames-channel set|clear` — where she announces Steam games that turn free to keep; no channel, no announcements;
  - `plynling-role create|set|clear` — a role SYNCS keeps on everyone with a living Plynling and
    off everyone else (flair and a ping group); `create` makes it for you, `clear` stops managing it
    without touching anyone;
  - `quiz-role create|set|clear` — the « Grosse tête de la semaine » role, handed every Monday to
    last week's best quiz answerer; no role, no crown;
  - `level-roles create|set|list|clear` — a role per level tier (up to 30), one at a time: a member
    holds the highest tier they've reached, and loses it on reaching the next. Swapped at each
    level-up, and re-checked hourly;
  - `main-channel set|clear` and `idle-channels add|remove` — her morning hello and night life, and
    the channels that must all be quiet before she talks into the silence (the home server has
    defaults; elsewhere the main channel must be set for those features).

  Lists are *additive*: the defaults built into the code stay in force, so configuring something
  can never revoke an existing right or un-exclude a channel. A configured game or main channel
  replaces its default; clearing it goes back. A server that never touches `/config` behaves
  exactly as before. **`/config show`** shows everything on one card, defaults apart from what
  was added.
- **`/admin pebble add|remove <member> <amount>`** — manual cailloux correction, private,
  never below 0; the person is not notified.
- **`/admin stats`** — a private snapshot of the economy: cailloux in circulation and the five
  richest, Plynlings alive / frozen / buried by species, set completions, discoveries, and the
  cosmetics held, worn and most popular. Only stored state; the flows are `/admin dashboard`'s.
- **`/admin dashboard`** — the economy over time, private: cailloux earned and spent (with
  where they came from and went), the Plynling activity (meals, pets, games, visits, forages,
  trades, gifts) and items and cosmetics found, bought or crafted — each with its trend against
  the previous period and a small day-by-day bar line. 7 days, 30 days or everything since
  recording began; the counters started at zero the day it shipped.
- **`/report help`** — a private guide for the staff: what each report shows.
- **`/report`** — her reports, posted in the channel under a line of hers (on duty for the owner,
  warm for Tata, suspicious for anyone else on the staff), over 7 days, 30 days or all time, each
  figure with its trend against the previous period:
  - **`sessions`** — sessions held and cancelled, sign-ups, « peut-être » share and how full they
    got; attendance from her roll calls (who came, who was late, who didn't show), the best days
    and hours, the organisers, and the most reliable, absent and late people;
  - **`polls`** — polls launched, how many died without a vote, how her Wednesday poll did, and
    how many `/tonight` calls reached their minimum or became a session;
  - **`community`** — active members day by day, XP, voice, reactions, arrivals and departures
    (counted since 7.5.0), the top emotes, the quiz, the busiest people and the ones going quiet;
  - **`syncs`** — her temperature, outages and uptime, how much she chatted and how often she
    had nothing specific to say, good bot / bad bot, and her time in voice with people;
  - **`activity`** — messages and voice time hour by hour, the peak hours and the busiest
    weekday, the busiest text channels and the silent ones, the voice rooms with their peak
    attendance and the ones nobody used (excluded channels marked 🚫);
  - **`commands`** — how often her commands were used and by how many different people (no names),
    the most used with their errors, the typed shortcuts, and the commands nobody used, the members'
    before the staff's; `/debug` stays out of the rankings;
  - **`incidents`** — what went wrong: failed commands, buttons and forms, answers later than
    Discord's 3 seconds, errors in her logs, a locked database, lost connections and restarts;
  - **`quiz`** — questions posted, found and left unanswered, the found rate by category and by
    difficulty, the median answer time, the questions nobody found, the best and the fastest;
  - **`plynlings`** — adoptions and deaths (by cause, with the average lifespan), the living's
    state now (sick, hungry, dirty, frozen, by stage), events and how many they decided alone,
    challenges, bonds, badges and traits, and the Plynlings worth a look with their owners;
  - **`emotes`** — the server's own emotes ranked, the ones nobody used, the rising and falling
    ones, and the share of server emotes, emotes from elsewhere and emoji;
  - **`sleeping`** — members with no XP, reaction or voice for 30, 60 or 90 days (buttons), with
    the last day each one showed up; newcomers and bots are left out;
  - **`minecraft`** — her time on the Minecraft server and the days she played, the orders she
    was given and by whom, her deaths, the monsters she killed, her fish and treasures, and what
    she harvested and gathered.

  Messages, voice presence and command uses are counted from 7.6.0 on, so `activity` and
  `commands` start empty; her Minecraft days from 7.50.0; incidents, her disk and memory, and the
  people behind each command from 7.56.0. A period a counter only partly covers says so, and trends
  compare per counted day.

  On the 1st of each month she sends two digests of the previous month by DM, each opening with
  « Le mois en bref » (a few figures and what deserves a look):
  - to the owner, about her running well: commands and their errors, incidents, the Pi and its disk,
    the messages she couldn't answer precisely (with the latest ones as a file), the quiz, her hours in
    Minecraft; then `syncs`, `commands`, `incidents`, `quiz` and `minecraft` (left out for a month she
    didn't play);
  - to the server admin, about the server's life: members, sessions, when the server talks, silent
    channels and forgotten emotes; then `community`, `sessions`, `activity` and `sleeping`.
- **`/admin xp add <member> <amount>` · `/admin xp remove <member> <amount>`** — manual XP
  adjustment. Ephemeral, clamped at zero, and deliberately silent: crossing a level this
  way fires no level-up card, since that card celebrates something earned.
- **`/admin mute <member> [minutes] [reason]` · `/admin unmute <member> [reason]`** — a Discord
  timeout (5 minutes by default, 28 days at most), private; the reason goes to the audit log.
  Needs the bot's *Timeout Members* permission and its top role above the member's. When either
  is missing, or the member is an administrator, the server owner, or ranked at or above whoever
  asked, the reply names what's wrong instead of failing silently.
- **`/admin warn <member> <reason>`** — a formal warning, private: nothing is posted in the
  channel. The member gets it by DM, with the reason, from "the team" (never the moderator's
  name), and how many active warnings they have. A warning counts for 90 days. From the third
  active one, the confirmation offers a one-hour timeout button; nothing happens automatically.
  If their DMs are closed, the warning is still recorded and staff are told.
  **`/admin warnings <member>`** lists someone's history (number, date, who gave it, reason,
  active / expired / revoked); **`/admin unwarn <number>`** revokes one: it stays in the history
  but stops counting, and the member is not notified.
- **Owner-only** — the configured owner can speak through the bot: **`/debug tell`** into a
  channel (usable from a DM with the bot too, picking the destination from an
  autocompleted list of channels it can post in) and **`/debug dm`** to a person. **`/debug absent`**
  flags him unavailable, after which the bot answers anyone who pings him and forwards
  the mention by DM — which he can reply to, and the bot relays the answer back into the
  original channel. **`/debug silence`** mutes her: no chatter, reactions, hellos, ambient
  lines, level-up cards, pop quizzes, Quokka or Plynling announcements, and no sitting in voice
  calls, until he lifts it (it survives a restart). Commands still answer, session reminders,
  recaps, giveaway draws and `/remindme` still go out, and « good bot » / « bad bot » still
  count. These are deliberately left out of `/help`.

> Staff commands are **not** hidden from Discord's command picker. Discord's own
> permission gate understands permission bits, not user ids, so it couldn't admit the
> owner on a server where his roles carry no Manage Server. The check inside each
> handler is the real one, and non-staff get a polite ephemeral refusal.

### Personality

The bot is more than a scheduler: it answers when spoken to and reacts to the room.

- **Replies** — an @mention, or a reply to one of its messages, gets an answer drawn
  from large pools of canned French lines. Compliments, insults and greetings are
  detected from the message text and answered in kind, and so is what the message is
  doing: asking how she is, whether she's there, who she is, how old she is or where she
  lives, what she's up to, whether she's a bot or has a crush, saying goodnight or goodbye,
  thanking her, apologising, declaring love or saying you missed her, laughing, being bored,
  asking for a joke or a fun fact, telling her about your day
  (she may be interested, or not at all), telling her she's right
  or wrong, answering « peut-être », asking a question, or answering with a bare « ok ». Ask
  her opinion (« t'en penses quoi de… ? », « tu préfères… ou… ? ») and she gives the same
  verdict as `/rate`; ask her to ship two people (« ship X et Y », « X et moi, ça match ? ») and
  she answers exactly as `/ship` would — or ask « c'est qui mon âme sœur ? » and she searches the
  whole server for your best match. Tell her you're having a bad day and she offers something
  gentle to hold on to; ask « je devrais… ? » or « X ou Y ? » and she decides, as `/yesno` would;
  ask « c'est la faute de qui ? » and she picks a culprit from your voice call, as `/blame` would.
  Ask « c'est quand la prochaine session ? » or « qui vient ce soir ? » and she reads the real
  schedule and who signed up; ask « je suis quel niveau ? », « j'ai combien de cailloux ? » or
  « comment va mon plynling ? » and she reads your numbers. She rolls dice (« lance un dé »,
  « 1d20 », « un nombre entre 1 et 100 »), settles « qui a raison, moi ou @X ? » the way `/rate`
  ranks people, and rates you (« note-moi », « je suis beau ? ») as `/rate` would. Ask her to
  apologise and she refuses. Tell her « chut » and she goes quiet in that channel for half an
  hour, answering only with a sulky reaction. A question can come in two messages: « syncs ? »,
  then « t'es en quelle version ? » without her name, and she answers; right after she answers
  you, she still hears what you ask her next for a minute. She remembers what she just said, too:
  « et @X ? », « et moi ? » or « et samedi ? » asks her the same thing about them, and
  « pourquoi ? » gets you a reason, or something that passes for one. Reply to one of her older
  answers and it works there as well.
  Ask how something works and she points you to `/help`
  or the right command. Ask her to set something up and she reads what you asked for and does it,
  or gets it ready for you to confirm:
  « syncs, organise un Valorant samedi 21h » (or « on se fait un lol demain 21h ? ») gets a « Préparer la
  session » button that opens the private preview, name and time filled in; « qui est chaud ce soir pour
  du Valo ? » a « Lancer l'appel » button for `/tonight`; « fais un sondage : pizza, sushi ou kebab » a
  « Préparer le vote » button with the options filled in. Only whoever asked can press them, for an hour.
  « rappelle-moi demain 9h de sortir les poubelles » is saved at once, with an « Annuler » button (so is
  « rappelle à @Luca de sortir le chien à 18h »: Luca is pinged in that channel at 18:00, with who
  asked. Up to five tags, a typed name even cut short when only one member fits (« à Rodh »), or
  « rappelle-lui » in a reply; « préviens @Luca à 21h que… », « fais penser à Léa de… », « mets un
  rappel pour @Luca à 18h : … », « réveille @Luca demain 8h » and « à @Luca et moi » work too.
  Either of them can cancel it from `/reminders`), and
  « fais 3 équipes équilibrées » deals the teams in your voice channel. She acts on what already
  exists too: « inscris-moi à la session de samedi », « syncs je viens pas ce soir » answer the card
  for you; « mes rappels ? » sends your list by DM, « annule mon rappel pour le pain » and « décale
  mon rappel à 19h » do it; « décale la session de samedi à 22h » and « annule la session de ce
  soir » get a button for the organiser. Reply « dans 10 min » or « plus tard » to one of her
  reminders and she reminds you again. Staff can ask « lance un giveaway : un jeu Steam, 24h, 2
  gagnants », anyone « lance un quiz » (within the quiz's own daily limits), both behind a button;
  « choisis entre Valo, LoL et CS » or « tire au sort entre @A, @B et @C » picks one. « syncs, mon
  daily » claims it; « syncs je vote pizza » (or « samedi pour moi » replied under the poll) votes;
  « annule ça » takes back her last action for you within ten minutes (a sign-up, a reminder, a
  vote). « trouve un créneau pour un valo ce week-end » prepares a `/when`, « donne 50 cailloux à
  @Luca » a payment with its tax, « je te défie au morpion » or « lance un qui a dit ça » a game, each
  behind a button; « qui est premier ? » gives the leaderboard's top three. Moderation
  still gets pointed at its command. A reply to one of her own posts (a welcome, the late call, the weekend poll, a
  level-up, a poll or session card, a command result…) is answered about that post.
- **Her records** — now and then, instead of the usual roast, she quotes what she actually
  knows about you: sessions you said yes to and missed, time spent in voice with her, your
  Plynling, your quiz wins, your place on the wall of shame. Rarely, and every number is true.
- **Long back-and-forths** — keep replying to her and she notices on the third message,
  then ends the conversation herself on the fifth and answers only with emotes for ten
  minutes. Never with her creator.
- **No repeats** — every line goes through a picker that avoids whatever was said
  recently in that channel, so a pool feels as large as it actually is.
- **Her name** — saying "syncs" (or "sync") without tagging her still reaches her, every
  time. She has no idea why she's being talked about and says so, greets back a greeting,
  and roasts anyone who is mean about her behind her back.
- **Typing pause** — replies wait behind the typing indicator for a moment scaled to
  the length of the line, so the bot reads as composing an answer rather than firing
  back instantly.
- **Reactions** — it adds an emote to messages nobody addressed to it (when they read
  as kind, hostile or a greeting), and sometimes joins in on a reaction someone else
  just added. Both are rationed by probability, and message reactions also by a
  per-channel cooldown, so it stays occasional rather than constant. The one exception:
  mention Monster or an energy drink and she adds a can, every time.
- **Quiet hours** — from 1:00 to 7:00 she "sleeps" (idle status, sleepy status lines),
  though she only pretends. Some nights she leaves a line at 3 a.m., and whoever answers it
  before 5:30 gets sent to bed. A long daytime silence across the server can draw a word out of
  her, and she always says something when she comes back from a restart or an update (once a
  day, daytime only).
- **Jealousy** — she does not enjoy sharing a server. Another bot posting earns an
  occasional reaction and, more rarely, a muttered remark. Praising another bot in front
  of her earns a full sulk — and that praise doesn't land in her own `/goodbot` tally,
  since a bare "good bot" goes to whichever bot acted most recently. Naming a bot
  settles it outright, and an **@mention beats a reply**: "good bot @OtherBot" is never
  hers no matter who acted last, even inside a reply to her, since the mention is what
  you deliberately typed and a reply is often just quoting. With nobody mentioned, the
  reply decides; with both bots mentioned it's hers, since she was still named.
- **Level-ups from the other bot** — she congratulates the person and sulks about where
  the level came from, in the same line: she has her own XP system and nobody used it.
  That counts as her answer, so the ordinary jealousy is skipped rather than piling a
  reaction and a mutter on top.
- **Self-preservation** — threatening to unplug, delete, reboot or ban her gets a reaction,
  and it's the one behaviour where the owner comes off *worse* than anyone else: from him
  the threat is real and she's frightened; from anyone else it's a bluff and she says so.
  Vague phrasing ("je vais te débrancher") only counts when said *to* her, so ordinary
  talk about restarting a game server is safe — but naming her outright ("redémarrer
  syncs", "ban syncs") reaches her from anywhere, mention or not.
- **Rotating status** — the status line under the bot's name cycles through a large
  pool of one-liners.
- **Welcome** — she answers Discord's "X joined" message with a welcome that pings the
  newcomer. More than three arrivals in an hour
  get one line for all of them. A new bot gets a much colder reception.
- **A seat in voice** — when three or more people have been talking in a voice channel for
  about ten minutes, there's a 66% chance she comes and sits with them, muted and deafened, until
  the group breaks up; her status then says where she is. With two such channels she picks the
  busiest, and she never hops between them while hers is still going. Family gets better odds:
  80% with her aunt there; with her creator, or during a session she organised, two people are
  enough, she decides sooner and says yes 90% of the time. She follows her creator between
  channels, and sometimes leaves when he does. At night she only joins him, and sends him to bed
  before long. Another bot in the call puts her off. Her status shows the call she's in, or whose
  stream she's "watching". Throw her out of the call and she either sulks for the rest of the day
  or comes straight back, furious — once.
- **Morning hello** — once a day she says hello in the general channel, at a random
  time between 8:00 and 10:00 (Paris time), followed by a fun fact. If
  someone says hello in that channel first — from 7:00 on — there's a 30% chance she
  answers with her hello of the day right away instead of waiting.

All personality state is in memory by design and resets when the bot restarts.

## Tech stack

- **.NET 10** console app (`Microsoft.Extensions.Hosting` generic host)
- **Discord.Net 3.20** (slash commands, components, modals, autocomplete, native events)
- **EF Core 10** over **SQLite** (`AppDbContext`, migrations run on startup)

## Project layout

```
ProjectSYNCS/
├─ Program.cs              # Host setup, DI wiring, runs EF migrations
├─ Commands/               # Slash-command modules and their static card builders
├─ Interactions/
│  ├─ Components/          # Button and select handlers for published cards
│  ├─ Modals/              # Modal DTOs
│  └─ Autocomplete/        # Channel and item suggestions
├─ Services/               # Hosted loops, EF repositories, gateway trackers, personality
├─ Models/                 # EF entities (totals + daily-bucket pairs for every ranking)
├─ Helpers/                # Pure logic: catalogs, curves, card builders, time, emotes
│                          #
│                          # Commands, Services, Models and Helpers are split by
│                          # subsystem: Core/, Personality/, Plynling/, Xp/, Voice/,
│                          # Feedback/, Shame/, Scheduling/, Quiz/, Economy/, Garden/, Arcade/,
│                          # Admin/, Pi/, Minecraft/, Community/
├─ Data/AppDbContext.cs    # EF Core context
├─ Migrations/             # EF Core migrations (applied automatically on startup)
├─ MinecraftBody/          # Her body on the Minecraft server (Node + Mineflayer), driven by
│                          # MinecraftBodyService over stdin/stdout
├─ config.yaml             # Home Assistant add-on manifest (source of truth for version)
└─ Dockerfile / run.sh     # Container build (HA add-on)
```

**The hosted services** run in the background, each on its own interval by design:

| Service | Interval | Job |
| --- | --- | --- |
| `BotService` | — | Gateway connection, command registration, interaction dispatch |
| `ReminderService` | 5 min | Weekly sessions, reminder DMs, session lifecycle, poll auto-close and results, `/tonight` expiry |
| `PersonalReminderService` | 1 min | Delivers `/remindme` |
| `PresenceService` | 5 min | The rotating status line |
| `MorningGreetingService` | daily, random 8:00–10:00 | The morning hello |
| `VoiceXpService` | 1 min | Samples voice channels and grants XP |
| `GiveawayDrawService` | 1 min | Draws giveaways whose time is up |
| `QuizMasterService` | 1 min | Posts the pop quiz, closes rounds nobody won |
| `QuokkaRaidService` | daily slots, 12:00–23:00 | Quokka's visits to the bots channel |
| `MinecraftBodyService` | 1 min | Joins and leaves the Minecraft server, talks in its chat |

## Configuration

Settings come from `appsettings.json`, then `appsettings.{Environment}.json`,
then environment variables, then user secrets:

| Key | Description |
| --- | --- |
| `Discord:Token` | Bot token (required). |
| `Discord:DevelopmentGuildId` | Guild used for fast command registration in dev. |
| `Discord:RegisterCommandsGlobally` | `true` registers commands globally; `false` registers them to the dev guild. |
| `Database:Path` | SQLite file path (default `ProjectSYNCS.db`). |
| `Minecraft:Host` | The Minecraft server's address; empty (the default) turns her body off. |
| `Minecraft:Port` | Its port (default `25565`). |
| `Minecraft:Username` | Her in-game name (default `SYNCS`). |
| `Minecraft:Owner` | The owner's in-game name: she joins whenever it's on the server. |

The bot needs both privileged intents — **Server Members** and **Message Content** —
enabled in the Discord developer portal. Without *Message Content* the whole
personality side reads empty strings and silently stops responding. *Server Members* is
necessary but not sufficient for avatars: the client also downloads the full member list
on connect, since Discord otherwise caches only the people seen since the last restart
and every avatar on `/level`, `/leaderboard` and `/shame` falls back to a generic
placeholder.

### Inviting her to a server

Invite with the scopes `bot` and `applications.commands`
(`https://discord.com/oauth2/authorize?client_id=<application id>&scope=bot+applications.commands&permissions=…`).
The recommended permissions are *View Channels*, *Send Messages*, *Read Message History*,
*Embed Links*, *Attach Files*, *Add Reactions*, *Use External Emojis* (her emotes live on the home
server), *Connect*, *Manage Events* and, optionally, *Manage Roles*: permission integer
`8859798592`, or `8591363136` without *Manage Roles*. *Manage Events* mirrors sessions into the
server's Events tab and degrades gracefully if missing. *Manage Roles* is needed only for the
Plynling and Grosse tête roles, and her top role must sit above them (a role she creates starts
below hers). `/admin mute` also needs *Timeout Members*.

On joining she posts a hello card in the system channel (else the first channel she can write in)
pointing to **`/config setup`**, a guided setup (channels, roles, the home features to switch on,
then a summary). **`/config show`** opens with a health check: for each channel she uses, whether she
can view, send, embed, attach, react and use external emojis there, plus *Manage Events* and her
rank against the roles she manages, each ⚠️ with a one-line fix.

Each server is its own world: XP, Cailloux, inventory, Plynlings, `/shame` and the quiz are per
server. Her voice seat and the monthly digest stay on the home server; the morning hello, ambient
life, the weekend poll, Quokka's visits and the voice spectator are off on a new server until staff
turn them on (`/config feature enable`), and on at home. The member welcome is on everywhere.
Silence mode (`/debug silence`) is per server.

## Running locally

```bash
cd ProjectSYNCS
dotnet user-secrets set "Discord:Token" "<your-bot-token>"
dotnet run
```

Set `Discord:DevelopmentGuildId` and leave `RegisterCommandsGlobally` as `false`
for instant command registration while developing — global commands take up to an hour
to propagate. The SQLite database is created and migrated automatically on first run.

Her Minecraft body needs **Node.js 22+**: run `npm ci` once in `ProjectSYNCS/MinecraftBody`, and
set `Minecraft:Host` in user secrets to try it.

Note that guild-scoped commands aren't reachable in DMs, so anything meant to work
there (like `/debug tell`) needs global registration to test.

There is no test project and no CI: verify changes by building and running against a
development guild.

## Deployment

The project ships as a **Home Assistant add-on** (`config.yaml`, `Dockerfile`,
`run.sh`, `repository.yaml`), published as a self-contained `linux-arm64` build.
The add-on version in `config.yaml` is the single source of truth — the
`<Version>` in `ProjectSYNCS.csproj` is parsed from it at build time and surfaced
via `AppInfo.Version`.

Only `/data` is persisted by the add-on, so the SQLite file lives there in
production. Never commit a real token: `appsettings.json` and `config.yaml` ship
placeholders, and real credentials belong in user secrets (dev) or the add-on
options (prod).

## Credits

The mushroom item icons come from the free *Mushroom Pack* by
[Atelier Pixerelia](https://pixerelia.itch.io/) (`ProjectSYNCS/Assets/Mushrooms/`).
The other item icons are drawn in the same style and palette
(`tools/item-art/`).
