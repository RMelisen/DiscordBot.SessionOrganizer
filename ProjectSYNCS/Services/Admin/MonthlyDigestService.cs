using System.Text;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Her monthly reports: on the 1st, from 09:00 Paris, for the month just ended (a calendar month,
// ReportWindow.CalendarMonth), one digest to Papa and one to Tata, each in their DMs. Each opens
// with a line of hers and « Le mois en bref » (ReportService.BuildBriefAsync: a few figures and
// « À regarder », DigestBrief), then the reports of ReportKinds.Digest(recipient), one per message.
// Papa's is about her running well (commands, the Pi, what she can't answer, the quiz) and also gets
// the chat-answer counts and the last unanswered messages as a file; Tata's is the server's life.
//
// report-state.json, next to the database (so under /data in production), keeps the last month sent
// to each; it is written *before* sending, so a crash costs a digest, never a second one. With no
// file yet (first start after the update, or a lost /data), or no field yet for a recipient, the
// previous month is marked as sent without sending: a deploy never DMs a surprise. The two are
// claimed and sent apart: closed DMs on one side never cost the other. /debug digest sends either
// version to Papa on demand.
//
// Its own hourly loop, like the other loops (root CLAUDE.md): the 1st at 09:00 give or take an
// hour is fine, and a digest missed while she was down goes out at the next check that month.
public sealed class MonthlyDigestService : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    private readonly DiscordSocketClient _client;
    private readonly IServiceProvider _services;
    private readonly ILogger<MonthlyDigestService> _logger;
    private readonly StateFile _state;

    public MonthlyDigestService(DiscordSocketClient client, IServiceProvider services, IConfiguration config,
        ILogger<MonthlyDigestService> logger)
    {
        _client = client;
        _services = services;
        _logger = logger;

        _state = new StateFile(config, "report-state.json", logger);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // No file, or a recipient with no field yet: last month counts as sent, so nobody gets a
        // surprise digest the day this ships.
        var (year, month) = MonthlyDigest.PreviousMonth(DateTimeOffset.UtcNow);
        var previous = MonthlyDigest.MonthKey(year, month);
        var state = LoadState();
        if (state is null) SaveState(new DigestState(previous, previous));
        else if (state.TataLastMonth is null) SaveState(state with { TataLastMonth = previous });

        return Loop.EveryAsync(_client, _logger, CheckInterval,
            () => Loop.EachAsync(_logger, Enum.GetValues<DigestRecipient>(), r => $"send the {r} digest", SendIfDueAsync), stoppingToken);
    }

    private async Task SendIfDueAsync(DigestRecipient recipient)
    {
        var state = LoadState() ?? new DigestState(0, 0);
        var last = recipient == DigestRecipient.Tata ? state.TataLastMonth ?? 0 : state.LastMonth;
        if (MonthlyDigest.Due(DateTimeOffset.UtcNow, last) is not { } due) return;

        // Claimed before sending: a crash mid-send costs this digest, never a second one.
        var key = MonthlyDigest.MonthKey(due.Year, due.Month);
        SaveState(recipient == DigestRecipient.Tata ? state with { TataLastMonth = key } : state with { LastMonth = key });
        await SendAsync(recipient, due.Year, due.Month, toOwner: recipient == DigestRecipient.Owner);
    }

    /// <summary>
    /// Sends <paramref name="recipient"/>'s digest for one month now, without touching the state: the
    /// loop's send, and /debug digest's. <paramref name="toOwner"/> sends it to Papa whoever it is for
    /// (the preview of Tata's version). Returns whether the first message went out (the reports after
    /// it may have failed one by one, logged).
    /// </summary>
    public async Task<bool> SendAsync(DigestRecipient recipient, int year, int month, bool toOwner)
    {
        var window = ReportWindow.CalendarMonth(year, month);
        var monthIndex = year * 12 + month;
        var targetId = toOwner ? AvailabilityService.OwnerId : BotResponses.TataId;
        var opening = recipient == DigestRecipient.Tata ? BotResponses.TataDigestLines : BotResponses.OwnerDigestLines;
        var line = string.Format(DailyRotation.Pick(opening, monthIndex, salt: 0xD16E57), window.Label);
        if (recipient == DigestRecipient.Tata && toOwner) line = "-# Aperçu : la version de Tata.\n" + line;
        var quiet = DailyRotation.Pick(BotResponses.DigestQuietLines, monthIndex, salt: 0x9E1E7);

        // Every part on its own: a failed one doesn't cost the others.
        Embed? brief = null;
        await Loop.TryAsync(_logger, $"build the {recipient} brief for {window.Label}", async () =>
        {
            await using var scope = _services.CreateAsyncScope();
            brief = await scope.ServiceProvider.GetRequiredService<ReportService>().BuildBriefAsync(recipient, HomeGuild.Id, window, quiet);
        });
        if (await BotChat.DmAsync(_client, targetId, line, _logger, "monthly digest", embed: brief) is not { Channel: var dm }) return false;

        // One report per message: several embeds in one could pass the 6000-character cap.
        await Loop.EachAsync(_logger, ReportKinds.Digest(recipient), kind => $"send the {kind} report for {window.Label}", async kind =>
        {
            await using var scope = _services.CreateAsyncScope();
            var reports = scope.ServiceProvider.GetRequiredService<ReportService>();
            if (await reports.IsEmptyAsync(kind, window)) return;
            await dm.SendMessageAsync(embed: await reports.BuildAsync(kind, HomeGuild.Id, window, names: true), allowedMentions: AllowedMentions.None);
        });

        if (recipient == DigestRecipient.Owner)
            await Loop.TryAsync(_logger, $"send the chat answers for {window.Label}", () => SendAnswersAsync(dm));
        _logger.LogInformation("Monthly digest for {Month} sent ({Recipient}).", window.Label, recipient);
        return true;
    }

    // Papa's « messages sans réponse » in full: the chat-answer counts by path over 30 days (as
    // /debug answers shows them; they are kept by rolling period, not by calendar month), and the
    // messages she found nothing specific to say to over the same 30 rolling days, as a file.
    private async Task SendAnswersAsync(IMessageChannel dm)
    {
        await using var scope = _services.CreateAsyncScope();
        var answers = scope.ServiceProvider.GetRequiredService<ChatAnswerService>();
        var counts = await answers.GetAsync(HomeGuild.Id, StatsPeriod.Month);
        await dm.SendMessageAsync(embed: AnswerStatsCards.BuildTypes(counts, StatsPeriod.Month), allowedMentions: AllowedMentions.None);

        var messages = await answers.GetUnansweredAsync(HomeGuild.Id, UnansweredLog.KeptDays);
        if (messages.Count == 0) return;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(AnswerStatsCards.BuildExamples(messages, UnansweredLog.KeptDays)));
        await dm.SendFileAsync(stream, "sans-reponse.txt",
            $"**{messages.Count}** {FrenchText.Plural(messages.Count, "message", "messages")} sans réponse précise sur les {UnansweredLog.KeptDays} derniers jours.",
            allowedMentions: AllowedMentions.None);
    }

    // What a restart must not forget: the last month whose digest went out (yyyymm), to Papa
    // (LastMonth, the field's name from before Tata had one) and to Tata (null until first set).
    private sealed record DigestState(int LastMonth, int? TataLastMonth = null);

    private DigestState? LoadState() => _state.ReadJson<DigestState>("a digest may go out twice.");

    private void SaveState(DigestState state) => _state.WriteJson(state, "a digest may go out twice.");
}
