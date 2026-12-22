# Architecture: the loops, the gateway hooks, the hardcoded ids, the data migrations

The rules that bind every subsystem (one interval per loop, DI lifetimes, per-item `try` in
sweeps, totals + daily buckets) stay in the root `CLAUDE.md`. This file lists what exists. Read it
before adding a loop, a `Ready` hook, a gateway subscription, a dated ranking, a data migration or
a server-specific id, and update it when you do.

## Gateway fan-out

`BotService` owns every subscription about messages, reactions, joins and leaves, and fans each out to
the trackers and services; the comments in `HandleMessageAsync` say why each one stands where it does.
Connection hooks (`Ready`, `Connected`, `Disconnected`, `JoinedGuild`) live in the service that needs
them. **`Ready` can come back after a reconnect**: a hook meant to run once guards itself
(`ApplicationEmojiService`, which uploads the item icons, see `economy/inventory.md`).

## Dated rankings

Totals + daily buckets instances (the rule is in `CLAUDE.md`): `EmoteStat`/`EmoteDailyStat`,
`BotFeedback`/`BotFeedbackDailyStat`, `MemberXp`/`MemberDailyStat`, `ShameRecord`/`ShameDailyStat`,
`QuizStat`/`QuizDailyStat`, `ChatAnswerStat`/`ChatAnswerDailyStat`,
`CollectionCompletion.Count`/`CollectionDailyStat`, `MinecraftStat`/`MinecraftDailyStat`,
`VoiceCompanionStat`/`VoiceCompanionDailyStat`,
`Plynling.Score`/`PlynlingScoreDay` (per Plynling, not per person; see `plynling/score.md`).

