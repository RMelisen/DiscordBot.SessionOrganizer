using ProjectSYNCS.Models;
using Microsoft.EntityFrameworkCore;

namespace ProjectSYNCS.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Both SaveChanges overloads without a flag route here.
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        BumpVersions();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        BumpVersions();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // The Plynling and relation rows' Version tokens: SQLite has no rowversion, so every update of
    // one moves it here, and EF's WHERE carries the version it read. A failed save leaves the bump
    // in memory only, never in the WHERE (that uses the original value), so a retried or reset unit
    // of work is unaffected.
    private void BumpVersions()
    {
        foreach (var entry in ChangeTracker.Entries<Plynling>())
            if (entry.State == EntityState.Modified) entry.Entity.Version++;
        foreach (var entry in ChangeTracker.Entries<PlynlingRelation>())
            if (entry.State == EntityState.Modified) entry.Entity.Version++;
        foreach (var entry in ChangeTracker.Entries<PlynlingCounter>())
            if (entry.State == EntityState.Modified) entry.Entity.Version++;
        foreach (var entry in ChangeTracker.Entries<PlynlingCarer>())
            if (entry.State == EntityState.Modified) entry.Entity.Version++;
        foreach (var entry in ChangeTracker.Entries<GardenProfile>())
            if (entry.State == EntityState.Modified) entry.Entity.Version++;
        foreach (var entry in ChangeTracker.Entries<GardenPlot>())
            if (entry.State == EntityState.Modified) entry.Entity.Version++;
    }

    public DbSet<SessionEvent> SessionEvents => Set<SessionEvent>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<Poll> Polls => Set<Poll>();
    public DbSet<PollOption> PollOptions => Set<PollOption>();
    public DbSet<PollVote> PollVotes => Set<PollVote>();
    public DbSet<RecurringSession> RecurringSessions => Set<RecurringSession>();
    public DbSet<EmoteStat> EmoteStats => Set<EmoteStat>();
    public DbSet<EmoteDailyStat> EmoteDailyStats => Set<EmoteDailyStat>();
    public DbSet<BotFeedback> BotFeedbacks => Set<BotFeedback>();
    public DbSet<BotFeedbackDailyStat> BotFeedbackDailyStats => Set<BotFeedbackDailyStat>();
    public DbSet<ChatAnswerStat> ChatAnswerStats => Set<ChatAnswerStat>();
    public DbSet<ChatAnswerDailyStat> ChatAnswerDailyStats => Set<ChatAnswerDailyStat>();
    public DbSet<UnansweredExample> UnansweredExamples => Set<UnansweredExample>();
    public DbSet<MemberXp> MemberXps => Set<MemberXp>();
    public DbSet<GuildSettings> GuildSettings => Set<GuildSettings>();
    public DbSet<GuildExcludedChannel> GuildExcludedChannels => Set<GuildExcludedChannel>();
    public DbSet<GuildIdleChannel> GuildIdleChannels => Set<GuildIdleChannel>();
    public DbSet<GuildShameVoter> GuildShameVoters => Set<GuildShameVoter>();
    public DbSet<GuildFeatureSetting> GuildFeatureSettings => Set<GuildFeatureSetting>();
    public DbSet<GuildLevelRole> GuildLevelRoles => Set<GuildLevelRole>();
    public DbSet<MemberWarning> MemberWarnings => Set<MemberWarning>();
    public DbSet<MemberDailyStat> MemberDailyStats => Set<MemberDailyStat>();
    public DbSet<Giveaway> Giveaways => Set<Giveaway>();
    public DbSet<GiveawayEntry> GiveawayEntries => Set<GiveawayEntry>();
    public DbSet<ShameRecord> ShameRecords => Set<ShameRecord>();
    public DbSet<ShameDailyStat> ShameDailyStats => Set<ShameDailyStat>();
    public DbSet<Plynling> Plynlings => Set<Plynling>();
    public DbSet<PebbleWallet> PebbleWallets => Set<PebbleWallet>();
    public DbSet<ShoutoutBid> ShoutoutBids => Set<ShoutoutBid>();
    public DbSet<CaillouxJar> CaillouxJars => Set<CaillouxJar>();
    public DbSet<JarGift> JarGifts => Set<JarGift>();
    public DbSet<LotteryEntry> LotteryEntries => Set<LotteryEntry>();
    public DbSet<LotteryDraw> LotteryDraws => Set<LotteryDraw>();
    public DbSet<PlynlingBadge> PlynlingBadges => Set<PlynlingBadge>();
    public DbSet<PlynlingTrait> PlynlingTraits => Set<PlynlingTrait>();
    public DbSet<PlynlingEventInstance> PlynlingEventInstances => Set<PlynlingEventInstance>();
    public DbSet<PlynlingMemory> PlynlingMemories => Set<PlynlingMemory>();
    public DbSet<PlynlingMark> PlynlingMarks => Set<PlynlingMark>();
    public DbSet<PlynlingJournalEntry> PlynlingJournalEntries => Set<PlynlingJournalEntry>();
    public DbSet<PlynlingRelation> PlynlingRelations => Set<PlynlingRelation>();
    public DbSet<PlynlingScoreDay> PlynlingScoreDays => Set<PlynlingScoreDay>();
    public DbSet<PlynlingCounter> PlynlingCounters => Set<PlynlingCounter>();
    public DbSet<PlynlingCarer> PlynlingCarers => Set<PlynlingCarer>();
    public DbSet<PlynlingOwnerScore> PlynlingOwnerScores => Set<PlynlingOwnerScore>();
    public DbSet<VisitStoryRecord> VisitStoryRecords => Set<VisitStoryRecord>();
    public DbSet<GardenProfile> GardenProfiles => Set<GardenProfile>();
    public DbSet<GardenPlot> GardenPlots => Set<GardenPlot>();
    public DbSet<GardenHelp> GardenHelps => Set<GardenHelp>();
    public DbSet<GardenLedgerEntry> GardenLedger => Set<GardenLedgerEntry>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<CollectionCompletion> CollectionCompletions => Set<CollectionCompletion>();
    public DbSet<CollectionDailyStat> CollectionDailyStats => Set<CollectionDailyStat>();
    public DbSet<MemberBadge> MemberBadges => Set<MemberBadge>();
    public DbSet<EconomyDailyStat> EconomyDailyStats => Set<EconomyDailyStat>();
    public DbSet<QuizRound> QuizRounds => Set<QuizRound>();
    public DbSet<QuizStat> QuizStats => Set<QuizStat>();
    public DbSet<QuizDailyStat> QuizDailyStats => Set<QuizDailyStat>();
    public DbSet<PiThermalDay> PiThermalDays => Set<PiThermalDay>();
    public DbSet<UptimeEvent> UptimeEvents => Set<UptimeEvent>();
    public DbSet<CleanStop> CleanStops => Set<CleanStop>();
    public DbSet<VoiceCompanionStat> VoiceCompanionStats => Set<VoiceCompanionStat>();
    public DbSet<VoiceCompanionDailyStat> VoiceCompanionDailyStats => Set<VoiceCompanionDailyStat>();
    public DbSet<TonightCall> TonightCalls => Set<TonightCall>();
    public DbSet<TonightResponse> TonightResponses => Set<TonightResponse>();
    public DbSet<PersonalReminder> PersonalReminders => Set<PersonalReminder>();
    public DbSet<MinecraftLink> MinecraftLinks => Set<MinecraftLink>();
    public DbSet<MinecraftStat> MinecraftStats => Set<MinecraftStat>();
    public DbSet<MinecraftDailyStat> MinecraftDailyStats => Set<MinecraftDailyStat>();
    public DbSet<MemberFlowDailyStat> MemberFlowDailyStats => Set<MemberFlowDailyStat>();
    public DbSet<ActivityHourStat> ActivityHourStats => Set<ActivityHourStat>();
    public DbSet<ChannelDailyStat> ChannelDailyStats => Set<ChannelDailyStat>();
    public DbSet<ChannelMessageCount> ChannelMessageCounts => Set<ChannelMessageCount>();
    public DbSet<ChannelMilestone> ChannelMilestones => Set<ChannelMilestone>();
    public DbSet<CommandDailyStat> CommandDailyStats => Set<CommandDailyStat>();
    public DbSet<CommandMemberDailyStat> CommandMemberDailyStats => Set<CommandMemberDailyStat>();
    public DbSet<IncidentDailyStat> IncidentDailyStats => Set<IncidentDailyStat>();
    public DbSet<PiBodyDay> PiBodyDays => Set<PiBodyDay>();
    public DbSet<AnonymousConfession> Confessions => Set<AnonymousConfession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite stores INTEGER as 64-bit signed; ulong needs explicit conversion
        modelBuilder.Entity<SessionEvent>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            e.Property(x => x.OrganizerId).HasConversion<long>();
            e.Property(x => x.NativeEventId).HasConversion<long>();
            e.Property(x => x.VoiceChannelId).HasConversion<long>();
            e.Property(x => x.DurationMinutes).HasDefaultValue(SessionEvent.DefaultDurationMinutes);
            e.Property(x => x.Description).HasDefaultValue(string.Empty);

            e.HasIndex(x => x.GuildId);
            e.HasIndex(x => new { x.ScheduledAt, x.ReminderSent });
            // One session per occurrence of a series: a second insert for the same slot fails
            // instead of posting a duplicate. One-offs (null) never collide.
            e.HasIndex(x => new { x.RecurringSessionId, x.ScheduledAt }).IsUnique();
        });

        modelBuilder.Entity<RecurringSession>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.OrganizerId).HasConversion<long>();
            e.Property(x => x.VoiceChannelId).HasConversion<long>();

            e.HasIndex(x => new { x.Active, x.GuildId });
        });

        modelBuilder.Entity<Participant>(e =>
        {
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.SessionEventId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<Poll>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            e.Property(x => x.OrganizerId).HasConversion<long>();

            e.HasIndex(x => x.GuildId);
        });

        modelBuilder.Entity<PollVote>(e =>
        {
            e.Property(x => x.UserId).HasConversion<long>();
            // One vote row per (slot, user); toggling adds or removes it.
            e.HasIndex(x => new { x.PollOptionId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<EmoteStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.EmoteId).HasConversion<long>();
            // One row per (guild, emote); custom emotes key on EmoteId, unicode
            // emojis on the Unicode string. Counts are scoped to the guild.
            e.HasIndex(x => new { x.GuildId, x.EmoteId, x.Unicode }).IsUnique();
        });

        modelBuilder.Entity<EmoteDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.EmoteId).HasConversion<long>();
            // One row per (guild, emote, day) — the upsert key.
            e.HasIndex(x => new { x.GuildId, x.EmoteId, x.Unicode, x.Day }).IsUnique();
            // Serves the rolling-window read: "this guild, since day N". Day is an
            // int precisely so this range can be evaluated in SQL.
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<BotFeedback>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user); the tally is scoped to the guild it was
            // earned in, like the emote counts.
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<BotFeedbackDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user, day) — the upsert key.
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            // Serves the rolling-window read: "this guild, since day N". Day is an
            // int precisely so this range can be evaluated in SQL.
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<ChatAnswerStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            // One row per (guild, path, kind) — the upsert key.
            e.HasIndex(x => new { x.GuildId, x.Path, x.Kind }).IsUnique();
        });

        modelBuilder.Entity<ChatAnswerDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            // One row per (guild, day, path, kind) — the upsert key; it also serves the
            // rolling-window read ("this guild, since day N").
            e.HasIndex(x => new { x.GuildId, x.Day, x.Path, x.Kind }).IsUnique();
        });

        modelBuilder.Entity<UnansweredExample>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            // The window read ("this guild, since day N"); Day alone serves the pruning.
            e.HasIndex(x => new { x.GuildId, x.Day });
            e.HasIndex(x => x.Day);
        });

        modelBuilder.Entity<MemberXp>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user); the all-time totals. The dated sibling is
            // MemberDailyStat below — see MemberXp.cs for why they are two tables.
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<VoiceCompanionStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<VoiceCompanionDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user, day) — the upsert key.
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            // Serves the month read: "this guild, days N to M".
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<MemberDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user, day) — the upsert key.
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            // Serves the rolling-window read: "this guild, since day N". Day is an
            // int precisely so this range can be evaluated in SQL.
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<Giveaway>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            e.Property(x => x.OrganizerId).HasConversion<long>();

            e.HasIndex(x => x.GuildId);
            // The sweep's read: the open ones. EndsAt is deliberately not indexed —
            // SQLite cannot compare a DateTimeOffset in a query anyway, so the cutoff
            // is applied in memory and an index on it would never be used.
            e.HasIndex(x => x.IsClosed);
        });

        modelBuilder.Entity<GiveawayEntry>(e =>
        {
            e.Property(x => x.UserId).HasConversion<long>();
            // One entry row per (giveaway, person); the button toggles it.
            e.HasIndex(x => new { x.GiveawayId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<ShameRecord>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user); the all-time totals plus the voter's daily
            // flag. The dated sibling is ShameDailyStat below.
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<ShameDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One row per (guild, user, day) — the upsert key.
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            // Serves the rolling-window read: "this guild, since day N". Day is an
            // int precisely so this range can be evaluated in SQL.
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<GuildSettings>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ModeratorRoleId).HasConversion<long>();
            e.Property(x => x.GameChannelId).HasConversion<long>();
            e.Property(x => x.MainChannelId).HasConversion<long>();
            e.Property(x => x.QuizChannelId).HasConversion<long>();
            e.Property(x => x.PlynlingRoleId).HasConversion<long>();
            e.Property(x => x.QuizRoleId).HasConversion<long>();
            e.Property(x => x.BotsChannelId).HasConversion<long>();
            e.Property(x => x.LevelUpChannelId).HasConversion<long>();
            e.Property(x => x.ConfessChannelId).HasConversion<long>();
            e.Property(x => x.FreeGamesChannelId).HasConversion<long>();
            // At most one settings row per guild.
            e.HasIndex(x => x.GuildId).IsUnique();
        });

        modelBuilder.Entity<GuildExcludedChannel>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            // Adding the same channel twice is a no-op, not a second row.
            e.HasIndex(x => new { x.GuildId, x.ChannelId }).IsUnique();
            // Serves the only read there is: every excluded channel for one guild,
            // loaded once and then cached (see GuildConfigService).
            e.HasIndex(x => x.GuildId);
        });

        // Same shape and same reasons as GuildExcludedChannel.
        modelBuilder.Entity<GuildIdleChannel>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.ChannelId }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });

        modelBuilder.Entity<GuildShameVoter>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });

        modelBuilder.Entity<GuildFeatureSetting>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Feature }).IsUnique();
        });

        modelBuilder.Entity<GuildLevelRole>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.RoleId).HasConversion<long>();
            // One role per tier, and one tier per role: two tiers mirroring one role would fight.
            e.HasIndex(x => new { x.GuildId, x.Level }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.RoleId }).IsUnique();
        });

        modelBuilder.Entity<AnonymousConfession>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.AuthorId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            // One number per guild; also what /debug confession looks up.
            e.HasIndex(x => new { x.GuildId, x.Number }).IsUnique();
        });

        modelBuilder.Entity<MemberWarning>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.Property(x => x.ModeratorId).HasConversion<long>();
            e.Property(x => x.RevokedById).HasConversion<long>();
            // Every read is one person's history in one guild; the active count is worked out
            // in memory (SQLite can't compare DateTimeOffset).
            e.HasIndex(x => new { x.GuildId, x.UserId });
        });

        modelBuilder.Entity<Plynling>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.OwnerId).HasConversion<long>();
            // One *living* Plynling per person per guild, enforced by the database rather
            // than only by the code: a partial unique index over rows that have not died,
            // so two racing adoptions (or a resurrection racing an adoption) cannot both
            // land. Dead rows are excluded, which is what lets the graveyard hold any number.
            e.HasIndex(x => new { x.GuildId, x.OwnerId }).IsUnique().HasFilter("\"DiedAt\" IS NULL");
            e.HasIndex(x => x.GuildId);
            // Bumped by BumpVersions on every save: the UPDATE lands only on the version it read.
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        // A Plynling's badges and journal belong to it: deleted with it (abandoned), kept when it
        // dies. One row per badge per Plynling is what makes each reward paid exactly once.
        modelBuilder.Entity<PlynlingBadge>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlynlingId, x.Key }).IsUnique();
        });

        // Its traits: drawn once and stored, so the catalog can grow without changing anyone. One row
        // per trait per Plynling; deleted with an abandoned one, kept on a dead one, like its badges.
        modelBuilder.Entity<PlynlingTrait>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlynlingId, x.Key }).IsUnique();
        });

        // Events: queue and history. Cascade with the Plynling it happened to; the target is only a
        // reference, nulled if that Plynling is abandoned.
        modelBuilder.Entity<PlynlingEventInstance>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.TargetPlynlingId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.PlynlingId, x.ResolvedAt });
            // The sweep deciding an expired event and the owner clicking it can race: the UPDATE only
            // lands while ResolvedAt is still null, so the second save throws and its whole unit of
            // work (growth, relation, journal) rolls back — an event is never applied twice.
            e.Property(x => x.ResolvedAt).IsConcurrencyToken();
        });

        // What a story left her: a memory (revealed or not yet) and marks (epithets, keepsakes,
        // unlocks). One row per key per Plynling; gone with an abandoned one. InstanceId is a plain
        // column, not a foreign key: instances are history and are never deleted on their own.
        modelBuilder.Entity<PlynlingMemory>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlynlingId, x.MemoryKey }).IsUnique();
        });

        modelBuilder.Entity<PlynlingMark>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlynlingId, x.Kind, x.Key }).IsUnique();
        });

        modelBuilder.Entity<PlynlingJournalEntry>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.PlynlingId);
        });

        // One row per pair, lower id first; gone with either Plynling (abandoned), kept when one dies.
        modelBuilder.Entity<PlynlingRelation>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingAId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingBId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlynlingAId, x.PlynlingBId }).IsUnique();
            e.HasIndex(x => x.PlynlingBId);
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        // The score's daily buckets (totals on Plynling.Score): one row per Plynling per day, gone with an
        // abandoned one, kept on a dead one so the hall of fame's windows stay right. The windows filter
        // by (guild, day) in SQL.
        modelBuilder.Entity<PlynlingScoreDay>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => new { x.PlynlingId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // /plynling stats' counters and carers: one row per (Plynling, key) and per (Plynling, person), gone with an
        // abandoned one, kept on a dead one. Each has its own Version token (BumpVersions).
        modelBuilder.Entity<PlynlingCounter>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.PlynlingId, x.Key }).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<PlynlingCarer>(e =>
        {
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.PlynlingId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.PlynlingId, x.UserId }).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        // A person's Plynling score across every Plynling they had: no foreign key, it outlives them all.
        modelBuilder.Entity<PlynlingOwnerScore>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<VisitStoryRecord>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Day);
        });

        // Le potager: a profile and its plots per person (Version tokens, BumpVersions), and the helps
        // neighbours gave, one per owner, helper and Paris day.
        modelBuilder.Entity<GardenProfile>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<GardenPlot>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Slot }).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<GardenHelp>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.OwnerId).HasConversion<long>();
            e.Property(x => x.HelperId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.OwnerId, x.HelperId, x.Day }).IsUnique();
            e.HasIndex(x => x.PlotId);
        });

        // The garden's ledger: one row per harvest, seed, plot and enlargement (the stats, a Wrapped).
        modelBuilder.Entity<GardenLedgerEntry>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId });
        });

        modelBuilder.Entity<InventoryItem>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Key }).IsUnique();
            // Every take or add reads the count, then saves the new one. Two concurrent gives of the
            // same 5 items both read 5: without this both saves land and each recipient gets 5. Now
            // the UPDATE only lands while the count is still the one read, so the second save throws
            // and its whole unit of work rolls back (EconomySave retries it from a clean slate).
            e.Property(x => x.Quantity).IsConcurrencyToken();
        });

        modelBuilder.Entity<CollectionCompletion>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId, x.SetKey }).IsUnique();
            e.Property(x => x.Count).IsConcurrencyToken();
        });

        modelBuilder.Entity<MemberBadge>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Key }).IsUnique();
        });

        modelBuilder.Entity<CollectionDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
        });

        modelBuilder.Entity<EconomyDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Day, x.Metric }).IsUnique();
        });

        modelBuilder.Entity<MemberFlowDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Day }).IsUnique();
        });

        modelBuilder.Entity<ActivityHourStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Day, x.Hour }).IsUnique();
        });

        modelBuilder.Entity<ChannelDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.ChannelId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // ChannelMilestoneService: a channel's count and where it stopped reading, and the
        // milestones reached (one per channel and number).
        modelBuilder.Entity<ChannelMessageCount>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.Cursor).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.ChannelId }).IsUnique();
        });

        modelBuilder.Entity<ChannelMilestone>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            e.Property(x => x.AuthorId).HasConversion<long>();
            e.HasIndex(x => new { x.ChannelId, x.Milestone }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });

        modelBuilder.Entity<CommandDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Day, x.Command }).IsUnique();
        });

        modelBuilder.Entity<CommandMemberDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Day, x.Command, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<IncidentDailyStat>(e =>
        {
            e.HasIndex(x => new { x.Day, x.Kind, x.Key }).IsUnique();
        });

        modelBuilder.Entity<PiBodyDay>(e =>
        {
            e.HasKey(x => x.Day);
            e.Property(x => x.Day).ValueGeneratedNever();
        });

        modelBuilder.Entity<PebbleWallet>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
            // Same reason as InventoryItem.Quantity: a balance is read, checked, then saved, so a
            // concurrent save of the same wallet must fail rather than overwrite (a spent stake
            // coming back, a payment counted once for two purchases).
            e.Property(x => x.Balance).IsConcurrencyToken();
        });

        modelBuilder.Entity<ShoutoutBid>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            // One leading bid per hello: a new leader overwrites the row.
            e.HasIndex(x => new { x.GuildId, x.ForDay }).IsUnique();
            e.Property(x => x.Amount).IsConcurrencyToken();
        });

        modelBuilder.Entity<CaillouxJar>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.HasIndex(x => x.GuildId).IsUnique();
            e.Property(x => x.Filled).IsConcurrencyToken();
            e.Property(x => x.RewardsDone).IsConcurrencyToken();
        });

        modelBuilder.Entity<JarGift>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<LotteryEntry>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.DrawDay, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<LotteryDraw>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.WinnerId).HasConversion<long>();
            // A draw happens once: the second insert fails and its retry finds this row.
            e.HasIndex(x => new { x.GuildId, x.DrawDay }).IsUnique();
        });

        modelBuilder.Entity<QuizRound>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            e.Property(x => x.WinnerId).HasConversion<long>();
            // The sweep's read (every open round) and the scheduler's (today's rounds in
            // one guild). Both filter in SQL on these, then on the instants in memory.
            e.HasIndex(x => x.Closed);
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // Totals + daily buckets, the same shape and reasons as ShameRecord / ShameDailyStat.
        modelBuilder.Entity<QuizStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<QuizDailyStat>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // One row per Paris day, keyed by the day itself: there is one Pi.
        modelBuilder.Entity<PiThermalDay>(e =>
        {
            e.HasKey(x => x.Day);
            e.Property(x => x.Day).ValueGeneratedNever();
        });

        modelBuilder.Entity<UptimeEvent>(e =>
        {
            e.HasIndex(x => x.Kind);
        });

        modelBuilder.Entity<TonightCall>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.MessageId).HasConversion<long>();
            e.Property(x => x.OrganizerId).HasConversion<long>();
            e.HasIndex(x => new { x.GuildId, x.Closed });
        });

        modelBuilder.Entity<TonightResponse>(e =>
        {
            e.Property(x => x.UserId).HasConversion<long>();
            e.HasIndex(x => new { x.TonightCallId, x.UserId }).IsUnique();
        });

        modelBuilder.Entity<PersonalReminder>(e =>
        {
            e.Property(x => x.GuildId).HasConversion<long>();
            e.Property(x => x.ChannelId).HasConversion<long>();
            e.Property(x => x.UserId).HasConversion<long>();
            e.Property(x => x.AskedById).HasConversion<long>();
            e.HasIndex(x => x.Sent);
            e.HasIndex(x => new { x.UserId, x.Sent });
            e.HasIndex(x => new { x.AskedById, x.Sent });
        });

        modelBuilder.Entity<MinecraftLink>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).HasConversion<long>().ValueGeneratedNever();
            e.HasIndex(x => x.PlayerKey).IsUnique();
        });

        modelBuilder.Entity<MinecraftStat>(e => e.HasKey(x => x.Key));
        modelBuilder.Entity<MinecraftDailyStat>(e => e.HasIndex(x => new { x.Day, x.Key }).IsUnique());
    }
}
