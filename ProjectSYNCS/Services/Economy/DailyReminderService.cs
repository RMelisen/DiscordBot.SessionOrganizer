using Discord;
using Discord.Net;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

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

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(Interval, stoppingToken);
            if (_client.ConnectionState != ConnectionState.Connected) continue;

            var now = DateTimeOffset.UtcNow;
            List<(int Id, ulong GuildId, ulong UserId, bool Greeted)> due;
            try
            {
                await using var scope = _services.CreateAsyncScope();
                var wallets = await scope.ServiceProvider.GetRequiredService<PebbleService>().GetDailyReminderWalletsAsync();
                due = wallets
                    .Select(w => (Wallet: w, Greeted: _morning.GreetedToday(w.GuildId)))
                    .Where(x => DailyStreak.ReminderDue(x.Wallet.DailyDay, x.Wallet.DailyRemindedDay, x.Greeted, now))
                    // Someone no longer on the server (or a server she left) gets no DM about it.
                    .Where(x => _client.GetGuild(x.Wallet.GuildId)?.GetUser(x.Wallet.UserId) is not null)
                    .Select(x => (x.Wallet.Id, x.Wallet.GuildId, x.Wallet.UserId, x.Greeted))
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to read the /daily reminders.");
                continue;
            }

            foreach (var (id, guildId, userId, greeted) in due)
            {
                try
                {
                    await RemindAsync(id, guildId, userId, greeted);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send the /daily reminder for wallet {WalletId}.", id);
                }
            }
        }
    }

    private async Task RemindAsync(int walletId, ulong guildId, ulong userId, bool greeted)
    {
        int streak;
        await using (var scope = _services.CreateAsyncScope())
        {
            var (claimed, atStake) = await scope.ServiceProvider.GetRequiredService<PebbleService>()
                .ClaimDailyReminderAsync(walletId, greeted);
            if (!claimed) return;
            streak = atStake;
        }

        try
        {
            var user = await _client.GetUserAsync(userId);
            if (user is null) return;
            await user.SendMessageAsync(EconomyModule.DailyReadyText(_picker.Pick(BotResponses.DailyReadyLines), streak),
                allowedMentions: AllowedMentions.None, components: EconomyModule.DailyReadyComponents(guildId));
        }
        catch (HttpException ex) when (ex.DiscordCode == DiscordErrorCode.CannotSendMessageToUser)
        {
            _logger.LogDebug("/daily reminder for {UserId} not delivered: their DMs are closed.", userId);
        }
    }
}
