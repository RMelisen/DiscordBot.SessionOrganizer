using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The level roles' hourly catch-up (LevelRoleService.SyncGuildAsync): what the level-up hook can't
// see — a rejoin, a role given or taken by hand, a call that failed. A new tier needs no wait: /config
// level-roles set and create start a pass of their own. Its own interval, like every loop.
public sealed class LevelRoleSweepService : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    // Past startup, so the member download (AlwaysDownloadUsers) has finished; RoleMirror skips a guild
    // whose list is still incomplete anyway.
    private static readonly TimeSpan FirstPass = TimeSpan.FromMinutes(10);

    private readonly DiscordSocketClient _client;
    private readonly LevelRoleService _roles;
    private readonly ILogger<LevelRoleSweepService> _logger;

    public LevelRoleSweepService(DiscordSocketClient client, LevelRoleService roles, ILogger<LevelRoleSweepService> logger)
    {
        _client = client;
        _roles = roles;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.EveryAsync(_client, _logger, CheckInterval,
        () => Loop.EachAsync(_logger, _client.Guilds, g => $"sync the level roles in guild {g.Id}", _roles.SyncGuildAsync), stoppingToken, FirstPass);
}
