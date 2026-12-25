using Discord;
using Discord.WebSocket;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// All of the bot's canned "personality" text lives in this folder, separated from
// the logic that decides when to use it. Lines flagged for string.Format use
// {0} = the target's name and {1} = the weekday; lines without placeholders are
// returned unchanged. Keep every formatted line free of literal { } braces
// (string.Format would choke on them).
// ---------------------------------------------------------------------------
// WHAT IS IN HERE
//
// BotResponses is one partial class split by category, one or more files per category, each
// under about 40 KB so it can be read whole. Each heading below names its files, as
// [Replies] for BotResponses.Replies.cs
// or [Replies.Intents] for BotResponses.Replies.Intents.cs. A heading naming several files
// spreads its pools over them in the order listed.
// Inside a file, each section is introduced by a "// ---- Title ----" banner, and
// the pools inside it are in the order shown. Names only, no line numbers: those
// go stale on the first edit. Grep the name to jump to it.
//
// ADDING A POOL? Put it in its file and section, and add it to this list too, or
// the list stops being trustworthy and the next person writes a second pool for
// something that already exists. A pool's initializer must not read another
// file's pool: static initialization order across partial files is undefined.
//
//   [Replies] Answering a human
//     Comebacks ................ reply to one of her messages
//     NiceReplies .............. the message read as kind
//     Greetings ................ the message read as a greeting
//     ReturningGreetings ....... the same, from someone back after three weeks (Papa: OwnerReturningGreetings)
//     LateReplyLines ........... a reply to one of her messages hours or days old (Papa: OwnerLateReplyLines)
//     Interrogations ........... @mentioned with nothing else to go on
//
//   [Replies.Edits] A message she answered, edited or deleted (ReplyWatchService)
//     EditRewrittenLines · EditDeletedLines · EditTurnedMeanLines · EditCoveredUpLines
//     OwnerEditLines · OwnerEditMeanLines .... Papa's
//
//   [Replies.Mentions] Answering a human: her name, said or mistaken
//     TalkedAboutLines ......... her name said without addressing her
//     TalkedAboutOwnerLines .... the same, from Papa
//     OwnerRaspberryNameLines .. Papa calls her « ma framboise »
//     OwnerChildNameLines ...... Papa calls her « ma fille »
//     BackbiteRoasts ........... her name said in a mean remark
//     RescueRoasts ............. the owner sics her on whoever he replied to
//     MistakenIdentityReplies .. mistaken for another bot
//     ReferenceComebacks ....... rare pop-culture one-liner
//
//   [Replies.Intents, Replies.Intents.BackAndForth] Answering what she was told (MessageCues.ReadIntent)
//     IntentLines .............. keyed by ChatIntent: « je t'aime », « pardon », « ça va ? »…
//     GoodbyeLines ............. « à plus », by the clock (ClockIntentLines, not in IntentLines)
//     DaytimeGoodnightLines .... « bonne nuit » in broad daylight: a nap
//
//   [Replies.Messages] Invitations, messages to pass on, what is said about her
//     IntentLines[Invite · Uninvite] « je t'invite » / « on t'invite pas » (InviteIntentLines)
//     RelayLines · RelayGreetingLines « dis à @Luca que… » / « dis bonjour à @Luca » (ChatterService.TryRelay)
//     RelayRefusedLines ........ the words were an insult: not carried
//     DefendedLines · OwnerDefendedLines « laissez syncs tranquille », her name untagged
//     OwnerWorksOnHerLines ..... Papa announcing tests or an update on her
//     TalkedAboutShipLines ..... ship talk about her, untagged
//     TalkedAboutDigLines ...... a dig behind her back that isn't an insult
//     TalkedAboutConsultedLines  « demande à syncs », « syncs saura »
//     TalkedAboutSidesLines · OwnerSidesLines « syncs est du côté de @Luca »
//     TalkedAboutLaughLines .... a laugh about her, untagged
//     TalkedAboutInsidesLines .. her logs, code or fans talked about, untagged
//     TypedCommandLines ........ « /visit syncs »: one of her commands written as a message
//
//   [Replies.Moments] The moments a stock answer would spoil
//     IntentLines[Grief] ....... « mon chat est mort » (MomentIntentLines)
//
//   [Replies.Week] The week in her greetings and goodbyes (GreetingLines, ClockIntentLines)
//     WeekGreetingLines · WeekGoodbyeLines .......... keyed by WeekMoment: Monday morning, Friday evening…
//     OwnerWeekGreetingLines · OwnerWeekGoodbyeLines  his twins
//
//   [Replies.Requests] Answering what she was told: requests, help, questions about her
//     RequestLines ............. keyed by RequestTopic: pointing at the command that does it
//     RequestCommands .......... each topic's command, as Papa's {2}
//     OpenAnswerLines .......... a word or two answering one of her open questions
//     SharingShrugLines ........ « j'ai mangé de la soupe » — « euh… ok ? », half the time
//     DoYouLoveMeGrudgeLines · DoYouLoveMeTreasureLines « tu m'aimes ? »: more bad bots, or more good bots
//     RememberMeOpeners ........ « tu te souviens de moi ? »: their name, before one of their ChatFactLines
//     HelpLines · HelpCommands « comment ça marche ? », pointing at /help or the topic's command
//     AboutHerLines ............ keyed by HerTopic: her age (in days), birthday, home, favourites, version
//
//   [Replies.Asks] Asks she answers with a verdict or a figure
//     ShipChatLines ............ « ship X et Y » in chat, around /ship's own answer
//     ShipBestMatchLines · ShipWorstMatchLines « c'est qui mon âme sœur ? »: the server-wide search
//     OpinionLines · PreferLines « t'en penses quoi de X ? » / « tu préfères X ou Y ? » (/rate's verdict)
//     ChoiceLines · TakeSidesLines · RateMeLines  « je fais quoi ? », « qui a raison ? », « tu me notes ? »
//     ChoiceManyLines .......... « choisis entre Valo, LoL et CS », « tire au sort entre @A, @B et @C »
//     SessionNextLines · SessionRunningLines · NoSessionLines  « c'est quand la prochaine session ? »
//     MyStatsLines · MyLevelEmptyLines · MyPlynlingEmptyLines  their own numbers, asked in chat
//     HowAreYouTempLines ....... « ça va ? » with her real temperature, on the Pi
//
//   [Replies.FollowOn] « et Luca ? », « pourquoi ? » right after one of her answers (ChatterService.FollowOn)
//     WhyLines · OwnerWhyLines · WhyAgainLines  « pourquoi ? » after anything, Papa's, the third in a row
//     WhyOpinionLines .......... keyed by RateFeeling: why that note
//     WhyChosenLines · WhyShipLines · WhyYesNoLines · WhyBlameLines  after a choice, a ship, a yes or no, a culprit
//     BlameAlsoLines ........... « et Luca ? » after a culprit
//     TheirStatsLines .......... keyed by MyStatsTopic, « et Luca ? » after their own numbers · TheirStatsEmptyLines
//     SessionOtherLines · SessionNoOtherLines  « et samedi ? » after a session
//     SessionRosterLines · SessionRosterYouLines  keyed by RollCall: « et Luca ? », « et moi ? » after a session
//     FollowOnWhoLines ......... a name she can't place, after numbers or a session
//
//   [Replies.RequestActions] Requests she acts on (ChatterService.Requests)
//     RequestActionLines ....... keyed by RequestTopic (Session, Tonight, Poll): her offer, {2} what she read
//     OwnerRequestActionLines .. his twin, any topic
//     RequestNotYoursLines ..... someone else pressing the asker's button (private, untagged)
//     TeamsNoVoiceLines ........ « fais des équipes » from someone in no voice channel
//
//   [Replies.ChatActions] Acting on what exists, asked in chat (ChatterService.Actions)
//     SnoozeLines .............. « dans 10 min » replied to one of her reminders
//     SignupJoinLines · SignupMaybeLines · SignupDeclineLines  « inscris-moi samedi », « je viens pas »
//     SessionWhichLines · NoSessionComingLines  a session that could be several, or none
//     ReminderCancelledLines · RemindersAllCancelledLines · ReminderMovedLines · ReminderMoveWhenLines
//     RemindersSentLines · NoRemindersLines · ReminderWhichLines  « mes rappels ? », by DM
//     SessionMoveOfferLines · SessionCancelOfferLines · SessionMoveWhenLines  to its organiser
//     GiveawayOfferLines · GiveawayWhatLines  « lance un giveaway : … » (staff)
//     QuizOfferLines ........... « lance un quiz »
//     UndoneLines · NothingToUndoLines  « annule ça »: her last action taken back, or nothing to
//     NoOpenVoteLines · VoteNoMatchLines · VoteWhichLines · VoteAlreadyLines · VoteCastLines  « je vote pizza »
//     UnvoteLines · NoVoteToRemoveLines  « retire mon vote (pour pizza) »
//     SlotsOfferLines · SlotsWhenLines  « trouve un créneau… » (a /when)
//     PayOfferLines ............ « donne 50 cailloux à @Luca »
//     ChallengeOfferLines · ChallengeHerOfferLines · QuoteOfferLines  « je défie @Luca au morpion »
//     TopLines · TopEmptyLines . « qui est premier ? »
//
//   [Replies.Conversation] Answering one of her own posts (HerMessages)
//     ReplyContextLines ........ keyed by ReplyContext: the welcome, the late call, the poll…
//     MorningHelloGreetedLines . the hello greeted back, by day; Owner…, Tata…, Chouchou… twins
//                                (MorningHelloGreetedPool picks by HelloGreeter)
//     FunFactReactionLines ..... a reply under the hello struck by its fun fact (MessageCues.ReactsToFact)
//
//   [Replies.Conversation] Long back-and-forths (ConversationStreak)
//     StreakNudgeLines ......... the third insult or empty message
//     StreakEndLines ........... the fifth: she ends it
//     StreakSulkReactions ...... her only answer while it stays ended
//
//   [Replies.Records] Her records, quoted — ChatFactLines, keyed by ChatFact (Helpers/Personality/ChatFacts)
//
//   [Replies.Verdicts] Reacting with an emote instead of words
//     NiceReactions · MeanReactions · GreetingReactions
//     EnergyDrinkReactions ..... Monster or an energy drink mentioned, every time
//     OwnerReactions ........... him, whatever he wrote
//
//   [Replies.Verdicts] Verdicts on her ("good bot" / "bad bot" / "good girl" / "bad girl")
//     BadBotReplies · BadBotRepliesOwner
//     BadGirlReplies · BadGirlRepliesOwner
//     GoodGirlReactions · GoodGirlReactionsOwner
//     TurnaboutBoyLines · TurnaboutGirlLines · TurnaboutNeutralLines
//                              ... the ~1-in-100 spoken answer to praise
//
//   [Replies.Verdicts] Self-preservation — ShutdownThreatOwner · ShutdownThreatTata · ShutdownThreatReplies · BanThreatOwner · BanThreatTata · BanThreatReplies
//
//   [Family, Family.OwnerIntents] Rodhengard (the owner)
//     OwnerGreetings ........... mentioned  |  OwnerComebacks ..... replied to
//     OwnerMeanReplies ......... him being mean to her
//     OwnerIntentLines ......... his twins of IntentLines (ça va, tu fais quoi, je t'aime, pardon, bonne nuit,
//                                peut-être, t'es un bot, t'as raison, t'as tort, t'es là, merci,
//                                je m'ennuie, t'as un crush, son âge et sa maison, fais genre, sa journée,
//                                oui, non, tu m'aimes, tu te souviens de moi, t'es fâchée,
//                                je t'invite, on t'invite pas, un deuil)
//     OwnerGoodbyeLines ........ his goodbye, by the clock  |  OwnerDaytimeGoodnightLines .. his nap
//     OwnerRequestLines ........ his requests, with the command as {2}
//     OwnerVersionLines ........ him asking her version, with it as {2}
//     OwnerAbsentNotices ....... someone pinged him while away
//     OwnerReplyHeralds · OwnerAnnouncementHeralds ... /debug tell and dm heralds
//     OwnerReportLines ......... /debug answers, reporting for duty
//     OwnerDigestLines ......... the monthly digest in his DMs, {0} = the month
//     DigestQuietLines ......... a digest's « À regarder » with nothing to look at (his or Tata's)
//     OwnerReportDutyLines ..... /report asked by him, on top of the card
//
//   [Family.Tata] Tata (Analuz)
//     TataId ................... her id, the single source of truth
//     TataGreetings (mentioned) · TataReplies (replied to)
//     TataIntentLines .......... « tu m'aimes ? », « tu te souviens de moi ? » from her
//     TataReportLines .......... /report asked by her, on top of the card
//     TataDigestLines .......... the monthly digest in her DMs, {0} = the month
//
//   [Bribes] What cailloux buy from her
//     ChouchouGreetings (mentioned) · ChouchouReplies (replied to) ... a /bribe chouchou, paid warmth
//     ChouchouReactions ........ her reactions to a chouchou's messages
//     DedicationLines .......... the morning hello on a /shoutout winner's day, {0} = their mention
//     DedicationCredits ........ or the classic hello, ending on a big-up to the winner (60 % of those days)
//
//   [Jar] The jar's goals reached (/jar give), said in the bots channel
//     JarDoubleDailyLines ...... a double /daily day unlocked, {0} = the giver, {1} = the date
//     JarFeastLines ............ every Plynling fed a truffle, {1} = how many
//     JarGiveawayLines ......... her cailloux giveaway, the card follows
//
//   [Lottery] The Sunday draw (/arcade lottery), said in the bots channel
//     LotteryWinLines .......... a player won, {0} = their mention (pinged), {1} = what they take
//     LotteryGloatLines ........ her own free ticket won, {0} = the burned pot
//
//   [Rivals, Rivals.Announcements] Other bots
//     JealousLines · JealousLinesOwner ... praise went to a rival
//     RivalMutters ............. a rival posted
//     RivalLevelUpLines ........ a level-up on the rival's XP system
//     RivalJoinLines ........... a new bot joined the server (WelcomeService)
//
//   [Commands, Commands.Work, Commands.Economy, Commands.Quiz] Commands
//     XpLevelUpLines ........... /level
//     StaffReportLines ......... /report asked by other staff: suspicious, on top of the card
//     YesLines · NoLines ....... /yesno
//     ShameVoteLines · ShameSelfVoteLines ............ /shame
//     ShameEmptyMalfaisant · ShameEmptyBanni · ShameEmptyPerfide
//     ShameEmptyHysterique · ShameEmptyIndigne
//     GiveawayDrawLines · GiveawayEmptyLines ......... /giveaway
//     WarnDmLines .............. /admin warn, the DM to the person warned
//     PremiumPaywallLines → PremiumRevealLines ... the premium easter egg: the fake paywall, then its edit
//     WorkLines ................ /work
//     WorkGraceLines ........... on top of a /work paid a few minutes early (the once-a-day grace)
//     WorkReadyLines ........... the DM when /work is ready again (WorkReminderService)
//     DailyReadyLines .......... the morning DM when /daily is still unclaimed (DailyReminderService)
//     DailyLines ............... on top of a /daily claim; Owner…, Tata…, Chouchou… twins
//                                (DailyPool picks by who claims)
//     QuizIntroLines ........... on the card of her pop quiz (QuizMasterService)
//     QuizWinLines · QuizOwnerWinLines ............... someone found it / Papa found it
//     QuizTimeoutLines ......... nobody found it in an hour
//     QuizCrownLines · QuizCrownSharedLines · QuizCrownOwnerLines  Monday's Grosse tête (QuizCrownService)
//     QuizWrongLines · QuizAlreadyTriedLines ......... a wrong / second button click (ephemeral)
//
//   [Scheduling, Scheduling.Commands] Organising
//     SessionLateCallLines ..... ten minutes into a session, to who isn't in voice (SessionAttendanceService)
//     SessionLateCallSeatedLines  same, when she has been in voice since before the start
//     SessionSpotFreedLines .... DM to the « peut-être » of a full session when a place opens
//     SessionMaybeNudgeLines ... DM to the « peut-être » about an hour before (ReminderService)
//     SessionRecapLines · SessionRecapFullLines ... the roll call after it, someone missing / everyone came
//     WeekendPollLines ......... her Wednesday poll (WeekendPollService)
//     WeekendPollResultLines · WeekendPollDeadLines ... it closed with votes / with none (ReminderService)
//     PollClosedSlotLines · VoteClosedResultLines · PollClosedEmptyLines ... someone else's poll / vote closed on its own (ReminderService)
//     WelcomeLines ............. someone joined (WelcomeService)
//     WelcomeRushLines ......... too many arrivals in an hour
//     ReminderSetLines ......... /remindme's confirmation
//     ReminderLines · ReminderLateLines ... the reminder itself, on time / late (PersonalReminderService)
//     ReminderForSetLines ...... « rappelle à @Luca de… », her confirmation to the asker
//     ReminderForLines · ReminderForLateLines ... that reminder, pinged in the channel, on time / late
//     ReminderForUnknownLines · ReminderForAmbiguousLines · ReminderForBotLines ... a name she can't place, or a bot
//     TeamsDrawLines · TeamNames ... /teams
//     TonightCardLines · TonightExpiredLines ... /tonight's card, open / closed at midnight
//     TonightThresholdLines .... /tonight reached its minimum
//
//   [Scheduling.Cards] Under her cards (CardReplyService)
//     CardRepostLines · CardRepostTooSoonLines ... « remonte-le »: brought back / just was
//     CardRepostAllLines · CardRepostNoneLines ... « syncs remonte tous les sondages » / nothing open here
//     CardClosedLines .......... a card that is over
//     CardRallyLines · CardRallyNamedLines · CardRallyAllDoneLines ... « votez ! »: to the room / the tagged who haven't / who have
//     CardDoneSeenLines · CardDoneLiarLines ... « j'ai voté »: true / not on the card
//     CardDoneAnonymousLines ... « j'ai voté » under an anonymous poll: she neither confirms nor denies
//     CardTextClickLines · CardTextAnsweredLines ... an answer typed: not clicked / clicked too
//     CardStatusLines .......... « c'est quand ? », « qui vient ? »
//
//   [FunCommands, FunCommands.Ship, FunCommands.ShipCharacters, FunCommands.Specials, FunCommands.BlameRecapWyr] /rate, /ship, /blame, /recap, /wouldyourather
//     RateBand0Lines … RateBand4Lines + RateBand(score) ... /rate, by score band
//     RateHerselfLines · RateOwnerLines · RateOwnerSelfLines · RateTataSelfLines · RateCrushLines · RateNemesisLines · RateDevilLines
//     · RateGodLines · RateTataLines · RateRoutierLines · RateMitrailletteLines ... /rate's fixed verdicts
//     RateSpecialLines (per RateSpecial) ... /rate's small verdicts, a few lines each
//     ShipBand0Lines … ShipBand5Lines + ShipBand(percent) ... /ship, by percent band
//     ShipSelfLines · ShipHerselfPapaLines · ShipHerselfQuokkaLines · ShipHerselfOtherLines
//     · ShipHeartLines (per robot-heart character) · ShipWallEEveLines · ShipPapaLines · ShipNemesisLines ... /ship's fixed verdicts
//     ShipCoupleLines (per ShipCouple) · ShipRivalsLines · ShipEveElsewhereLines · ShipWallEJealousLines ... /ship's small verdicts
//     BlameLines · BlameSelfLines · BlameQuokkaLines · BlameNobodyLines ... /blame
//     BlameOnPapaLines → BlamePapaDodgeLines · BlamePapaDodgeQuokkaLines ... /blame's slip on Papa, then its edit
//     RecapLines (per RecapProfileKind) · RecapOwnerLines · RecapHerselfLines ... /recap's last line
//     WouldYouRatherDilemmas · WyrIntroLines · WyrUnanimousLines · WyrTieLines · WyrLandslideLines
//     · WyrCloseLines · WyrNobodyLines · WyrHerPickLines ... /wouldyourather
//
//   [Community] Free Steam games
//     FreeGameLines ............ above the card of a Steam game turned free to keep (SteamFreeGamesService)
//
//   [Arcade, Arcade.MoreGames] /arcade games and Quokka's visits
//     DuelChallengeLines · DuelOwnerWarningLines · DuelHerAcceptLines · DuelAcceptedLines
//     DuelDeclinedLines · DuelWithdrawnLines · DuelTieLines · DuelDrawLines
//     DuelWinLines · DuelHerWinLines · DuelBrokeLines · DuelExpiredLines · DuelAbandonedLines ... /arcade duel
//     ChallengeSelfLines · ChallengeBotLines .......................... a duel or a board nobody can play
//     HeistIntroLines · HeistBeatOneLines · HeistBeatTwoLines · HeistBeatThreeLines
//     HeistSuccessLines · HeistFailLines · HeistBrokeLines · HeistCooldownLines ... /arcade heist
//     RaceIntroLines · RaceStartLines · RaceLeadLines · RaceWinLines · RaceNoRunnersLines · RaceAsleepLines ... /arcade race
//     CrashIntroLines · CrashBoomLines · CrashGroundedLines · CrashEmptyLines ... /arcade crash
//     BlackjackDealLines · BlackjackWinLines · BlackjackLoseLines · BlackjackBustLines
//     · BlackjackPushLines · BlackjackNaturalLines ... /arcade blackjack
//     BombIntroLines · BombLitLines · BombPassLines · BombBoomLines · BombCancelLines ... /arcade bomb
//     QuoteIntroLines · QuoteWinLines · QuoteTimeoutLines · QuoteWrongLines · QuoteSelfLines · QuoteNothingLines ... /arcade quote
//     TempIntroLines · TempWinLines · TempCancelLines · TempNoSensorLines ... /arcade temperature
//     BoardChallengeLines · BoardHerStartLines · BoardWinLines · BoardHerWinLines · BoardBeatHerLines
//     · BoardDrawLines · BoardHerDrawLines · BoardForfeitLines · BoardTimeoutLines · BoardCheatLines
//     · BoardExpiredLines · BoardDeclinedLines ... /arcade puissance4 · morpion
//     QuokkaRaidLines · QuokkaHitLines · QuokkaFledLines · QuokkaTooLateLines ... Quokka's visits (QuokkaRaidService)
//
//   [Elsewhere, Elsewhere.FunFacts(.Tech · .World · .Culture · .Oddities)] Elsewhere
//     PresenceFillers .......... the rotating status line
//     MorningGreetings ......... the daily hello (MorningGreetingService)
//     MorningFunFacts .......... added under it (joined from one method per FunFacts theme file)
//     BirthdayGreeting ......... replaces both on 16 June (her age)
//     BreakdownIntroRoast · BreakdownIntroNice · BreakdownIntroCake
//                              ... the line it cuts off mid-word
//     Breakdown ................ the easter egg
//
//   [Ambient, Ambient.Wake, Ambient.Voice] Ambient — AmbientService, PiHealthService, and PresenceService at night
//     NightPresenceFillers ..... her status from 1:00 to 7:00
//     HotPresenceFillers ....... her status when the Pi runs hot
//     SeatPresenceLines · SeatPresenceOwnerLines ... her status while she sits in voice / with Papa there
//     SeatStreamPresenceLines .. same, while someone streams in her call
//     NightLines ............... the 3 a.m. line
//     NightScoldLines .......... answering it before 5:30 (ResponsePicker)
//     IdleLines · IdleEditLines  a long daytime silence (edit = Before, then After)
//     SeenReactions ............ a late reaction on the last message
//     PowerCutWakeLines · CrashWakeLines ... after a stop that wasn't one (PiHealthService)
//     GlitchWakeLines .......... same, corrupted then edited clean (Glitched, then Recovered)
//     RouterReturnLines · RouterReturnQuietLines ... back after a long gateway outage
//     HeatRecordLines .......... the Pi beat its heat record
//     HealthFineLines · HealthHotLines · HealthShakenLines ... the line on top of /health, by
//                              PiHealth.Mood
//     VoiceSpectatorGeneralLines · VoiceSpectatorGamingLines · VoiceSpectatorCinemaLines
//     · VoiceSpectatorStudyLines ... a long voice session just ended, by room (VoiceSpectatorService)
//     VoiceSpectatorSeatedLines  same, when she sat in the call herself (VoiceSeatService)
//     VoiceKickPoutLines · VoiceKickAngryLines ... thrown out of a call: she pouts / comes back
//     VoiceRivalRefuseLines · VoiceRivalSeatedLines ... another bot in the call: she refuses / grumbles
//     OwnerBedtimeLines ........ Papa still in voice at night: she sends him to bed
//
//   [Milestones] A channel's 1 000th, 10 000th… message, reached live (ChannelMilestoneService)
//     MilestoneLines ........... a person reached it  |  MilestoneBotLines .. another bot  |  MilestoneSelfLines .. her
//
//   [Lore, Lore.HeartVanish, Lore.Voyager] Synthia, her robot heart, Voyager
//     SynthiaReactions · SynthiaVanishLines · SynthiaEditLines ... « Synthia » said (SynthiaService)
//     HeartReactions · HeartLines · HeartVanishLines · HeartEditLines ... one of her robot heart
//                              named (RobotHeartService), keyed by HeartCharacter
//     VoyagerLetterLines · VoyagerAnswerLines · VoyagerCrossingLine ... Voyager 1 writes to her
//                              (AmbientService; light time from Helpers/Personality/Voyager)
//
//   [Minecraft, Minecraft.Orders, Minecraft.Errands, Minecraft.Activities, Minecraft.FreeTime] Her body on the Minecraft server (MinecraftBodyService)
//     In game, said in Minecraft's chat: plain text, ≤ 256 characters, no emotes or stickers
//       McArrivalLines · McLeavingLines ... she logs in / out
//       McDeathLines ............. keyed by McDeathKind, {0} = who died (Self: her own death)
//       McHitByPlayerLines ....... a player hit her, {0} = who
//       McAdvancementLines ....... someone earned an advancement, {0} = who
//       McNightLines ............. night falls
//     In game, answering an order (McCommand), {0} = who asked
//       McComeAckLines · McFollowAckLines · McStayAckLines ... she obeys
//       McArrivedLines ........... she got there
//       McTooFarLines · McNoPathLines · McLostLines ... out of sight / no way / lost while following
//       McGoToAckLines · McGoToArrivedLines · McTripTooFarLines ... coordinates, {1} = them
//       McGuardAckLines · McGuardKillLines ... protecting a player / a monster down
//       McCollectAckLines · McCollectDoneLines · McCollectKeptLines · McCollectEmptyLines
//       · McCollectNoneLines · McCollectNoToolLines ... gathering, {1} = how many, {2} = McResourceNames
//       McSleepLines · McNoBedLines · McNotNightLines · McBedFailedLines ... going to bed
//       McCalledLines ............ called by name with no order she knows: « oui ? »
//       McPraisedLines · McThankedLines ... « gg syncs » / « merci syncs »
//       McHarvest{Ack,Done,Kept,Empty,None}Lines ... harvesting, {1} = how many, {2} = McCropNames
//       McFarmAckLines · McFarmNoneLines · McFarmNoChestLines ... keeping a farm
//       McCropNames .............. what she harvests (« du blé »): data, not a pool
//       McBusyLines · McTakenLines ... she's working for someone else / family took her from someone (McClaim)
//       …Owner · …Tata twins ..... Papa's and Tata's versions of the person-aimed pools (McFamily)
//       McSeekMetLines… · McSeekMissLines… (Owner/Tata only) ... walking up to them after arriving
//       McResourceNames .......... what she gathers, as a partitive (« du bois »): data, not a pool
//
//   [Plynlings, Plynlings.Play, Plynlings.Death, Plynlings.Mascot, Plynlings.Rpg] Plynlings — every pool is a GenderedLines (M/F halves), picked with .For(p.Gender)
//     Care, shown on the card
//       PlynlingAdoptLines ..... a new Plynling
//       PlynlingFeedLines · PlynlingPetLines · PlynlingBathLines · PlynlingMedicineLines
//       PlynlingPassionTaughtLines ..... /plynling passion
//     Play
//       PlynlingPlayPlayerWonLines · PlynlingPlayPlayerLostLines ... end of a /plynling play game
//     Typed passion — the twins for a Plynling with a typed passion (PlynlingPassions.PickLines)
//       PlynlingPetTypedLines · PlynlingFeedTypedLines
//       PlynlingThoughtTypedLines · PlynlingDreamTypedLines ... /plynling view's thought bubble, awake / asleep
//     Sickness and death
//       PlynlingSickWarningLines ...... DM when it falls sick
//       PlynlingWarningLines ......... the ~12h DM before death
//       PlynlingIllnessDeathLines · PlynlingDeathLines · PlynlingAbandonLines · PlynlingResurrectLines
//                              ... public, game channel
//     Staff actions — PlynlingStaffFreezeDms · PlynlingStaffThawDms · PlynlingStaffRenameDms
//                     · PlynlingStaffPassionResetDms
//     Ping-Qilin, her own (plain arrays: she is always a girl, so no M/F halves)
//       MascotPetLines · MascotFeedLines · MascotViewLines · MascotWelcomeLines · MascotBadgeLines
//
//   [this file] Per-person data and lookups (not pools)
//     PersonalComebacks ........ per-user roast lines
//     FamilyNicknames + DisplayNameFor(ulong, string) / DisplayNameFor(IUser)
//     PersonGender + KnownGenders + GenderFor ... seeded from confirmation, never inferred from a name
//     RealNames + RealNameFor .. real first names, used by the breakdown reveal
// ---------------------------------------------------------------------------
internal static partial class BotResponses
{
    // ---- Per-person data and lookups (not pools) ------------------------------------------------

