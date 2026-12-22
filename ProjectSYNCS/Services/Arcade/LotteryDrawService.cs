using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Draws the weekly lottery (/arcade lottery) once its Sunday 21:00 Paris has passed, and announces it
// in the bots channel: the winner, pinged alone, or her gloating when her own ticket won.
//
// Its own 1-minute tick, shared with no other loop: a draw announced long after the time /arcade
// lottery shows reads as broken. Built like GiveawayDrawService: nothing in memory (the entries and
// the draw rows are stored, so a restart resumes and a week due while the bot was down is drawn on
// the next pass).
//
// A draw is a notice the command set up, so it ignores silence mode, like giveaway draws.
internal sealed class LotteryDrawService : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    private const ulong WinSalt = 0x5359_4E43_534C_5457;   // "SYNCSLTW"
    private const ulong GloatSalt = 0x5359_4E43_534C_5447; // "SYNCSLTG"

    private readonly IServiceProvider _services;
    private readonly DiscordSocketClient _client;
    private readonly GuildConfigService _config;
    private readonly PlynlingAnnouncer _announcer;
    private readonly ILogger<LotteryDrawService> _logger;

    public LotteryDrawService(IServiceProvider services, DiscordSocketClient client, GuildConfigService config,
        PlynlingAnnouncer announcer, ILogger<LotteryDrawService> logger)
    {
        _services = services;
        _client = client;
        _config = config;
        _announcer = announcer;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.EveryAsync(_client, _logger, CheckInterval,
        () => Loop.SweepAsync(_services, _logger, s => s.GetRequiredService<LotteryService>().DueAsync(DateTimeOffset.UtcNow),
            d => $"draw the lottery {d.DrawDay} in guild {d.GuildId}", DrawAsync), stoppingToken);

    private async Task DrawAsync(IServiceProvider services, (ulong GuildId, int DrawDay) due)
    {
        var (guildId, drawDay) = due;
        // Decides, pays and records in one save; null if it was already drawn.
        if (await services.GetRequiredService<LotteryService>().DrawAsync(guildId, drawDay, Random.Shared, DateTimeOffset.UtcNow) is not { } result) return;
        _logger.LogInformation("Lottery {DrawDay} drawn in guild {GuildId}: winner {Winner}, pot {Pot}, paid {Paid}.",
            drawDay, guildId, result.Winner?.ToString() ?? "SYNCS", result.Pot, result.Paid);
        await AnnounceAsync(guildId, result);
    }

    // One step of the rotation per draw: the weeks since day zero, so consecutive Sundays walk the
    // pool's order one line at a time (a day number would jump seven).
    private static int WeekNumber(int drawDay) => DateOnly.FromDateTime(AppTime.FromDayKey(drawDay)).DayNumber / 7;

    private async Task AnnounceAsync(ulong guildId, LotteryResult result)
    {
        if (await BotsChannel.ResolveAsync(_client, _config, _announcer, guildId) is not { } channel)
        {
            _logger.LogWarning("Lottery {DrawDay} drawn in guild {GuildId}, but there is no channel to say so.", result.DrawDay, guildId);
            return;
        }

        if (result.Winner is { } winner)
        {
            var line = string.Format(DailyRotation.Pick(BotResponses.LotteryWinLines, WeekNumber(result.DrawDay), WinSalt),
                $"<@{winner}>", PebbleEconomy.Cailloux(result.Paid));
            // Meant to ping, the winner alone: never roles or everyone.
            await BotChat.PostWithTypingAsync(channel, line, _logger, "lottery draw",
                new AllowedMentions { UserIds = new List<ulong> { winner } });
            return;
        }

        var gloat = string.Format(DailyRotation.Pick(BotResponses.LotteryGloatLines, WeekNumber(result.DrawDay), GloatSalt),
            PebbleEconomy.Cailloux(result.Pot));
        await BotChat.PostWithTypingAsync(channel, gloat, _logger, "lottery draw", AllowedMentions.None);
    }
}
