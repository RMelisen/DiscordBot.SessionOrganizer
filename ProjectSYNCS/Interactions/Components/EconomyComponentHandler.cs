using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /balance's reminder buttons, the « Travailler » / « Travailler et fouiller » buttons on the /work
// reminder DM, and « Réclamer » on the /daily one.
public class EconomyComponentHandler : InteractionModuleBase<SocketInteractionContext>
{
    private readonly PebbleService _pebbles;
    private readonly PlynlingService _plynlings;
    private readonly ResponsePicker _picker;
    private readonly PlynlingAnnouncer _announcer;
    private readonly ChouchouBook _chouchous;
    private readonly MorningGreetingService _morning;
    private readonly ILogger<EconomyComponentHandler> _logger;

    public EconomyComponentHandler(PebbleService pebbles, PlynlingService plynlings, ResponsePicker picker,
        PlynlingAnnouncer announcer, ChouchouBook chouchous, MorningGreetingService morning, ILogger<EconomyComponentHandler> logger)
    {
        _pebbles = pebbles;
        _plynlings = plynlings;
        _picker = picker;
        _announcer = announcer;
        _chouchous = chouchous;
        _morning = morning;
        _logger = logger;
    }

    // The /balance card is ephemeral, so whoever clicks is its owner, and the flag is always set
    // for Context.User. It writes the database before it can answer, so it defers first.
    [ComponentInteraction(EconomyModule.RemindOnId, ignoreGroupNames: true)]
    public Task OnRemindOnAsync() => SetAsync(() => _pebbles.SetWorkReminderAsync(Context.Guild.Id, Context.User.Id, true),
        EconomyModule.RemindOnNotice);

    [ComponentInteraction(EconomyModule.RemindOffId, ignoreGroupNames: true)]
    public Task OnRemindOffAsync() => SetAsync(() => _pebbles.SetWorkReminderAsync(Context.Guild.Id, Context.User.Id, false),
        EconomyModule.RemindOffNotice);

    [ComponentInteraction(EconomyModule.DailyRemindOnId, ignoreGroupNames: true)]
    public Task OnDailyRemindOnAsync() => SetAsync(() => _pebbles.SetDailyReminderAsync(Context.Guild.Id, Context.User.Id, true,
        _morning.GreetedToday(Context.Guild.Id)), EconomyModule.DailyRemindOnNotice);

    [ComponentInteraction(EconomyModule.DailyRemindOffId, ignoreGroupNames: true)]
    public Task OnDailyRemindOffAsync() => SetAsync(() => _pebbles.SetDailyReminderAsync(Context.Guild.Id, Context.User.Id, false, false),
        EconomyModule.DailyRemindOffNotice);

    private async Task SetAsync(Func<Task> set, string notice)
    {
        await DeferAsync();
        await set();
        var balance = await _pebbles.GetBalanceAsync(Context.Guild.Id, Context.User.Id);
        var (text, components) = EconomyModule.BalanceCard(balance, DateTimeOffset.UtcNow, notice);
        await ModifyOriginalResponseAsync(m =>
        {
            m.Content = text;
            m.Components = components;
        });
    }