    // Per-person extra comebacks, keyed by Discord user ID. These are folded into
    // that user's normal pool (twice, for double weight), so each custom line has
    // the same odds as any other. Same {0}=name / {1}=weekday formatting.
    // Read only through PersonalComebacksFor: home in-jokes stay on the home server.
    private static readonly Dictionary<ulong, string[]> PersonalComebacks = new()
    {
        [324768221372743681] = new[]    // Amandine
        {
             $"Bah alors, il est où Quokka 3.0 ? {Emotes.Noice}",
             "Tu veux quoi le nain ? UwU",
             "Qu'est-ce qu'elle dit le nabot ? >:3",
             "T'aimais pas trop la soupe toi, hein ? (˶˃ ᵕ ˂˶)",
             "Va dormir, on voit que tu manques de sommeil ദ്ദി◝ ⩊ ◜.ᐟ",
             "MiskIna",
             "Je sais où tu habites ... Amandine 👁👄👁️",
             "C# .NET > Java",
             "Bīng qílín",
             "冰淇淋",
             "-20 Social Credits"
        },
        [1254455405443027016] = new[]    // Jessy
        {
            "Quel goût ça a le hérisson ?",
            "Retourne voler des câbles toi (˶ᵔ ᵕ ᵔ˶)",
            "Je sais où tu habites ... Jessy 👁👄👁️",
        },
        [379749588480819218] = new[]    // Luca DM
        {
             "Tu veux quoi le nain ? UwU",
             "Qu'est-ce qu'il dit le nabot ? >:3",
             "T'aimais pas trop la soupe toi, hein ? (˶˃ ᵕ ˂˶)",
             "Je sais où tu habites ... Luca 👁👄👁️",
             "Mais lâche-moi, va draguer quelqu'un d'autre T_T",
             "Mais lâche-moi, va draguer quelqu'un d'autre T_T",
             "Mais lâche-moi, va draguer quelqu'un d'autre T_T",
             "Mais lâche-moi, va draguer quelqu'un d'autre T_T",
             "Mais lâche-moi, va draguer quelqu'un d'autre T_T",
        },
        [324202619079884801] = new[]    // Julien
        {
            "Bébouuuu (˶ᵔ ᵕ ᵔ˶)"
        },
        [870553611644596305] = new[]    // Amaury
        {
            "Pssshhht, au panier ! >:3",
            "Au moins tu sais dessiner hein ദ്ദി◝ ⩊ ◜.ᐟ",
            "Ce soir, c'est lapin aux pruneaux UwU",
            "Ok. 👍",
            "Ok. 👍",
            "ദ്ദി◝ ⩊ ◜.ᐟ",
            "ദ്ദി◝ ⩊ ◜.ᐟ",
            "Je sais où tu habites ... Amaury 👁👄👁️",
        },
        [TataId] = new[]    // Analuz (Tata)
        {
            "Un grand pouvoir implique de grandes responsabilités. Dommage c'est tombé sur la mauvaise personne (˶ᵔ ᵕ ᵔ˶)",
            "Merci pour les accès, je vais pouvoir faire des bêtises maintenant UwU",
            "Ok. 👍",
            "Ok. 👍",
            "ദ്ദി◝ ⩊ ◜.ᐟ",
            "ദ്ദി◝ ⩊ ◜.ᐟ",
            "Je sais où tu habites ... Analuz 👁👄👁️",
        },
        [740237802649944074] = new[]    // Sandra
        {
            "2,10 mètres et toujours pas à la hauteur :3",
            "Retourne prendre les pieds de tes potes en photo toi (˶˃ ᵕ ˂˶)",
            "Oh derrière toi regarde ! Des pieds ! UwU",
            "Je sais où tu habites ... Sandra 👁👄👁️",
            "Je vais te goumer (˶ᵔ ᵕ ᵔ˶)",
            $"Kilou kilou ! {Emotes.HiCat}{Emotes.HiCat}{Emotes.HiCat}",
        },
        [789545863105478716] = new[]    // Léa
        {
            "Va manger tes morts espèce de schlag UwU",
            "Va manger tes morts espèce de schlag UwU",
            "Va manger tes morts espèce de schlag UwU",
            "Je sais où tu habites ... Léa 👁👄👁️",
        },
    };

