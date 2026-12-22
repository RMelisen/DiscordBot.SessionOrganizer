using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>
/// SYNCS takes Ping-Qilin to visit someone (docs/agents/plynling/visits.md, *Her outings*): 0–2 times a day,
/// between 10:00 and 20:00 Paris, at moments computed from the date (<see cref="MascotOuting.MomentsFor"/>).
/// No interval, like QuokkaRaidService: it sleeps until the next moment after now, so a restart skips the
/// moments already past and never repeats one. The host is a random living Plynling that can receive a visit;
/// she picks her option from her traits (never « 💌 ») and posts the knock in the game channel (like deaths), pinging the
/// host's owner only. From there it is any visit: the existing pvr: handler plays it.
/// </summary>
public sealed class MascotVisitService : BackgroundService
{
    private readonly DiscordSocketClient _client;
    private readonly PlynlingAnnouncer _announcer;
    private readonly PlynlingCooldowns _cooldowns;
    private readonly SilenceService _silence;
    private readonly IServiceProvider _services;
    private readonly ILogger<MascotVisitService> _logger;

    public MascotVisitService(DiscordSocketClient client, PlynlingAnnouncer announcer,
        PlynlingCooldowns cooldowns, SilenceService silence, IServiceProvider services,
        ILogger<MascotVisitService> logger)
    {
        _client = client;
        _announcer = announcer;
        _cooldowns = cooldowns;
        _silence = silence;
        _services = services;
        _logger = logger;
    }

    // Her id is bound on the first Ready: before that, there is nobody to take out.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.AtAsync(_client, _logger, MascotOuting.MomentsFor,
        () => Loop.EachAsync(_logger, _client.Guilds.Where(g => PlynlingMascot.OwnerId != 0 && !_silence.IsSilent(g.Id)),
            g => $"take Ping-Qilin out in guild {g.Id}", g => GoVisitingAsync(g, DateTimeOffset.UtcNow)), stoppingToken);

    /// <summary>One outing on this server, now. False when she stayed home (frozen, nobody to visit, no game channel).</summary>
    public async Task<bool> GoVisitingAsync(SocketGuild guild, DateTimeOffset now)
    {
        var botId = PlynlingMascot.OwnerId;
        await using var scope = _services.CreateAsyncScope();
        var plynlings = scope.ServiceProvider.GetRequiredService<PlynlingService>();
        var visits = scope.ServiceProvider.GetRequiredService<PlynlingVisitRunner>();
        var her = await plynlings.GetCurrentAsync(guild.Id, botId, now);
        if (her is null || PlynlingLife.IsFrozen(her)) return false;

        var day = AppTime.DayKey(now);
        var candidates = (await plynlings.GetLivingAsync(guild.Id, now))
            .Where(p => MascotOuting.CanHost(p, now)
                        && guild.GetUser(p.OwnerId) is { IsBot: false }
                        && !_cooldowns.VisitedToday(botId, p.OwnerId, day)
                        && !_cooldowns.OutingClaimed(guild.Id, p.OwnerId, day))
            .OrderBy(_ => Random.Shared.Next())
            .ToList();
        foreach (var candidate in candidates)
        {
            // Every rule of a member's visit (stored « déjà vus », sickness, freeze…), then the scene.
            if ((await visits.PrepareAsync(guild.Id, botId, candidate.OwnerId, now)).Visit is not { } visit) continue;

            // The game channel, like deaths and village stories: a visit is part of the game, not bot noise.
            if (await _announcer.ResolveGameChannelAsync(guild.Id) is not { } channel)
            {
                _logger.LogInformation("Ping-Qilin stays home in guild {GuildId}: no game channel there.", guild.Id);
                return false;
            }
            if (!_cooldowns.TryClaimOuting(guild.Id, candidate.OwnerId, day)) continue;   // knocked earlier today
            var option = VisitOdds.MascotOption(visit.Scene, await plynlings.AxesAsync(visit.Visitor));
            var knock = PlynlingVisitCards.BuildKnock(visit.Scene, option, visit.Visitor, visit.Host, candidate.OwnerId,
                now + PlynlingLife.VisitInviteLife, now);
            // The one ping of a visit: the invited owner only, never a role.
            await channel.SendCardAsync(knock,
                allowedMentions: new AllowedMentions { UserIds = new List<ulong> { candidate.OwnerId } });
            _logger.LogInformation("Ping-Qilin went to visit {Host} in guild {GuildId}.", candidate.Id, guild.Id);
            return true;
        }
        return false;
    }
}
