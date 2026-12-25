using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;
using static Check;
using static Sections;

// Checks for how SYNCS reads chat (MessageCues, Opinion, ShipAsk), the pools that answer it, and
// the listening pieces around them. No test framework on purpose: a console that prints only what
// fails plus a few summary lines, and exits 1 on any failure.
//
//     dotnet run --project tests/ProjectSYNCS.Checks                                    all of them
//     dotnet run --project tests/ProjectSYNCS.Checks -- only TextChecks,RuleChecks      those sections alone
//
// Run it before shipping a change to the cues or the pools. Add a case for every misfire found in
// the wild, next to the section it belongs to: each file below holds a run of sections, under
// ~40 KB so it can be read whole. What they share (the failure count, the internals reached by
// reflection) is in Check.cs.
//
// First: the story files the catalog compiles are the repo's, not a copy in bin. Many sections touch
// PlynlingEvents.All, whose first read loads them.
Console.OutputEncoding = new System.Text.UTF8Encoding(false);
StoryCatalog.Folder = Path.Combine(StoryChecks.RepoRoot(), "ProjectSYNCS", "Stories");
VisitCatalog.Folder = VisitChecks.ShippedFolder;
// Likewise the painter's layers: every card built with a dressed Plynling draws from them.
PlynlingPainter.AssetsRoot = AccessoryArtChecks.LayersRoot;

// 1–7. Her text pools and dictionaries, sulk reactions, ReadIntent's table, conversation streaks and
// listening, ChatFacts, and the opinions, ratings and ship readings. ChatPoolChecks.cs.
Section(ChatPoolChecks.Run);

// 8–15. /debug answers, widened cues and the misfires they must not cause, the chat sweeps, Sharing and Ship.
// ChatCueChecks.cs.
Section(ChatCueChecks.Run);

// 16–21. Every intent under six variants, mentions and quotes, Disbelief, the widened weak intents,
// Down/ShouldI/Joke/Blame/Love, yes and no under her questions. ChatIntentChecks.cs.
Section(ChatIntentChecks.Run);

// 21b–22. The schedule, numbers, dice and the other small asks, and Papa's pet names. ChatAskChecks.cs.
Section(ChatAskChecks.Run);

// 23. /report and the monthly digest: windows, when the digest is due, the session cards. ReportChecks.cs.
Section(ReportChecks.Run);

// 24–32. /report's activity keys and counts, every card at its worst, quiz, Plynlings, emotes, sleeping
// members, and the line on top. ReportCardChecks.cs.
Section(ReportCardChecks.Run);

// 33–34. The monthly digest: « Le mois en bref » and its honesty. DigestChecks.cs.
Section(DigestChecks.Run);

// Minecraft: when she joins and leaves, how she reads deaths, and her in-game orders. McOrderChecks.cs.
Section(McOrderChecks.Run);

// Minecraft orders, continued: remembered and other people's places, the sweep of game-chat wordings and the
// misreads it found, more materials. McOrderSweepChecks.cs.
Section(McOrderSweepChecks.Run);

// Minecraft: what she carries, SRV, her family in game, hit streaks, claims, and her in-game pools.
// McGameChecks.cs.
Section(McGameChecks.Run);

// Minecraft talk (McTalkReader, McChat.Game), and a call always getting words. McTalkChecks.cs.
Section(() => McTalkChecks.Run(args));

// /minecraft (MinecraftModule and Helpers/Minecraft), and the picker's narrow pick for game chat.
// MinecraftModuleChecks.cs.
Section(MinecraftModuleChecks.Run);

// Replies under her cards (MessageCues.ReadCardReply). CardReplyChecks.cs.
Section(() => CardReplyChecks.Run(args));

// 34. Member badges. BadgeChecks.cs.
Section(BadgeChecks.Run);

// 35–40, 44. /remindme times, quiz typed answers, blackjack, board games, the XP curve, cailloux and the
// daily streak. RuleChecks.cs.
Section(RuleChecks.Run);