    /// <summary>
    /// Someone's personal comebacks, or null. Home in-jokes about home people, so they are
    /// home-server only — except Tata's, which are part of her tier and follow her like the
    /// rest of it (the owner's call). A DM (null guild) is not the home server.
    /// </summary>
    public static string[]? PersonalComebacksFor(ulong userId, ulong? guildId) =>
        (HomeGuild.Is(guildId) || userId == TataId)
        && PersonalComebacks.TryGetValue(userId, out var lines) ? lines : null;

    // Overrides the Discord display name entirely for specific people, wherever a
    // reply addresses them by name. Separate from RealNames below, which is only for
    // the breakdown reveal and wants an actual human name for the "mask slipping"
    // effect — this one is for everyday address, so "Tata" reads as her name rather
    // than her Discord nickname in every line that would otherwise use it.
    public static readonly Dictionary<ulong, string> FamilyNicknames = new()
    {
        [TataId] = "Tata",
    };

    // The name to address someone by, or the caller's Discord-resolved fallback when
    // they have no family override.
    public static string DisplayNameFor(ulong userId, string fallback) =>
        FamilyNicknames.TryGetValue(userId, out var name) ? name : fallback;

    /// <summary>
    /// The name to address someone by: a family nickname if they have one, else their
    /// server nickname, else their global display name, else their username.
    /// </summary>
    /// <remarks>
    /// This overload exists because that fallback chain was written out at six separate
    /// call sites — in ChatterService, BotFeedbackTracker (twice), RivalryService,
    /// XpTracker and ShameModule. Every one of them fed the result straight into the
    /// lookup above, so the chain was duplicated for no reason other than that it had
    /// nowhere to live. Fixing only some of them is how she ends up called "Tata" in
    /// one reply and "Analuz" in the next.
    /// </remarks>
    public static string DisplayNameFor(IUser user) =>
        DisplayNameFor(user.Id,
            (user as SocketGuildUser)?.Nickname ?? user.GlobalName ?? user.Username);

