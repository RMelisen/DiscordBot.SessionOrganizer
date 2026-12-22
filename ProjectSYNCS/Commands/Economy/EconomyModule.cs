using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// The cailloux commands. Guild-only: a wallet belongs to one server.
[CommandContextType(InteractionContextType.Guild)]
public class EconomyModule : SyncsModuleBase
{
    private readonly PebbleService _pebbles;
    private readonly EarningService _earnings;

    public EconomyModule(PebbleService pebbles, EarningService earnings)
    {
        _pebbles = pebbles;
        _earnings = earnings;
    }

    // Public, in her voice: routine actions are public because they happen in a
    // dedicated channel. Works without owning a Plynling — people save up before
    // adopting, and keep earning after a death.
    [SlashCommand("work", "Travailler pour gagner des cailloux (toutes les 4 h)")]
    public async Task WorkAsync()
    {
        var (text, refused) = await _earnings.WorkAsync(Context.Guild.Id, Context.User.Id);
        await RespondAsync(text, ephemeral: refused, allowedMentions: AllowedMentions.None);
    }

    // Public, like /work: the streak is something to show. Deferred, since the claim writes before
    // anything shows; a refusal stays private.
    [SlashCommand("daily", "Ta récompense du jour, qui grandit avec ta série")]
    public async Task DailyAsync()
    {
        await DeferAsync();
        var (text, refused) = await _earnings.DailyAsync(Context.Guild.Id, Context.User.Id);
        await (refused ? RefuseAsync(text) : RewriteAsync(text));
    }

    // Private: balances are nobody else's business, and nothing in v1 needs a rich list.
    // The passive line makes the cap visible rather than mysterious. Ephemeral, so whoever clicks
    // its reminder button (EconomyComponentHandler) is its owner.
    [SlashCommand("balance", "Voir tes cailloux (visible par toi seul)")]
    public async Task BalanceAsync()
    {
        var balance = await _pebbles.GetBalanceAsync(Context.Guild.Id, Context.User.Id);
        var (text, buttons) = EconomyCards.BalanceCard(balance, DateTimeOffset.UtcNow, null);
        await RespondAsync(text, components: buttons, ephemeral: true);
    }

    // Public when it goes through, so the gift is seen; both people as pills, never pinged. The amount
    // and the tax are capped at the option too, so Discord refuses them before anything runs. Deferred,
    // since the save comes before anything shows; a refusal stays private, like /daily's.
    [SlashCommand("pay", "Donner des cailloux à quelqu'un (taxe de 10 %)")]
    public async Task PayAsync(
        [Summary("member", "Qui reçoit les cailloux")] IUser member,
        [Summary("amount", "Combien (la taxe de 10 % s'ajoute, à ta charge)"), MinValue(PebbleEconomy.PayMin), MaxValue(PebbleEconomy.PayDailyCap)] long amount)
    {
        if (member.Id == Context.User.Id)
        {
            await RespondAsync(EconomyCards.PaySelfRefusal, ephemeral: true);
            return;
        }
        if (member.IsBot)
        {
            await RespondAsync(EconomyCards.PayBotRefusal, ephemeral: true);
            return;
        }

        await DeferAsync();
        var result = await _pebbles.PayAsync(Context.Guild.Id, Context.User.Id, member.Id, amount, DateTimeOffset.UtcNow);
        var (text, refused) = EconomyCards.PayReply(result, Context.User.Id, member.Id);
        await (refused ? RefuseAsync(text) : RewriteAsync(text));
    }
}