// 45. Bonjour or bonsoir (DayParts, TimedPool). DayPartChecks.cs.
Section(DayPartChecks.Run);

// 41–43. Session places, per-message counts, and scheduling. SchedulingChecks.cs.
Section(SchedulingChecks.Run);

// 46–49, 58. Long absences, late replies, replies to her morning hello, edits, channel milestones.
// ChatMomentChecks.cs.
Section(ChatMomentChecks.Run);

// 50–51. Requests made to her in chat, and the /debug answers misses of November 2026. ChatRequestChecks.cs.
Section(ChatRequestChecks.Run);

// 52. Mécène (jar gifts, Patronage), the badge and tab, /pay, packs: EconomySinkChecks.cs.
Section(() => EconomySinkChecks.Run(Fail));

// 53. Bribes and the dedication auction: BribeChecks.cs.
Section(() => BribeChecks.Run(Fail));

// 54. The jar and the weekly lottery: JarLotteryChecks.cs.
Section(() => JarLotteryChecks.Run(Fail));

// 34. Story files: StoryChecks.cs.
Section(() => StoryChecks.Run(Fail, args));

// 56. Visit scenes: VisitChecks.cs.
Section(() => VisitChecks.Run(Fail, args));

// 57. The bond simulation for visits with choices: VisitSimulation.cs (`-- visit-sim` prints its table).
Section(() => VisitSimulation.Run(Fail, args));

// 50. Story engine: StoryEngineChecks.cs.
Section(() => StoryEngineChecks.Run(Fail));

// 55. The 50 old C# events, frozen before they moved to story files: OldEventChecks.cs.
Section(() => OldEventChecks.Run(Fail));

// 59. The cosmetics screen: every tab and item view inside the caps, the try-on: CosmeticScreenChecks.cs.
Section(() => CosmeticScreenChecks.Run(Fail));

// 60. Forage places, the aimed draw and the typed names: ForagePlaceChecks.cs.
Section(() => ForagePlaceChecks.Run(Fail));

// 61. Crafting: « any commons » ingredients, the recipe catalog and its bands: CraftingChecks.cs.
Section(() => CraftingChecks.Run(Fail));

// 62. Accessories on the sprite: every picture exists, styles match the art, the picker:
// AccessoryArtChecks.cs.
Section(() => AccessoryArtChecks.Run(Fail));

// 63. The pictures on an event's story (faces, face tags, the stage then): EventFaceChecks.cs.
Section(() => EventFaceChecks.Run(Fail));

// 64. Auras, the fifth slot: catalogue, worn with an accessory, the picture, the screens: AuraChecks.cs.
Section(() => AuraChecks.Run(Fail));

// 65. The RPG foundation (body stats, levels, Énergie, the drill): RpgChecks.cs.
Section(() => RpgChecks.Run(Fail));

// 66. /plynling play's games: rules, simulated odds, text and cards: PlynlingPlayChecks.cs.
Section(() => PlynlingPlayChecks.Run(Fail));

// 67. /arcade guess: rules, the payout's average, the card: ArcadeGuessChecks.cs.
Section(() => ArcadeGuessChecks.Run(Fail));

// 68. The Plynling score: the hooks, once per pair, the mornings, the rebuild, the tombstone, the leaderboard
// view (ScoreChecks.cs), and the tombstone calibration against the old ages (ScoreCalibrationChecks.cs,
// `-- score-sim` prints the days).
Section(() => ScoreChecks.Run(Fail));
Section(() => ScoreCalibrationChecks.Run(Fail, args));

// 69. The online user guide names every member and staff command: GuideChecks.cs.
Section(() => GuideChecks.Run(Fail));

// 70. Dressed pictures drawn from layers (PlynlingLook, PlynlingPainter): PaintChecks.cs.
Section(() => PaintChecks.Run(Fail));

// 71. Wearing two accessories (categories, sides, picks, try-ons, restyles): AccessoryFitChecks.cs.
Section(() => AccessoryFitChecks.Run(Fail));

