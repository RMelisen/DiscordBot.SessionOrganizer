using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

/// <summary>
/// Whack-a-Quokka: up to four times a day (12:00–23:00 Paris, on every server where the quokka feature is on — home by default) Quokka slips into
/// the bots channel, and the first to hit him wins a few cailloux. No interval, like
/// MorningGreetingService: it sleeps until each of the day's slots, which are computed from the
/// date (<see cref="QuokkaRaid.SlotsFor"/>) — a restart finds the same ones, nothing is stored.
/// A slot is skipped when nobody has spoken in the server for half an hour: he never shows up to
/// an empty room. BotService feeds it the messages that keep that clock, one per server. The slots
/// are the same on every server (they come from the date).
/// </summary>
public sealed class QuokkaRaidService : BackgroundService
{
    private readonly DiscordSocketClient _client;
    private readonly ArcadeTables _tables;
    private readonly PartyRunner _party;
    private readonly GuildConfigService _config;
    private readonly PlynlingAnnouncer _announcer;
    private readonly ResponsePicker _picker;
    private readonly IServiceProvider _services;
    private readonly ILogger<QuokkaRaidService> _logger;
    private readonly SilenceService _silence;

    // When a human last spoke, per server (ticks, UTC).
    private readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, long> _lastActivityTicks = new();

    public QuokkaRaidService(DiscordSocketClient client, ArcadeTables tables, PartyRunner party, GuildConfigService config,
        PlynlingAnnouncer announcer, ResponsePicker picker, IServiceProvider services, ILogger<QuokkaRaidService> logger, SilenceService silence)
    {
        _silence = silence;
        _client = client;
        _tables = tables;
        _party = party;
        _config = config;
        _announcer = announcer;
        _picker = picker;
        _services = services;
        _logger = logger;
    }

    /// <summary>A human spoke on a server, in a channel that counts: that room is awake.</summary>
    public async Task HandleMessageAsync(SocketMessage message)
    {
        if (message.Author.IsBot || message.Channel is not SocketGuildChannel channel) return;
        try
        {
            if (await _services.GetRequiredService<XpTracker>().IsChannelExcludedAsync(channel.Guild.Id, channel)) return;
        }
        catch
        {
            return;
        }
        _lastActivityTicks[channel.Guild.Id] = DateTimeOffset.UtcNow.UtcTicks;
    }

    private bool RoomAwake(ulong guildId) =>
        _lastActivityTicks.TryGetValue(guildId, out var ticks)
        && DateTimeOffset.UtcNow - new DateTimeOffset(ticks, TimeSpan.Zero) <= QuokkaRaid.ActiveWithin;

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Loop.AtAsync(_client, _logger, QuokkaRaid.SlotsFor,
        () => Loop.EachAsync(_logger, _client.Guilds, g => $"bring Quokka to guild {g.Id}", VisitAsync), stoppingToken);

    // Silence mode skips the slot; /debug quokka still brings him (the owner's own call).
    private async Task VisitAsync(SocketGuild guild)
    {
        if (RoomAwake(guild.Id) && !_silence.IsSilent(guild.Id)
            && (await _config.GetAsync(guild.Id)).IsOn(ServerFeatures.Quokka, guild.Id))
            await SpawnAsync(guild.Id);
    }

    /// <summary>Quokka shows up now (also /debug quokka). False when he couldn't (no channel, already there).</summary>
    public async Task<bool> SpawnAsync(ulong guildId)
    {
        var channel = await BotsChannel.ResolveAsync(_client, _config, _announcer, guildId);
        if (channel is null) return false;

        var visit = new QuokkaVisit
        {
            GuildId = guildId, ChannelId = channel.Id, Reward = QuokkaRaid.Reward(Random.Shared), Line = _picker.Pick(BotResponses.QuokkaRaidLines),
        };
        if (_tables.Open(visit) is not null) return false;

        try
        {
            var (embed, buttons) = PartyCards.QuokkaCard(visit);
            visit.MessageId = (await channel.SendMessageAsync(embed: embed, components: buttons, allowedMentions: AllowedMentions.None)).Id;
            _party.ScheduleQuokka(visit);
            return true;
        }
        catch
        {
            _tables.End(visit.Id);
            throw;
        }
    }
}
