using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>
/// The /daily DM reminder, switched on from /balance: each morning, one DM to a member who hasn't
/// claimed yet, a couple of minutes after the server's morning hello (or at
/// <see cref="DailyStreak.ReminderFallback"/> on a server without one). Its own 2-minute loop. Each
/// wallet is claimed before the DM goes out, so a crash costs the DM and never sends a second; a
/// refused DM is dropped, never relayed to a channel. Not muted by silence mode: the member asked for
/// it, like a /remindme (a silenced hello still passes its moment, see
/// <see cref="MorningGreetingService.GreetedToday"/>). The DM carries « Réclamer », which claims from
/// there (EconomyComponentHandler).
/// </summary>
public class DailyReminderService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    private readonly IServiceProvider _services;
    private readonly DiscordSocketClient _client;
    private readonly MorningGreetingService _morning;
    private readonly ResponsePicker _picker;
    private readonly ILogger<DailyReminderService> _logger;

    public DailyReminderService(IServiceProvider services, DiscordSocketClient client, MorningGreetingService morning,
        ResponsePicker picker, ILogger<DailyReminderService> logger)
    {
        _services = services;
        _client = client;
        _morning = morning;
        _picker = picker;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.EveryAsync(_client, _logger, Interval,
        () => Loop.SweepAsync(_services, _logger, FindDueAsync, d => $"send the /daily reminder for wallet {d.Wallet.Id}", RemindAsync), stoppingToken);

    private async Task<List<(PebbleWallet Wallet, bool Greeted)>> FindDueAsync(IServiceProvider services)
    {
        var now = DateTimeOffset.UtcNow;
        return (await services.GetRequiredService<PebbleService>().GetDailyReminderWalletsAsync())
            .Select(w => (Wallet: w, Greeted: _morning.GreetedToday(w.GuildId)))
            .Where(d => DailyStreak.ReminderDue(d.Wallet.DailyDay, d.Wallet.DailyRemindedDay, d.Greeted, now))
            // Someone no longer on the server (or a server she left) gets no DM about it.
            .Where(d => _client.GetGuild(d.Wallet.GuildId)?.GetUser(d.Wallet.UserId) is not null)
            .ToList();
    }

    private async Task RemindAsync(IServiceProvider services, (PebbleWallet Wallet, bool Greeted) due)
    {
        var (claimed, streak) = await services.GetRequiredService<PebbleService>().ClaimDailyReminderAsync(due.Wallet.Id, due.Greeted);
        if (!claimed) return;
        await BotChat.DmAsync(_client, due.Wallet.UserId, EconomyCards.DailyReadyText(_picker.Pick(BotResponses.DailyReadyLines), streak),
            _logger, "/daily reminder", EconomyCards.DailyReadyComponents(due.Wallet.GuildId));
    }
}
