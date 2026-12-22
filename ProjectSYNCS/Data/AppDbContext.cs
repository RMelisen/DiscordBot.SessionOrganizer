using System.Linq.Expressions;
using ProjectSYNCS.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ProjectSYNCS.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    /// <summary>Changes one row by its id and saves. Nothing when it's gone.</summary>
    public async Task ChangeAsync<T>(int id, Action<T> change) where T : class
    {
        if (await FindAsync<T>(id) is not { } row) return;
        change(row);
        await SaveChangesAsync();
    }

    /// <summary>Deletes one row by its id, and by cascade what hangs from it. Nothing when it's gone.</summary>
    public async Task DeleteAsync<T>(int id) where T : class
    {
        if (await FindAsync<T>(id) is not { } row) return;
        Remove(row);
        await SaveChangesAsync();
    }

    /// <summary>
    /// The row <paramref name="match"/> finds, or <paramref name="create"/>'s, added for the caller's save. One
    /// added earlier in the same unit of work counts as found: the database doesn't have it yet, and a second
    /// one would break the table's unique index.
    /// </summary>
    public async Task<T> FindOrAddAsync<T>(Expression<Func<T, bool>> match, Func<T> create) where T : class
    {
        var known = Set<T>().Local;
        if (known.Count > 0 && known.FirstOrDefault(match.Compile(preferInterpretation: true)) is { } here) return here;
        if (await Set<T>().FirstOrDefaultAsync(match) is { } stored) return stored;
        var added = create();
        Add(added);
        return added;
    }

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

    // A failed save leaves the bump in memory only, never in the WHERE (that uses the original value), so a retried
    // or reset unit of work is unaffected.
    private void BumpVersions()
    {
        foreach (var entry in ChangeTracker.Entries<IVersioned>())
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

    // Discord's ids are unsigned, SQLite's integers signed.
    protected override void ConfigureConventions(ModelConfigurationBuilder builder) => builder.Properties<ulong>().HaveConversion<long>();

    // A unique index is its table's « one row per … »: what a write finds its row by, and what stops two clicks from
    // adding it twice. (guild, day) serves the daily buckets' window read, « this guild, since day N »: Day is an int
    // because the database can compare it, where SQLite can't compare a DateTimeOffset (so none of those is indexed).
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---- Sessions, polls, giveaways, /tonight, /remindme

        modelBuilder.Entity<SessionEvent>(e =>
        {
            e.Property(x => x.DurationMinutes).HasDefaultValue(SessionEvent.DefaultDurationMinutes);
            e.Property(x => x.Description).HasDefaultValue(string.Empty);

            e.HasIndex(x => x.GuildId);
            e.HasIndex(x => new { x.ScheduledAt, x.ReminderSent });
            // One session per occurrence of a series: a second insert for the same slot fails
            // instead of posting a duplicate. One-offs (null) never collide.
            e.HasIndex(x => new { x.RecurringSessionId, x.ScheduledAt }).IsUnique();
        });
        modelBuilder.Entity<RecurringSession>(e => e.HasIndex(x => new { x.Active, x.GuildId }));
        modelBuilder.Entity<Participant>(e => e.HasIndex(x => new { x.SessionEventId, x.UserId }).IsUnique());

        modelBuilder.Entity<Poll>(e => e.HasIndex(x => x.GuildId));
        modelBuilder.Entity<PollVote>(e => e.HasIndex(x => new { x.PollOptionId, x.UserId }).IsUnique());

        modelBuilder.Entity<Giveaway>(e =>
        {
            e.HasIndex(x => x.GuildId);
            e.HasIndex(x => x.IsClosed);
        });
        modelBuilder.Entity<GiveawayEntry>(e => e.HasIndex(x => new { x.GiveawayId, x.UserId }).IsUnique());

        modelBuilder.Entity<TonightCall>(e => e.HasIndex(x => new { x.GuildId, x.Closed }));
        modelBuilder.Entity<TonightResponse>(e => e.HasIndex(x => new { x.TonightCallId, x.UserId }).IsUnique());

        modelBuilder.Entity<PersonalReminder>(e =>
        {
            e.HasIndex(x => x.Sent);
            e.HasIndex(x => new { x.UserId, x.Sent });
            e.HasIndex(x => new { x.AskedById, x.Sent });
        });

        // ---- What people do, as totals and as daily buckets (MemberXp.cs says why they are two tables)

        modelBuilder.Entity<MemberXp>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());
        modelBuilder.Entity<MemberDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // Custom emotes are told apart by EmoteId, unicode ones by the Unicode string.
        modelBuilder.Entity<EmoteStat>(e => e.HasIndex(x => new { x.GuildId, x.EmoteId, x.Unicode }).IsUnique());
        modelBuilder.Entity<EmoteDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.EmoteId, x.Unicode, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<BotFeedback>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());
        modelBuilder.Entity<BotFeedbackDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<ShameRecord>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());
        modelBuilder.Entity<ShameDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<VoiceCompanionStat>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());
        modelBuilder.Entity<VoiceCompanionDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        modelBuilder.Entity<ChatAnswerStat>(e => e.HasIndex(x => new { x.GuildId, x.Path, x.Kind }).IsUnique());
        modelBuilder.Entity<ChatAnswerDailyStat>(e => e.HasIndex(x => new { x.GuildId, x.Day, x.Path, x.Kind }).IsUnique());
        modelBuilder.Entity<UnansweredExample>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.Day });
            e.HasIndex(x => x.Day);   // the pruning
        });

        modelBuilder.Entity<MemberBadge>(e => e.HasIndex(x => new { x.GuildId, x.UserId, x.Key }).IsUnique());

        modelBuilder.Entity<QuizRound>(e =>
        {
            // Every open round (the loop), and today's in one guild (what to post next).
            e.HasIndex(x => x.Closed);
            e.HasIndex(x => new { x.GuildId, x.Day });
        });
        modelBuilder.Entity<QuizStat>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());
        modelBuilder.Entity<QuizDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // ---- What staff set, and what they see

        modelBuilder.Entity<GuildSettings>(e => e.HasIndex(x => x.GuildId).IsUnique());
        modelBuilder.Entity<GuildExcludedChannel>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.ChannelId }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });
        modelBuilder.Entity<GuildIdleChannel>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.ChannelId }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });
        modelBuilder.Entity<GuildShameVoter>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });
        modelBuilder.Entity<GuildFeatureSetting>(e => e.HasIndex(x => new { x.GuildId, x.Feature }).IsUnique());
        modelBuilder.Entity<GuildLevelRole>(e =>
        {
            // One role per tier, and one tier per role: two tiers mirroring one role would fight.
            e.HasIndex(x => new { x.GuildId, x.Level }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.RoleId }).IsUnique();
        });

        modelBuilder.Entity<MemberWarning>(e => e.HasIndex(x => new { x.GuildId, x.UserId }));
        modelBuilder.Entity<AnonymousConfession>(e => e.HasIndex(x => new { x.GuildId, x.Number }).IsUnique());

        modelBuilder.Entity<EconomyDailyStat>(e => e.HasIndex(x => new { x.GuildId, x.Day, x.Metric }).IsUnique());
        modelBuilder.Entity<MemberFlowDailyStat>(e => e.HasIndex(x => new { x.GuildId, x.Day }).IsUnique());
        modelBuilder.Entity<ActivityHourStat>(e => e.HasIndex(x => new { x.GuildId, x.Day, x.Hour }).IsUnique());
        modelBuilder.Entity<ChannelDailyStat>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.ChannelId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });
        modelBuilder.Entity<CommandDailyStat>(e => e.HasIndex(x => new { x.GuildId, x.Day, x.Command }).IsUnique());
        modelBuilder.Entity<CommandMemberDailyStat>(e => e.HasIndex(x => new { x.GuildId, x.Day, x.Command, x.UserId }).IsUnique());
        modelBuilder.Entity<IncidentDailyStat>(e => e.HasIndex(x => new { x.Day, x.Kind, x.Key }).IsUnique());

        // A channel's count and where it stopped reading, and the milestones it reached (ChannelMilestoneService).
        modelBuilder.Entity<ChannelMessageCount>(e => e.HasIndex(x => new { x.GuildId, x.ChannelId }).IsUnique());
        modelBuilder.Entity<ChannelMilestone>(e =>
        {
            e.HasIndex(x => new { x.ChannelId, x.Milestone }).IsUnique();
            e.HasIndex(x => x.GuildId);
        });

        // ---- The Pi: there is one, so a Paris day is a key by itself

        modelBuilder.Entity<PiThermalDay>(e =>
        {
            e.HasKey(x => x.Day);
            e.Property(x => x.Day).ValueGeneratedNever();
        });
        modelBuilder.Entity<PiBodyDay>(e =>
        {
            e.HasKey(x => x.Day);
            e.Property(x => x.Day).ValueGeneratedNever();
        });
        modelBuilder.Entity<UptimeEvent>(e => e.HasIndex(x => x.Kind));

        // ---- Plynlings

        modelBuilder.Entity<Plynling>(e =>
        {
            // One *living* Plynling per person per guild, enforced by the database rather
            // than only by the code: a partial unique index over rows that have not died,
            // so two racing adoptions (or a resurrection racing an adoption) cannot both
            // land. Dead rows are excluded, which is what lets the graveyard hold any number.
            e.HasIndex(x => new { x.GuildId, x.OwnerId }).IsUnique().HasFilter("\"DiedAt\" IS NULL");
            e.HasIndex(x => x.GuildId);
        });

        // What belongs to one is deleted with it when it is abandoned, and stays when it dies.
        static void BelongsTo<T>(EntityTypeBuilder<T> e, Expression<Func<T, object?>> plynling) where T : class =>
            e.HasOne<Plynling>().WithMany().HasForeignKey(plynling).OnDelete(DeleteBehavior.Cascade);

        // One row per badge is what pays each reward exactly once.
        modelBuilder.Entity<PlynlingBadge>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.Key }).IsUnique();
        });

        // Drawn once and stored, so the catalog can grow without changing anyone.
        modelBuilder.Entity<PlynlingTrait>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.Key }).IsUnique();
        });

        // Events: queue and history. The target is only a reference, nulled if that Plynling is abandoned.
        modelBuilder.Entity<PlynlingEventInstance>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasOne<Plynling>().WithMany().HasForeignKey(x => x.TargetPlynlingId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.PlynlingId, x.ResolvedAt });
            // The sweep deciding an expired event and the owner clicking it can race: the UPDATE only
            // lands while ResolvedAt is still null, so the second save throws and its whole unit of
            // work (growth, relation, journal) rolls back — an event is never applied twice.
            e.Property(x => x.ResolvedAt).IsConcurrencyToken();
        });

        // What a story left: memories (revealed or not yet) and marks (epithets, keepsakes, unlocks). Their
        // InstanceId is a plain column, not a foreign key: instances are history, never deleted on their own.
        modelBuilder.Entity<PlynlingMemory>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.MemoryKey }).IsUnique();
        });
        modelBuilder.Entity<PlynlingMark>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.Kind, x.Key }).IsUnique();
        });

        modelBuilder.Entity<PlynlingJournalEntry>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => x.PlynlingId);
        });

        // One row per pair, lower id first.
        modelBuilder.Entity<PlynlingRelation>(e =>
        {
            BelongsTo(e, x => x.PlynlingAId);
            BelongsTo(e, x => x.PlynlingBId);
            e.HasIndex(x => new { x.PlynlingAId, x.PlynlingBId }).IsUnique();
            e.HasIndex(x => x.PlynlingBId);
        });

        // The score's daily buckets (the total is Plynling.Score): kept on a dead one, so the hall of fame's
        // windows stay right.
        modelBuilder.Entity<PlynlingScoreDay>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.Day }).IsUnique();
            e.HasIndex(x => new { x.GuildId, x.Day });
        });

        // What /plynling stats counts, and who took care of it.
        modelBuilder.Entity<PlynlingCounter>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.Key }).IsUnique();
        });
        modelBuilder.Entity<PlynlingCarer>(e =>
        {
            BelongsTo(e, x => x.PlynlingId);
            e.HasIndex(x => new { x.PlynlingId, x.UserId }).IsUnique();
        });

        // A person's score across every Plynling they had: it outlives them all, so it belongs to none.
        modelBuilder.Entity<PlynlingOwnerScore>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());

        // ---- Le potager

        modelBuilder.Entity<GardenProfile>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());
        modelBuilder.Entity<GardenPlot>(e => e.HasIndex(x => new { x.GuildId, x.UserId, x.Slot }).IsUnique());
        modelBuilder.Entity<GardenHelp>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.OwnerId, x.HelperId, x.Day }).IsUnique();
            e.HasIndex(x => x.PlotId);
        });
        // Every harvest, seed, plot and enlargement (the stats, a Wrapped).
        modelBuilder.Entity<GardenLedgerEntry>(e => e.HasIndex(x => new { x.GuildId, x.UserId }));

        // ---- Cailloux and belongings. A count is read, checked, then saved: two gives of the same 5 items both read
        // 5, and without a token both saves land. With one the UPDATE only lands while the count is still the one
        // read, so the second save throws, its whole unit of work rolls back, and EconomySave runs it again.

        modelBuilder.Entity<PebbleWallet>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique();
            e.Property(x => x.Balance).IsConcurrencyToken();
        });
        modelBuilder.Entity<InventoryItem>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.Key }).IsUnique();
            e.Property(x => x.Quantity).IsConcurrencyToken();
        });
        modelBuilder.Entity<CollectionCompletion>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.UserId, x.SetKey }).IsUnique();
            e.Property(x => x.Count).IsConcurrencyToken();
        });
        modelBuilder.Entity<CollectionDailyStat>(e => e.HasIndex(x => new { x.GuildId, x.UserId, x.Day }).IsUnique());

        // One leading bid per hello: a new leader overwrites the row.
        modelBuilder.Entity<ShoutoutBid>(e =>
        {
            e.HasIndex(x => new { x.GuildId, x.ForDay }).IsUnique();
            e.Property(x => x.Amount).IsConcurrencyToken();
        });

        modelBuilder.Entity<CaillouxJar>(e =>
        {
            e.HasIndex(x => x.GuildId).IsUnique();
            e.Property(x => x.Filled).IsConcurrencyToken();
            e.Property(x => x.RewardsDone).IsConcurrencyToken();
        });
        modelBuilder.Entity<JarGift>(e => e.HasIndex(x => new { x.GuildId, x.UserId }).IsUnique());

        // A draw happens once: the second insert fails and its retry finds this row.
        modelBuilder.Entity<LotteryEntry>(e => e.HasIndex(x => new { x.GuildId, x.DrawDay, x.UserId }).IsUnique());
        modelBuilder.Entity<LotteryDraw>(e => e.HasIndex(x => new { x.GuildId, x.DrawDay }).IsUnique());

        // ---- Minecraft

        modelBuilder.Entity<MinecraftLink>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.UserId).ValueGeneratedNever();
            e.HasIndex(x => x.PlayerKey).IsUnique();
        });
        modelBuilder.Entity<MinecraftStat>(e => e.HasKey(x => x.Key));
        modelBuilder.Entity<MinecraftDailyStat>(e => e.HasIndex(x => new { x.Day, x.Key }).IsUnique());

        // Last, once every table is known.
        foreach (var table in modelBuilder.Model.GetEntityTypes().Where(t => t.ClrType.IsAssignableTo(typeof(IVersioned))).ToList())
            modelBuilder.Entity(table.ClrType).Property(nameof(IVersioned.Version)).IsConcurrencyToken();
    }
}
