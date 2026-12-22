using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /config setup's controls (ConfigSetupCards). Every pick is saved at once through the same rules as
// the /config commands — a channel she can't post in is refused, a mirrored role goes through
// ConfigModule's create / set — then the page is redrawn in place. A refusal, or a role's result,
// comes as a private follow-up, like the command's own replies.
//
// IsStaff on every click: the setup message is ephemeral, but nothing about a component says who
// may press it. Each click defers first (the writes can outrun Discord's 3 seconds on the Pi).
public class ConfigSetupComponentHandler : SyncsModuleBase
{
    private readonly GuildConfigService _config;
    private readonly RoleMirror _mirror;
    private readonly PlynlingRoleService _plynlingRoles;
    private readonly QuizCrownService _crown;
    private readonly ILogger<ConfigSetupComponentHandler> _logger;

    public ConfigSetupComponentHandler(GuildConfigService config, RoleMirror mirror, PlynlingRoleService plynlingRoles,
        QuizCrownService crown, ILogger<ConfigSetupComponentHandler> logger)
    {
        _config = config;
        _mirror = mirror;
        _plynlingRoles = plynlingRoles;
        _crown = crown;
        _logger = logger;
    }

    [ComponentInteraction(ConfigSetupCards.Prefix + ":next:*", ignoreGroupNames: true)]
    public Task OnNextAsync(string page) => ShowAsync(page);

    [ComponentInteraction(ConfigSetupCards.Prefix + ":prev:*", ignoreGroupNames: true)]
    public Task OnPrevAsync(string page) => ShowAsync(page);

    [ComponentInteraction(ConfigSetupCards.Prefix + ":done", ignoreGroupNames: true)]
    public async Task OnDoneAsync()
    {
        if (!await BeginAsync()) return;
        var view = ConfigModule.SetupViewOf(Context.Guild, await _config.GetAsync(Context.Guild.Id));
        await RedrawAsync(ConfigSetupCards.BuildDone(view));
    }

    // A channel picked (or the select emptied). Read from the raw values: an emptied select sends none.
    [ComponentInteraction(ConfigSetupCards.Prefix + ":ch:*:*", ignoreGroupNames: true)]
    public async Task OnChannelAsync(string slotStr, string page)
    {
        if (ConfigSetupCards.ParseSlot(slotStr) is not { } slot) return;
        if (!await BeginAsync()) return;

        var guild = Context.Guild;
        ulong picked = PickedId();
        if (picked != 0)
        {
            if (guild.GetChannel(picked) is not { } channel) return;
            if (!ConfigModule.CanSendIn(guild, channel))
            {
                await ConfigModule.SayAsync(Context, ConfigModule.CannotSend(channel));
                await ShowAfterAsync(page);
                return;
            }
        }

        await _config.SetChannelAsync(guild.Id, slot, picked);
        _logger.LogInformation("/config setup: {Slot} set to {ChannelId} in guild {GuildId}.", slot, picked, guild.Id);
        await ShowAfterAsync(page);
    }

    // The features select: what is ticked is on, the rest off. Only the switches that change are
    // written, so an untouched feature keeps following its default.
    [ComponentInteraction(ConfigSetupCards.Prefix + ":feat:*", ignoreGroupNames: true)]
    public async Task OnFeaturesAsync(string page)
    {
        if (!await BeginAsync()) return;
        var guild = Context.Guild;
        var ticked = ((SocketMessageComponent)Context.Interaction).Data.Values?.ToHashSet() ?? new HashSet<string>();
        var config = await _config.GetAsync(guild.Id);

        foreach (var feature in ServerFeatures.All)
        {
            bool on = ticked.Contains(feature.Key);
            if (config.IsOn(feature.Key, guild.Id) == on) continue;
            await _config.SetFeatureAsync(guild.Id, feature.Key, on);
            _logger.LogInformation("/config setup: feature {Feature} {State} in guild {GuildId}.", feature.Key, on ? "on" : "off", guild.Id);
        }
        await ShowAfterAsync(page);
    }

    [ComponentInteraction(ConfigSetupCards.Prefix + ":role:*:*", ignoreGroupNames: true)]
    public async Task OnRoleAsync(string kind, string page)
    {
        if (!await BeginAsync()) return;
        var guild = Context.Guild;
        ulong picked = PickedId();

        if (kind == "moderator")
        {
            await _config.SetModeratorRoleAsync(guild.Id, picked);
        }
        else if (Setup(kind) is { } setup)
        {
            if (picked == 0)
                await setup.Store(0);   // like `clear`: stop managing it, touch nobody
            else if (guild.GetRole(picked) is { } role)
                await ConfigModule.SetManagedRoleAsync(Context, _mirror, setup, role,
                    conflict: ConfigModule.LevelTierOwning(await _config.GetAsync(guild.Id), role.Id));
        }
        else return;

        await ShowAfterAsync(page);
    }

    [ComponentInteraction(ConfigSetupCards.Prefix + ":create:*:*", ignoreGroupNames: true)]
    public async Task OnCreateAsync(string kind, string page)
    {
        if (Setup(kind) is not { } setup) return;
        if (!await BeginAsync()) return;

        await ConfigModule.CreateManagedRoleAsync(Context, _mirror, _logger, setup, await _config.GetAsync(Context.Guild.Id), name: null);
        await ShowAfterAsync(page);
    }

    // ---- Shared ------------------------------------------------------------------------------

    private ConfigModule.ManagedRole? Setup(string kind) => kind switch
    {
        "plynling" => ConfigModule.PlynlingRole(_config, _plynlingRoles, Context.Guild.Id),
        "quiz" => ConfigModule.QuizRole(_config, _crown, Context.Guild.Id),
        _ => null,
    };

    private async Task<bool> BeginAsync()
    {
        if (Context.Guild is null || await RefuseUnlessStaffAsync()) return false;
        await DeferAsync();
        return true;
    }

    private async Task ShowAsync(string page)
    {
        if (!await BeginAsync()) return;
        await ShowAfterAsync(page);
    }

    // After a defer: the page redrawn from what is stored now.
    private async Task ShowAfterAsync(string page)
    {
        var view = ConfigModule.SetupViewOf(Context.Guild, await _config.GetAsync(Context.Guild.Id));
        await RedrawAsync(ConfigSetupCards.Build(ConfigSetupCards.Parse(page), view));
    }

    private async Task RedrawAsync(MessageComponent components)
    {
        try
        {
            await ShowCardAsync(components);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not redraw /config setup in guild {GuildId}.", Context.Guild.Id);
        }
    }

    private ulong PickedId() =>
        ((SocketMessageComponent)Context.Interaction).Data.Values?.FirstOrDefault() is { } raw
        && ulong.TryParse(raw, out var id) ? id : 0;
}
