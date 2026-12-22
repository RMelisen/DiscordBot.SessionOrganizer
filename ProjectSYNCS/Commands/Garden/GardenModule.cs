using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /garden — le potager: plots that grow over real time, harvested for produce and garden XP, and
// neighbours who give a hand. Two subcommands, `view` and `stats` (its history); everything else is the
// card's buttons and selects (GardenCards, GardenComponentHandler). Public, like the Plynling card, so a posted garden
// invites help. Guild-only: every query is scoped to Context.Guild.Id.
[CommandContextType(InteractionContextType.Guild)]
[Group("garden", "Le potager : fais pousser, récolte et aide tes voisins")]
public class GardenModule : SyncsModuleBase
{
    private readonly GardenService _garden;

    public GardenModule(GardenService garden) => _garden = garden;

    [SlashCommand("view", "Voir son potager ou celui de quelqu'un")]
    public async Task ViewAsync([Summary("user", "Le potager de qui (le tien par défaut)")] IUser? user = null)
    {
        if (await OpenAsync(user ??= Context.User) is not { } view) return;
        await SendCardAsync(GardenCards.Build(view, Context.User.Id, BotResponses.DisplayNameFor(user), 0, DateTimeOffset.UtcNow));
    }

    [SlashCommand("stats", "Les statistiques de son potager ou de celui de quelqu'un")]
    public async Task StatsAsync([Summary("user", "Le potager de qui (le tien par défaut)")] IUser? user = null)
    {
        if (await OpenAsync(user ??= Context.User) is null) return;
        var stats = await _garden.StatsAsync(Context.Guild.Id, user.Id);   // never null: there is a garden
        await SendCardAsync(GardenCards.BuildStats(stats!, BotResponses.DisplayNameFor(user), 0, 0));
    }

    // That person's garden, or a private refusal. One's own is started on first sight; someone else's is only
    // looked at.
    private async Task<GardenView?> OpenAsync(IUser user)
    {
        if (user.IsBot)
        {
            await RefuseAsync(GardenText.BotGarden);
            return null;
        }
        await DeferAsync();
        var view = user.Id == Context.User.Id
            ? await _garden.GetOrStartAsync(Context.Guild.Id, user.Id)
            : await _garden.PeekAsync(Context.Guild.Id, user.Id);
        if (view is null) await RefuseAsync(GardenText.NoneFor(BotResponses.DisplayNameFor(user)));
        return view;
    }
}