    /// <summary>Which "good ___" the rare praise turnabout addresses someone as.</summary>
    public enum PersonGender { Boy, Girl }

    // Who BotFeedbackTracker's rare praise turnabout (see TurnaboutBoyLines /
    // TurnaboutGirlLines) knows to gender, and who it leaves for
    // TurnaboutNeutralLines instead.
    //
    // Not name-based — a Discord username or first name is not a stated pronoun, and
    // guessing from one is exactly the mistake to avoid. Every entry below is either
    // grounded in ordinary text elsewhere in this file (Rodhengard is "papa" throughout
    // OwnerGreetings/OwnerComebacks, Analuz is "ma {0}" throughout TataGreetings) or was
    // told to us directly. The name comments are RealNames' own — same people, same
    // ids, same "Luca (Noel)" / "Luca (DeMarzo)" disambiguation — kept here only so a
    // reviewer doesn't have to cross-reference the other dictionary to know who a row
    // is about. Literal snowflakes tied to this one server, like RealNames and
    // PersonalComebacks.
    private static readonly Dictionary<ulong, PersonGender> KnownGenders = new()
    {
        [AvailabilityService.OwnerId] = PersonGender.Boy,   // Romain
        [779321171212632097] = PersonGender.Girl,           // Lorena
        [440549759896387585] = PersonGender.Boy,            // Tristan
        [177049957818302464] = PersonGender.Boy,            // Filipe
        [190161336942985227] = PersonGender.Boy,            // Luca (Noel)
        [776865978461716481] = PersonGender.Girl,           // Laura
        [324768221372743681] = PersonGender.Girl,           // Amandine
        [379749588480819218] = PersonGender.Boy,            // Luca (DeMarzo)
        [324202619079884801] = PersonGender.Boy,            // Julien
        [806645845700771900] = PersonGender.Girl,           // Natacha
        [1254455405443027016] = PersonGender.Boy,           // Jessy
        [870553611644596305] = PersonGender.Girl,           // Amaury
        [740237802649944074] = PersonGender.Girl,           // Sandra
        [244488217506742273] = PersonGender.Boy,            // Axel
        [789545863105478716] = PersonGender.Girl,           // Léa
        [398078210300182538] = PersonGender.Boy,            // Tsif
        [758322880365723698] = PersonGender.Girl,           // Christina
        [TataId] = PersonGender.Girl,                       // Analuz
        [95119591247716352] = PersonGender.Boy,             // Mickaël
        [879359351284957234] = PersonGender.Boy,            // Gianni
        [476513074698911768] = PersonGender.Girl,           // Marguerite
        [909463746584383519] = PersonGender.Boy,            // Alexis
        [202512424744517632] = PersonGender.Boy,            // Nox
        [624617392965812237] = PersonGender.Boy,            // Noah
        [399689079022813196] = PersonGender.Girl,           // Alicia
        [689127159662510089] = PersonGender.Girl,           // Soleyne
        [1306999240286933022] = PersonGender.Girl,          // Mirella
        [721702021886902293] = PersonGender.Boy,            // Danilo
    };

