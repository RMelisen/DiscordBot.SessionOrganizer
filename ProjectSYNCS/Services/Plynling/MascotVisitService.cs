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
    private readonly ResponsePicker _picker;
    private readonly SilenceService _silence;
    private readonly IServiceProvider _services;
    private readonly ILogger<MascotVisitService> _logger;

    public MascotVisitService(DiscordSocketClient client, PlynlingAnnouncer announcer,
        PlynlingCooldowns cooldowns, ResponsePicker picker, SilenceService silence, IServiceProvider services,
        ILogger<MascotVisitService> logger)
    {
        _client = client;
        _announcer = announcer;
        _cooldowns = cooldowns;
        _picker = picker;
        _silence = silence;
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTimeOffset.UtcNow;
            var today = AppTime.DayKey(now);
            var next = MascotOuting.MomentsFor(today).Concat(MascotOuting.MomentsFor(PlynlingLife.NextDay(today)))
                .FirstOrDefault(t => t > now);
            if (next == default)
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);   // two days without one: look again later
                continue;
            }

            await Task.Delay(next - now, stoppingToken);
            if (_client.ConnectionState == ConnectionState.Connected && PlynlingMascot.OwnerId != 0)
            {
                // One try per server: an exception escaping ExecuteAsync stops the whole host.
                foreach (var guild in _client.Guilds)
                {
                    try
                    {
                        if (!_silence.IsSilent(guild.Id)) await GoVisitingAsync(guild, DateTimeOffset.UtcNow);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Ping-Qilin's outing failed in guild {GuildId}.", guild.Id);
                    }
                }
            }
            // Past this moment either way.
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    /// <summary>One outing on this server, now. False when she stayed home (frozen, nobody to visit, no game channel).</summary>
    public async Task<bool> GoVisitingAsync(SocketGuild guild, DateTimeOffset now)
    {
        var botId = PlynlingMascot.OwnerId;
        await using var scope = _services.CreateAsyncScope();
        var plynlings = scope.ServiceProvider.GetRequiredService<PlynlingService>();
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
            var prep = await PlynlingModule.PrepareVisitAsync(plynlings, _cooldowns, _picker, guild.Id, botId, candidate.OwnerId,
                hostIsBot: false, now);
            if (prep.Refusal is not null || prep.Scene is null || prep.Mine is null || prep.Theirs is null) continue;

            // The game channel, like deaths and village stories: a visit is part of the game, not bot noise.
            if (await _announcer.ResolveGameChannelAsync(guild.Id) is not { } channel)
            {
                _logger.LogInformation("Ping-Qilin stays home in guild {GuildId}: no game channel there.", guild.Id);
                return false;
            }
            if (!_cooldowns.TryClaimOuting(guild.Id, candidate.OwnerId, day)) continue;   // knocked earlier today
            var option = VisitOdds.MascotOption(prep.Scene, await plynlings.AxesAsync(prep.Mine));
            var knock = PlynlingVisitCards.BuildKnock(prep.Scene, option, prep.Mine, prep.Theirs, candidate.OwnerId,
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