Dated event logs, one row per action, on purpose (one person's history read whole, not a ranking):
`GardenLedgerEntry` and `GardenHelp` (see garden, *The ledger*).

Buckets alone, with no totals, on purpose (see admin): `MemberFlowDailyStat` (joins/leaves),
`ActivityHourStat`, `ChannelDailyStat`, `CommandDailyStat`, `CommandMemberDailyStat`,
`IncidentDailyStat` (activity counting), `PiThermalDay` and `PiBodyDay` (her body, one for all servers);
and `EconomyDailyStat` (the dashboard, see `economy/cailloux.md`).

A removal always decrements *today's* bucket, except a bought `/bribe shame`, which takes the most
recent day holding a hit, so the windows move (see shame).

## Data migrations

Migrations are schema-only except nine deliberate data migrations riding apply-on-startup:
`ScaleGardenXp` (garden XP ×10, `garden.md`),
`ResetMemberXp` and `ResetXpTotals` (XP wipes), `AddPlynlingPassions` (backfill),
`PrepareProdLaunch` (one-guild launch prep), `SwapLaunchPairGenders`, `RetireBackpackAndHeadphones`, `RetirePumpkinGraveFrame` and `RetireMagicWand` (cosmetics refunded and
taken off, `economy/cosmetics.md`). Before writing another:

- A wipe **resets the reward and keeps the record** (`UPDATE … SET TotalXp = 0`), never deleting
  rows that also carry facts like `ReactionsUsed`.
- A data migration's `Down` cannot restore anything, so it is for one-off corrections only.
- Never generate a SQL script from a migration that computes "now" in C#.

**One startup backfill that is not a migration**: `PlynlingScoreRebuild` (Program.cs, after
`MigrateAsync`, before the host runs) rebuilds the Plynling score of every row that predates it
(`Plynling.ScoreRebuilt` false). It needs the badge catalog, stage ages, RPG curve and event catalog,
which SQL can't reach, and it runs before the bot connects so no live action is counted twice.
Idempotent through the flag, one unit per Plynling in its own `try`. See `plynling/score.md`.

## Background loops

Each is written with `Helpers/Core/Loop`, where a pass that fails ends in the log and the next one tries
again:

- **`EveryAsync`**: a pass every interval. Given the client, it skips its passes while Discord is
  disconnected, and what was due waits for the next one. `ActivityFlushService`,
  `ChannelMilestoneService` and `PiHealthService` go without: their work goes on offline.
- **`AtAsync`**: a pass at each of the day's moments, worked out from the date (`DayMoments`), so a
  restart finds the same ones. One she missed is gone.
- **`SweepAsync`**: reads what is due, then does each item in its own scope and its own `try`.
  `EachAsync` and `TryAsync` are that `try` alone.

`Registrations.AddHosted` starts the hosted services in order and stops them in reverse: the two that
save on stop (`ActivityFlushService`, `ChannelMilestoneService`) come first.

Every interval:

- `ReminderService` (5 min, load-bearing — see scheduling).
- `PersonalReminderService` (1 min, `/remindme` — see scheduling).
- `WorkReminderService` (2 min, the `/work` DM reminder — see `economy/cailloux.md`).
- `DailyReminderService` (2 min, the `/daily` morning DM reminder, after the hello — see `economy/cailloux.md`).
- `PresenceService` (5 min, cosmetic — see below).
- `AmbientService` (10 min, cosmetic: the 3 a.m. line and the scolding for answering it, idle fillers; on
  the first `Ready`, the wake-up line after a crash — see `personality/ambient.md`, *Ambient life*).
- `VoiceXpService` (1 min — also feeds the voice spectator, the session roll call and her voice
  seat).
- `GiveawayDrawService` (1 min).
- `LotteryDrawService` (1 min, the weekly `/arcade lottery` draw — see arcade).
- `QuizMasterService` (1 min, first pass 30 s after start; see quiz).
- `PlynlingSweepService` (hourly, first pass 2 min after start; see plynling).
- `LevelRoleSweepService` (hourly, first pass 10 min after start — the level roles; see xp).
- `PiHealthService` (2 min — the Pi's temperature, how the last run ended, gateway outages; see
  `personality/ambient.md`, *Her body*).
- `WeekendPollService` (15 min, her Wednesday poll; see scheduling).
- `SeasonalAvatarService` (hourly, plus every Ready — her seasonal profile picture; see
  `docs/syncs-appearance.md`).
- `MonthlyDigestService` (hourly, her monthly digests to the owner and Tata on the 1st; see admin).
- `ActivityFlushService` (5 min, writes `ActivityCounter`'s counts; see admin).
- `ChannelMilestoneService` (1 min: reads channels' history until caught up, saves the counts every
  30 min and on a clean stop; see admin, *Channel message milestones*).
- `MinecraftBodyService` (1 min, her body on the Minecraft server, a Node child process; see
  minecraft).
- `SteamFreeGamesService` (3 h, first pass 5 min after start — Steam games turned free to keep;
  see community).

At the day's moments: `QuokkaRaidService` (Quokka's visits, 0–4, 12:00–23:00 Paris,
`QuokkaRaid.SlotsFor`; see arcade) and `MascotVisitService` (Ping-Qilin's outings, 0–2, 10:00–20:00
Paris, `MascotOuting.MomentsFor`; see `plynling/visits.md`).

Two write their own loop: `MorningGreetingService` sleeps until the earliest pending morning slot among
the servers with the hello on (8:00–10:00 Paris, `Helpers/Personality/MorningGreeting`), never more than
5 minutes; `MinecraftBodyService` ticks at once, and goes on without Discord.

## Presence

**`PresenceService`** hooks `Ready` itself, because Discord drops the presence on every reconnect.
Lines go out via `SetCustomStatusAsync`, **not** `SetGameAsync`: a custom status renders verbatim,
whereas `ActivityType` verbs are prepended and localised to the *viewer* ("Watching le vide").
`SetGameAsync` with `ActivityType.CustomStatus` compiles and renders nothing — a custom status
carries its text in `State`, not `Name`.

## Hardcoded ids

These literal snowflakes are tied to one specific server: `AvailabilityService.OwnerId`; the other
leveling bot's id in `Helpers/Xp/LevelUpAnnouncement`; the custom emote ids in `Helpers/Core/Emotes`;
`XpTracker.ExcludedChannels`; `ShameModule.ExtraVoters`; the per-user maps in `BotResponses`
(`PersonalComebacks`, `RealNames`, `KnownGenders`, `TataId`, `FamilyNicknames`);
`PlynlingAnnouncer.DefaultGameChannelId`; `MorningGreetingService.DefaultChannelId`;
`AmbientService.IdleChannelIds` (the everyday channels that must all be quiet for an idle line);
`AmbientService.VoyagerChannelId` (where Voyager's letters land);
`RobotHeartService.EveStrictChannelId` (where « eve » means the game, so EVE needs WALL-E beside her);
the voice channels in `Helpers/Voice/VoiceRoom` (which spectator pool each one gets, and where she
waits for a session nobody has joined yet);
`Helpers/Core/HomeGuild.Id` (the home of her single-instance life — voice seat, Voyager, the
monthly digest — and the server where the `/config feature` switches default to on);
`Services/Core/BotsChannel.DefaultId` (« spam-bots », where her low-stakes posts go).

**On other servers.** Channel ids are global, so the hardcoded channel sets (`ExcludedChannels`,
`IdleChannelIds`, the defaults) are inert elsewhere: they only ever match home channels; `/config
show` lists them on the home server only. User ids are not: anything keyed by a person is gated by
`HomeGuild.Is(guildId)` — `ShameModule.HardcodedExtraVotersFor`, `BotResponses.RealNameFor`,
`PersonalComebacksFor`, `GenderFor` — except Papa (`OwnerId`) and Tata (`TataId`), whose tiers follow
them everywhere (`personality/people.md`).

**Per-server state in the singletons.** The home features other servers can switch on (`/config
feature`, see admin) keep their claims per guild in a dictionary under the service's one lock
(`AmbientService.GuildAmbient`, `MorningGreetingService`'s per-guild day and slot,
`QuokkaRaidService`'s activity ticks, `WeekendPollService`'s decisions, `VoiceSpectatorService`'s
line day, `WelcomeService`'s rush limit), the pattern of `QuizMasterService._plans`. Their loops walk
`_client.Guilds`, skip a guild whose feature is off or that is silenced, and **catch per guild**
(`Loop.EachAsync`). What
is hers alone stays process-wide: the wake decision after a crash (one wake, told on every server),
PiHealth's heat record and router outage (one decision, told in every ambient main channel), her
voice seat, Voyager. `morning-state.json` and `silence-state.json` are keyed by guild and read their
old one-server shape as home.

`ExcludedChannels`, `ExtraVoters` and `IdleChannelIds` are *floors*: `/config` can add to them but
never remove from them. The game, main and bots channels are *defaults*: a channel set with
`/config` replaces them, and clearing it falls back (see `admin.md`).
