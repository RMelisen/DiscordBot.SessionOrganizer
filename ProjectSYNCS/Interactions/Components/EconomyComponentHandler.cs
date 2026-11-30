using Discord;
using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /balance's reminder button, and the « Travailler » / « Travailler et fouiller » buttons on the
// reminder DM.
public class EconomyComponentHandler : InteractionModuleBase<SocketInteractionContext>
{
    private readonly PebbleService _pebbles;
    private readonly PlynlingService _plynlings;
    private readonly ResponsePicker _picker;
    private readonly PlynlingAnnouncer _announcer;
    private readonly ILogger<EconomyComponentHandler> _logger;

    public EconomyComponentHandler(PebbleService pebbles, PlynlingService plynlings, ResponsePicker picker,
        PlynlingAnnouncer announcer, ILogger<EconomyComponentHandler> logger)
    {
        _pebbles = pebbles;
        _plynlings = plynlings;
        _picker = picker;
        _announcer = announcer;
        _logger = logger;
    }

    // The /balance card is ephemeral, so whoever clicks is its owner, and the flag is always set
    // for Context.User. It writes the database before it can answer, so it defers first.
    [ComponentInteraction(EconomyModule.RemindOnId, ignoreGroupNames: true)]
    public Task OnRemindOnAsync() => SetAsync(true);

    [ComponentInteraction(EconomyModule.RemindOffId, ignoreGroupNames: true)]
    public Task OnRemindOffAsync() => SetAsync(false);

    private async Task SetAsync(bool on)
    {
        await DeferAsync();
        await _pebbles.SetWorkReminderAsync(Context.Guild.Id, Context.User.Id, on);
        var balance = await _pebbles.GetBalanceAsync(Context.Guild.Id, Context.User.Id);
        var (text, components) = EconomyModule.BalanceCard(balance, DateTimeOffset.UtcNow, on ? EconomyModule.RemindOnNotice : EconomyModule.RemindOffNotice);
        await ModifyOriginalResponseAsync(m =>
        {
            m.Content = text;
            m.Components = components;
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
        var posted = await PostInChannelAsync(guildId, text);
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

    // The public copy of what was done, as a /work (and /plynling forage) in the channel would read:
    // who did it, as a pill that never pings. The Plynling channel, where deaths go, with no fallback.
    // A Discord failure costs the post, never the pay or the find.
    private async Task<IUserMessage?> PostInChannelAsync(ulong guildId, string text)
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
            _logger.LogWarning(ex, "Failed to post the /work shift (and forage) from the DM in guild {GuildId}.", guildId);
            return null;
        }
    }
}
