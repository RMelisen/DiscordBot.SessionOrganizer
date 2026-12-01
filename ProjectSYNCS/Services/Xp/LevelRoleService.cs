using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// Who should hold each level role (/config level-roles): everyone whose level sits in the tier's band
// (its level, up to the next tier's), handed to RoleMirror, which applies it. One tier at a time:
// reaching the next tier swaps the role (Helpers/Xp/LevelRoles). Two paths, one rule:
//
// - SyncMemberAsync, right after a grant crosses a level (XpTracker) or staff adjust XP
//   (/admin xp), so the swap comes with the level-up card;
// - SyncGuildAsync, every hour (LevelRoleSweepService) and after every /config level-roles change
//   (a tier added or removed moves its neighbour's band too), which catches what raises nothing: a
//   rejoin, a role given or taken by hand, a call that failed.
//
// Singleton like RoleMirror; it scopes per unit of work and never injects a DB service. Nothing here
// throws to its caller. Public: /admin xp's module injects it.
public sealed class LevelRoleService
{
    private readonly IServiceProvider _services;
    private readonly GuildConfigService _config;
    private readonly RoleMirror _mirror;
    private readonly ILogger<LevelRoleService> _logger;

    public LevelRoleService(IServiceProvider services, GuildConfigService config, RoleMirror mirror,
        ILogger<LevelRoleService> logger)
    {
        _services = services;
        _config = config;
        _mirror = mirror;
        _logger = logger;
    }

    /// <summary>
    /// Who sits in tier <paramref name="level"/>'s band in this guild now (read-only). The tiers are
    /// read here, not passed in, so a preview right after a change sees the new neighbours.
    /// </summary>
    public async Task<HashSet<ulong>> LoadHoldersAsync(ulong guildId, int level)
    {
        var tiers = (await _config.GetAsync(guildId)).LevelRoles;
        // A tier removed meanwhile holds nobody (the open band would be wrong).
        if (tiers.FirstOrDefault(t => t.Level == level) is not { RoleId: not 0 } tier) return new HashSet<ulong>();
        var (from, until) = LevelRoles.Band(tiers, tier);

        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<XpService>().GetMembersInLevelBandAsync(guildId, from, until);
    }

    /// <summary>Brings every tier of the guild in line with the database, one pass per tier. Never throws.</summary>
    public async Task SyncGuildAsync(SocketGuild guild)
    {
        // GetAsync never throws (it degrades to an empty config), and MirrorGuildAsync catches
        // everything: keep it that way, the sweep relies on it.
        var tiers = (await _config.GetAsync(guild.Id)).LevelRoles;
        foreach (var tier in tiers)
        {
            var level = tier.Level;
            await _mirror.MirrorGuildAsync(guild, RoleKind.LevelTier(level), tier.RoleId,
                () => LoadHoldersAsync(guild.Id, level));
        }
    }

    /// <summary>A whole-guild pass in the background, after a /config change (the reply must not wait on it).</summary>
    public void StartGuildSync(SocketGuild guild, TimeSpan delay) =>
        _mirror.StartMirror(delay, () => SyncGuildAsync(guild));

    /// <summary>Brings one person in line with <paramref name="level"/>, their level now. Never throws.</summary>
    public async Task SyncMemberAsync(SocketGuild guild, ulong userId, int level)
    {
        try
        {
            var tiers = (await _config.GetAsync(guild.Id)).LevelRoles;
            foreach (var tier in tiers)
                await _mirror.MirrorMemberAsync(guild, RoleKind.LevelTier(tier.Level), tier.RoleId, userId,
                    LevelRoles.ShouldHold(tiers, tier, level));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Level role update failed for {UserId} in guild {GuildId}; the hourly pass will retry.",
                userId, guild.Id);
        }
    }
}
