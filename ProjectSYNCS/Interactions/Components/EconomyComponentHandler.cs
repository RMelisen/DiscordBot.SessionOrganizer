using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /balance's reminder buttons, the « Travailler » / « Travailler et fouiller » buttons on the /work
// reminder DM, and « Réclamer » on the /daily one.
public class EconomyComponentHandler : SyncsModuleBase
{
    private readonly PebbleService _pebbles;
    private readonly EarningService _earnings;
    private readonly PlynlingAnnouncer _announcer;
    private readonly MorningGreetingService _morning;
    private readonly ILogger<EconomyComponentHandler> _logger;

    public EconomyComponentHandler(PebbleService pebbles, EarningService earnings, PlynlingAnnouncer announcer,
        MorningGreetingService morning, ILogger<EconomyComponentHandler> logger)
    {
        _pebbles = pebbles;
        _earnings = earnings;
        _announcer = announcer;
        _morning = morning;
        _logger = logger;
    }

    // The /balance card is ephemeral, so whoever clicks is its owner, and the flag is always set
    // for Context.User. It writes the database before it can answer, so it defers first.
    [ComponentInteraction(EconomyCards.RemindOnId, ignoreGroupNames: true)]
    public Task OnRemindOnAsync() => SetAsync(() => _pebbles.SetWorkReminderAsync(Context.Guild.Id, Context.User.Id, true),
        EconomyCards.RemindOnNotice);

    [ComponentInteraction(EconomyCards.RemindOffId, ignoreGroupNames: true)]
    public Task OnRemindOffAsync() => SetAsync(() => _pebbles.SetWorkReminderAsync(Context.Guild.Id, Context.User.Id, false),
        EconomyCards.RemindOffNotice);

    [ComponentInteraction(EconomyCards.DailyRemindOnId, ignoreGroupNames: true)]
    public Task OnDailyRemindOnAsync() => SetAsync(() => _pebbles.SetDailyReminderAsync(Context.Guild.Id, Context.User.Id, true,
        _morning.GreetedToday(Context.Guild.Id)), EconomyCards.DailyRemindOnNotice);

    [ComponentInteraction(EconomyCards.DailyRemindOffId, ignoreGroupNames: true)]
    public Task OnDailyRemindOffAsync() => SetAsync(() => _pebbles.SetDailyReminderAsync(Context.Guild.Id, Context.User.Id, false, false),
        EconomyCards.DailyRemindOffNotice);

    private async Task SetAsync(Func<Task> set, string notice)
    {
        await DeferAsync();
        await set();
        var balance = await _pebbles.GetBalanceAsync(Context.Guild.Id, Context.User.Id);
        var (text, buttons) = EconomyCards.BalanceCard(balance, DateTimeOffset.UtcNow, notice);
        await RewriteAsync(text, buttons: buttons);
    }

    // The reminder DMs' buttons do what their command does, for the server in the id: clicked in a DM, so there is
    // no Context.Guild and only the recipient can click. What went through is posted in the Plynling channel, as
    // visible as the command there, and the DM becomes the result with a link to that post (a button cannot move
    // anyone to a channel by itself). A refusal stays private; either way the buttons go, they have done their job.

    [ComponentInteraction(EconomyCards.DailyFromDmPrefix + "*", ignoreGroupNames: true)]
    public Task OnDailyFromDmAsync(string guildIdText) =>
        FromDmAsync(guildIdText, EconomyCards.DailyFromDmGone, "/daily claim", _earnings.DailyAsync);

    [ComponentInteraction(EconomyCards.WorkFromDmPrefix + "*", ignoreGroupNames: true)]
    public Task OnWorkFromDmAsync(string guildIdText) =>
        FromDmAsync(guildIdText, EconomyCards.WorkFromDmGone, "/work shift", _earnings.WorkAsync);

    // « Travailler et fouiller »: the forage has no place. Each half stands alone: a refused forage (no Plynling,
    // too soon) never costs the shift, and the reverse.
    [ComponentInteraction(EconomyCards.WorkForageFromDmPrefix + "*", ignoreGroupNames: true)]
    public Task OnWorkForageFromDmAsync(string guildIdText) =>
        FromDmAsync(guildIdText, EconomyCards.WorkFromDmGone, "/work shift and forage", _earnings.WorkAsync,
            (guildId, userId) => _earnings.ForageAsync(guildId, userId));

    private async Task FromDmAsync(string guildIdText, string gone, string what,
        params Func<ulong, ulong, Task<(string Text, bool Refused)>>[] earn)
    {
        await DeferAsync();
        if (!ulong.TryParse(guildIdText, out var guildId)) return;

        var dm = await GetOriginalResponseAsync();
        if (Context.Client.GetGuild(guildId)?.GetUser(Context.User.Id) is null)
        {
            await RewriteAsync();
            await FollowupAsync(gone, ephemeral: true);
            return;
        }

        var replies = new List<(string Text, bool Refused)>();
        foreach (var one in earn) replies.Add(await one(guildId, Context.User.Id));
        string Said(bool refused) => string.Join("\n\n", replies.Where(r => r.Refused == refused).Select(r => r.Text));

        if (Said(refused: false) is { Length: > 0 } done)
        {
            var link = await PostInChannelAsync(guildId, done, what) is { } posted
                ? new ComponentBuilder().WithButton("Voir dans le salon", style: ButtonStyle.Link, url: posted.GetJumpUrl()).Build()
                : null;
            await RewriteAsync($"{dm.Content}\n\n{done}", buttons: link);
        }
        else await RewriteAsync();

        if (Said(refused: true) is { Length: > 0 } refusals)
            await FollowupAsync(refusals, ephemeral: true, allowedMentions: AllowedMentions.None);
    }

    // The public copy of what was done, as a /work (/plynling forage, /daily) in the channel would read:
    // who did it, as a pill that never pings. The Plynling channel, where deaths go, with no fallback.
    // A Discord failure costs the post, never the pay or the find.
    private async Task<IUserMessage?> PostInChannelAsync(ulong guildId, string text, string what)
    {
        try
        {
            var channel = await _announcer.ResolveGameChannelAsync(guildId);
            if (channel is null) return null;
            return await channel.SendMessageAsync($"<@{Context.User.Id}>\n{text}",
                allowedMentions: AllowedMentions.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to post the {What} from the DM in guild {GuildId}.", what, guildId);
            return null;
        }
    }
}