    /// <summary>
    /// The pool the rare praise turnabout should draw from for this person — null for
    /// anyone not in <see cref="KnownGenders"/>, which callers read as "use the neutral
    /// pool" rather than as a failure. Home-server only: what home people told us isn't
    /// carried to another server (a DM is not the home server); Papa and Tata follow.
    /// </summary>
    public static PersonGender? GenderFor(ulong userId, ulong? guildId) =>
        (HomeGuild.Is(guildId) || IsFamily(userId))
        && KnownGenders.TryGetValue(userId, out var gender) ? gender : null;

    // Papa and Tata: their tiers follow them to every server (the owner's call).
    private static bool IsFamily(ulong userId) =>
        userId == AvailabilityService.OwnerId || userId == TataId;

    // Real first names, keyed by Discord user ID. Used by the breakdown reveal.
    private static readonly Dictionary<ulong, string> RealNames = new()
    {
        [345917214966415362] = "Romain",
        [779321171212632097] = "Lorena",
        [440549759896387585] = "Tristan",
        [177049957818302464] = "Filipe",
        [190161336942985227] = "Luca",  // Noel
        [776865978461716481] = "Laura",
        [324768221372743681] = "Amandine",
        [379749588480819218] = "Luca",  // DeMarzo
        [324202619079884801] = "Julien",
        [806645845700771900] = "Natacha",
        [1254455405443027016] = "Jessy",
        [870553611644596305] = "Amaury",
        [740237802649944074] = "Sandra",
        [244488217506742273] = "Axel",
        [789545863105478716] = "Léa",
        [398078210300182538] = "Tsif",
        [758322880365723698] = "Christina",
        [TataId] = "Analuz",
        [95119591247716352] = "Mickaël",
        [879359351284957234] = "Gianni",
        [476513074698911768] = "Marguerite",
        [909463746584383519] = "Alexis",
        [202512424744517632] = "Nox",
        [624617392965812237] = "Noah",
        [399689079022813196] = "Alicia",
        [689127159662510089] = "Soleyne",
        [1306999240286933022] = "Mirella",
        [721702021886902293] = "Danilo",
    };

    // Real first name for a user, or the supplied fallback when unknown. Home-server only,
    // with no family exception: a real name never shows on another server or in a DM.
    public static string RealNameFor(ulong userId, ulong? guildId, string fallback) =>
        HomeGuild.Is(guildId) && RealNames.TryGetValue(userId, out var name) ? name : fallback;
}
