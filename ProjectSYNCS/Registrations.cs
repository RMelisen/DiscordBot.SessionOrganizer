using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProjectSYNCS.Data;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS;

/// <summary>
/// What the bot is made of, by how long each piece lives (root CLAUDE.md, *DI lifetimes*). Checked as a whole by
/// RegistrationChecks: a command, a button or a service that asks for something missing here fails there.
/// </summary>
public static class Registrations
{
    public static IServiceCollection AddSyncs(this IServiceCollection services, IConfiguration config, ActivityCounter counter)
    {
        AddDiscord(services);
        AddDatabase(services, config);
        AddMemory(services, counter);
        AddHosted(services);
        return services;
    }

    private static void AddDiscord(IServiceCollection services)
    {
        services.AddSingleton(new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.GuildMembers | GatewayIntents.MessageContent,
            LogLevel = LogSeverity.Info,
            MessageCacheSize = 100,
            // Downloads the full member list on Ready instead of caching only the people
            // seen in events since startup. The GuildMembers intent above is the
            // prerequisite; without this flag it buys nothing on its own.
            //
            // Load-bearing for the avatars on /level, /leaderboard and /shame.
            // Guild.GetUser reads this cache and returns null for anyone not in it, and
            // Helpers/Core/AvatarUi then falls back to Discord's generic blue logo — so every
            // ranking of *historic* totals was showing that placeholder for exactly the
            // people who had not spoken since the last restart, which on an all-time
            // board is most of them. Cheap here (a few small servers: a few KB per member);
            // it would be a real startup and memory cost on a large one.
            AlwaysDownloadUsers = true
        });
        services.AddSingleton<DiscordSocketClient>();
        services.AddSingleton(sp => new InteractionService(sp.GetRequiredService<DiscordSocketClient>(),
            new InteractionServiceConfig { UseCompiledLambda = true, LogLevel = LogSeverity.Info }));
    }

    // The database and what reads and writes it: a new one each time, never held by what lives longer.
    private static void AddDatabase(IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={StateFile.DatabasePath(config)}"), ServiceLifetime.Transient);

        services.AddTransient<EventService>();
        services.AddTransient<SessionAnswers>();
        services.AddTransient<PollService>();
        services.AddTransient<TonightService>();
        services.AddTransient<GiveawayService>();
        services.AddTransient<PostedCards>();
        services.AddTransient<PersonalReminderStore>();

        services.AddTransient<XpService>();
        services.AddTransient<MemberBadgeService>();
        services.AddTransient<RecapService>();
        services.AddTransient<EmoteStatsService>();
        services.AddTransient<VoiceCompanionService>();
        services.AddTransient<BotFeedbackService>();
        services.AddTransient<ShameService>();
        services.AddTransient<ChatAnswerService>();
        services.AddTransient<QuizService>();
        services.AddTransient<MinecraftDataService>();

        services.AddTransient<PebbleService>();
        services.AddTransient<EarningService>();
        services.AddTransient<InventoryService>();
        services.AddTransient<CosmeticService>();
        services.AddTransient<GardenService>();
        services.AddTransient<BribeService>();
        services.AddTransient<ShoutoutService>();
        services.AddTransient<JarService>();
        services.AddTransient<LotteryService>();
        services.AddTransient<ArcadeService>();

        services.AddTransient<PlynlingService>();
        services.AddTransient<PlynlingCareService>();
        services.AddTransient<PlynlingVisitRunner>();

        services.AddTransient<WarningService>();
        services.AddTransient<AdminStatsService>();
        services.AddTransient<EconomyDashboardService>();
        services.AddTransient<ReportService>();
        services.AddTransient<SchedulingReportService>();
        services.AddTransient<CommunityReportService>();
        services.AddTransient<SyncsReportService>();
        services.AddTransient<IncidentReportService>();
        services.AddTransient<ActivityReportService>();
        services.AddTransient<QuizReportService>();
        services.AddTransient<PlynlingReportService>();
        services.AddTransient<EmoteReportService>();
    }

    // What remembers something between two events (a cooldown, a game, who spoke last), or is shared by those
    // that do: one of each, gone at a restart by design.
    private static void AddMemory(IServiceCollection services, ActivityCounter counter)
    {
        services.AddSingleton(counter);
        // Each server's settings, cached: it reads the database all the same, in a scope of its own.
        services.AddSingleton<GuildConfigService>();
        services.AddSingleton<SilenceService>();
        services.AddSingleton<AvailabilityService>();
        services.AddSingleton<ResponsePicker>();
        services.AddSingleton<BreakdownService>();

        // How she chats, and what she listens to.
        services.AddSingleton<ChatterService>();
        services.AddSingleton<ReactionService>();
        services.AddSingleton<ChatHush>();
        services.AddSingleton<ChatListening>();
        services.AddSingleton<ConversationStreak>();
        services.AddSingleton<HerMessages>();
        services.AddSingleton<ReplyWatchService>();
        services.AddSingleton<CardReplyService>();
        services.AddSingleton<ChatOffers>();
        services.AddSingleton<ChouchouBook>();
        services.AddSingleton<StickerService>();
        services.AddSingleton<SynthiaService>();
        services.AddSingleton<RobotHeartService>();
        services.AddSingleton<GlitchService>();
        services.AddSingleton<PremiumPrankService>();
        services.AddSingleton<WouldYouRatherService>();
        services.AddSingleton<ConfessionService>();
        services.AddSingleton<WelcomeService>();

        // What people do, counted as it happens.
        services.AddSingleton<XpTracker>();
        services.AddSingleton<EmoteTracker>();
        services.AddSingleton<BotFeedbackTracker>();
        services.AddSingleton<RivalryService>();
        services.AddSingleton<ShameTracker>();
        services.AddSingleton<MemberFlowTracker>();
        services.AddSingleton<BadgeAwarder>();

        services.AddSingleton<SchedulingLocks>();
        services.AddSingleton<ManageSnapshots>();
        services.AddSingleton<SessionHabits>();
        services.AddSingleton<SessionWaitlist>();
        services.AddSingleton<SessionAttendanceService>();
        services.AddSingleton<VoiceSeatService>();
        services.AddSingleton<VoiceSpectatorService>();

        services.AddSingleton<RoleMirror>();
        services.AddSingleton<PlynlingRoleService>();
        services.AddSingleton<LevelRoleService>();
        services.AddSingleton<QuizCrownService>();

        services.AddSingleton<ArcadeTables>();
        services.AddSingleton<ArcadeRunner>();
        services.AddSingleton<PartyRunner>();
        services.AddSingleton<TradeOffers>();

        services.AddSingleton<PlynlingCooldowns>();
        services.AddSingleton<PlynlingPlayService>();
        services.AddSingleton<PlynlingAnnouncer>();
        services.AddSingleton<PlynlingShortcutService>();
    }

    // What the host starts in this order and stops in reverse.
    private static void AddHosted(IServiceCollection services)
    {
        // Before all that feeds them: what they save on stop then comes after the last of it.
        services.AddHosted<ActivityFlushService>();
        services.AddHosted<ChannelMilestoneService>();

        services.AddHosted<BotService>();
        services.AddHosted<PiHealthService>();
        services.AddHosted<ReminderService>();
        services.AddHosted<PersonalReminderService>();
        services.AddHosted<WorkReminderService>();
        services.AddHosted<DailyReminderService>();
        services.AddHosted<PresenceService>();
        services.AddHosted<MorningGreetingService>();
        services.AddHosted<MonthlyDigestService>();
        services.AddHosted<AmbientService>();
        services.AddHosted<VoiceXpService>();
        services.AddHosted<GiveawayDrawService>();
        services.AddHosted<LotteryDrawService>();
        services.AddHosted<WeekendPollService>();
        services.AddHosted<QuizMasterService>();
        services.AddHosted<PlynlingSweepService>();
        services.AddHosted<LevelRoleSweepService>();
        services.AddHosted<ApplicationEmojiService>();
        services.AddHosted<PlynlingMascotService>();
        services.AddHosted<MascotVisitService>();
        services.AddHosted<GuildHelloService>();
        services.AddHosted<SeasonalAvatarService>();
        services.AddHosted<QuokkaRaidService>();
        services.AddHosted<MinecraftBodyService>();
        services.AddHosted<SteamFreeGamesService>();
    }

    // The same one for whoever asks for it by its own type: BotService feeds some with messages, /debug runs
    // others on demand.
    private static void AddHosted<T>(this IServiceCollection services) where T : class, IHostedService =>
        services.AddSingleton<T>().AddHostedService(sp => sp.GetRequiredService<T>());
}