// 72. More than one server: home-only people and voters, per-server silence: MultiServerChecks.cs.
Section(() => MultiServerChecks.Run(Fail));

// 73. Ping-Qilin's daily outfit: the looks, the week decks, the seasons: MascotWardrobeChecks.cs.
Section(() => MascotWardrobeChecks.Run(Fail));

// 74. /plynling stats: counters, their hooks, the sheet, ranks, duel lines, cards: StatsChecks.cs.
Section(() => StatsChecks.Run(Fail));

// 75. Plynling badge art: icon keys, emoji names, fallbacks, shipped files, journal length: PlynlingBadgeArtChecks.cs.
Section(() => PlynlingBadgeArtChecks.Run(Fail));

// 76. Ping-Qilin: SYNCS's care counted, her card line, unseen badges, the rebuild, her outings: MascotCareChecks.cs.
Section(() => MascotCareChecks.Run(Fail));

// 77. Le potager: the catalogue and the rules: GardenChecks.cs.
Section(() => GardenChecks.Run(Fail));

// 78. Le potager's economy, simulated over a year: GardenSimulation.cs (`-- garden-sim` prints its table).
Section(() => GardenSimulation.Run(Fail, args));

// 79. What is said to her: the December 2026 probe's misfires (moods, intents, bare praise). ChatProbeChecks.cs.
Section(ChatProbeChecks.Run);

// 80. Acting on what exists, asked in chat (sign-ups, their reminders, a session's time, a snooze, a
// giveaway, a pick among several): ChatActionChecks.cs.
Section(ChatActionChecks.Run);

// 81. More asked in chat: undo, /daily, /pay, an /arcade game, a vote, a /when poll, the top three:
// ChatActionAskChecks.cs.
Section(ChatActionAskChecks.Run);

// 82. The text pieces everything shares (clip, « a, b et c », accents off, typo distance): TextChecks.cs.
Section(TextChecks.Run);

// 83. What cards and commands share (pages and their arrows, the ranking embed, suggestions): SharedUiChecks.cs.
Section(SharedUiChecks.Run);

// 84. Around the cards of sessions, polls, giveaways and /tonight (who may change a session, the « Republier »
// menu, the words, tonight's hour): SchedulingUiChecks.cs.
Section(SchedulingUiChecks.Run);

// 85. Where those cards live (posted, redrawn, brought back down, taken away): PostedCardsChecks.cs.
Section(PostedCardsChecks.Run);

// 86. The /arcade table, its games between two and their stakes: ArcadeChecks.cs.
Section(ArcadeChecks.Run);

// 87. Work left running behind, and a line picked then filled in: CoreChecks.cs.
Section(CoreChecks.Run);

// 88. What a member earns on their own (a shift, the day's reward, a forage): EarningChecks.cs.
Section(EarningChecks.Run);

// 89. The small fun commands (/wouldyourather's card, « @random » in a ship): FunCommandChecks.cs.
Section(FunCommandChecks.Run);

// 90. What staff set with /config, written and read back (GuildConfigService): SettingsChecks.cs.
Section(SettingsChecks.Run);

// 91. What the bot is made of: every command, button and service finds what it asks for: RegistrationChecks.cs.
Section(RegistrationChecks.Run);

// 92. The place a Plynling stands in on its card: under its picture, a grave's and nobody's, one per thème: BackdropChecks.cs.
Section(() => BackdropChecks.Run(Fail));

// 93. The bigger hats, held items and cap items of a card: each one drawn, moved with the body, only on the card: BigItemChecks.cs.
Section(() => BigItemChecks.Run(Fail));

// 94. The auras that fill the place on a card, and the light each puts on it: AirChecks.cs.
Section(() => AirChecks.Run(Fail));

// 95. What is said to her, second probe: sad news, jokes taken back, and the look-alikes: ChatMisreadChecks.cs.
Section(ChatMisreadChecks.Run);

// 96. « et Luca ? », « pourquoi ? » right after one of her answers: ChatFollowOnChecks.cs.
Section(ChatFollowOnChecks.Run);

return await RunAsync(args);