    // The /daily reminder DM's « Réclamer »: the same claim as /daily, for the server in the id, then
    // like « Travailler »: the claim is posted in the Plynling channel (a /daily is public, the streak
    // is something to show) and the DM becomes the result with a link to it. A refusal (already
    // claimed, or gone from the server) stays private; either way the button goes.
    [ComponentInteraction(EconomyModule.DailyFromDmPrefix + "*", ignoreGroupNames: true)]
    public async Task OnDailyFromDmAsync(string guildIdText)
    {
        await DeferAsync();
        if (!ulong.TryParse(guildIdText, out var guildId)) return;

        var dm = await GetOriginalResponseAsync();
        if (Context.Client.GetGuild(guildId)?.GetUser(Context.User.Id) is null)
        {
            await ModifyOriginalResponseAsync(m => m.Components = new ComponentBuilder().Build());
            await FollowupAsync(EconomyModule.DailyFromDmGone, ephemeral: true);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var result = await _pebbles.ClaimDailyAsync(guildId, Context.User.Id, now, Random.Shared);
        var chouchou = await _chouchous.IsFavouriteAsync(guildId, Context.User.Id, now);
        var (text, refused) = EconomyModule.DailyReply(result, Context.User.Id, chouchou, _picker);
        if (refused)
        {
            await ModifyOriginalResponseAsync(m => m.Components = new ComponentBuilder().Build());
            await FollowupAsync(text, ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }

        var posted = await PostInChannelAsync(guildId, text, "/daily claim");
        await ModifyOriginalResponseAsync(m =>
        {
            m.Content = $"{dm.Content}\n\n{text}";
            m.AllowedMentions = AllowedMentions.None;
            m.Components = posted is null
                ? new ComponentBuilder().Build()
                : new ComponentBuilder()
                    .WithButton("Voir dans le salon", style: ButtonStyle.Link, url: posted.GetJumpUrl())
                    .Build();
        });
    }

    // The reminder DM's « Travailler »: the same shift as /work, for the server in the id. Clicked in
    // a DM, so there is no Context.Guild and only the recipient can click. A paid shift is also posted
    // in the Plynling channel, so it stays as visible as a /work there, and the DM becomes the result
    // with a link to that post (a button cannot move anyone to a channel by itself). A refusal stays
    // private; either way the buttons go, they have done their job.
    [ComponentInteraction(EconomyModule.WorkFromDmPrefix + "*", ignoreGroupNames: true)]
    public Task OnWorkFromDmAsync(string guildIdText) => FromDmAsync(guildIdText, forage: false);

    // « Travailler et fouiller »: the same shift, then the same forage as /plynling forage with no
    // place. Each half stands alone: a refused forage (no Plynling, too soon) never costs the shift,
    // and the reverse. What went through is posted together; the refusals come back privately.
    [ComponentInteraction(EconomyModule.WorkForageFromDmPrefix + "*", ignoreGroupNames: true)]
    public Task OnWorkForageFromDmAsync(string guildIdText) => FromDmAsync(guildIdText, forage: true);

    private async Task FromDmAsync(string guildIdText, bool forage)
    {
        await DeferAsync();
        if (!ulong.TryParse(guildIdText, out var guildId)) return;

        var dm = await GetOriginalResponseAsync();
        if (Context.Client.GetGuild(guildId)?.GetUser(Context.User.Id) is null)
        {
            await ModifyOriginalResponseAsync(m => m.Components = new ComponentBuilder().Build());
            await FollowupAsync(EconomyModule.WorkFromDmGone, ephemeral: true);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var done = new List<string>();
        var refusals = new List<string>();

        var work = await _pebbles.WorkAsync(guildId, Context.User.Id, PebbleEconomy.RollWorkPay(), now);
        var (workText, workRefused) = EconomyModule.WorkReply(work, _picker);
        (workRefused ? refusals : done).Add(workText);

        if (forage)
        {
            var found = await _plynlings.ForageAsync(guildId, Context.User.Id, now, Random.Shared);
            var (forageText, forageRefused) = PlynlingModule.ForageReply(found, Context.User.Id, _picker);
            (forageRefused ? refusals : done).Add(forageText);
        }

        if (done.Count == 0)
        {
            await ModifyOriginalResponseAsync(m => m.Components = new ComponentBuilder().Build());
            await FollowupAsync(string.Join("\n\n", refusals), ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }

        var text = string.Join("\n\n", done);
        var posted = await PostInChannelAsync(guildId, text, forage ? "/work shift and forage" : "/work shift");
        await ModifyOriginalResponseAsync(m =>
        {
            m.Content = $"{dm.Content}\n\n{text}";
            m.AllowedMentions = AllowedMentions.None;
            m.Components = posted is null
                ? new ComponentBuilder().Build()
                : new ComponentBuilder()
                    .WithButton("Voir dans le salon", style: ButtonStyle.Link, url: posted.GetJumpUrl())
                    .Build();
        });
        if (refusals.Count > 0)
            await FollowupAsync(string.Join("\n\n", refusals), ephemeral: true, allowedMentions: AllowedMentions.None);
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
