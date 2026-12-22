using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>
/// The /work DM reminder, switched on from /balance: once a member's cooldown has ended, one DM
/// saying `/work` is ready again. Its own 2-minute loop (a couple of minutes late is nothing on a
/// 4-hour cooldown). Each wallet is claimed before the DM goes out, so a crash costs the DM and never
/// sends a second; a refused DM is dropped, never relayed to a channel. Not muted by silence mode:
/// the member asked for it, like a /remindme. The DM carries a « Travailler » button that does the
/// shift from there (EconomyComponentHandler), and « Travailler et fouiller » for members with a
/// living Plynling.
/// </summary>
public class WorkReminderService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    private readonly IServiceProvider _services;
    private readonly DiscordSocketClient _client;
    private readonly ResponsePicker _picker;
    private readonly ILogger<WorkReminderService> _logger;

    public WorkReminderService(IServiceProvider services, DiscordSocketClient client, ResponsePicker picker,
        ILogger<WorkReminderService> logger)
    {
        _services = services;
        _client = client;
        _picker = picker;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.EveryAsync(_client, _logger, Interval,
        () => Loop.SweepAsync(_services, _logger, FindDueAsync, w => $"send the /work reminder for wallet {w.Id}", RemindAsync), stoppingToken);

    private static async Task<List<PebbleWallet>> FindDueAsync(IServiceProvider services)
    {
        var now = DateTimeOffset.UtcNow;
        return (await services.GetRequiredService<PebbleService>().GetReminderWalletsAsync())
            .Where(w => PebbleEconomy.WorkReminderDue(w.LastWorkAt, w.WorkRemindedAt, now))
            .ToList();
    }

    private async Task RemindAsync(IServiceProvider services, PebbleWallet wallet)
    {
        // The Plynling is read before the claim: a failed read retries next pass instead of costing the DM.
        var hasPlynling = await services.GetRequiredService<PlynlingService>().HasLivingAsync(wallet.GuildId, wallet.UserId, DateTimeOffset.UtcNow);
        if (!await services.GetRequiredService<PebbleService>().ClaimWorkReminderAsync(wallet.Id)) return;
        await BotChat.DmAsync(_client, wallet.UserId, _picker.Pick(BotResponses.WorkReadyLines), _logger, "/work reminder",
            EconomyCards.WorkReadyComponents(wallet.GuildId, hasPlynling));
    }
}
