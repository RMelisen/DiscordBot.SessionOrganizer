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

    [NoPremiumPrank]   // answers through Context.Interaction (FollowupCardAsync)
    [SlashCommand("view", "Voir son potager ou celui de quelqu'un")]
    public async Task ViewAsync([Summary("user", "Le potager de qui (le tien par défaut)")] IUser? user = null)
    {
        var target = user ?? Context.User;
        if (target.IsBot)
        {
            await RespondAsync(GardenText.BotGarden, ephemeral: true);
            return;
        }

        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var own = target.Id == Context.User.Id;
        // One's own garden is started on first sight; someone else's is only looked at.
        var view = own
            ? await _garden.GetOrStartAsync(Context.Guild.Id, target.Id, now)
            : await _garden.PeekAsync(Context.Guild.Id, target.Id, now);
        if (view is null)
        {
            await DeleteOriginalResponseAsync();
            await FollowupAsync(string.Format(GardenText.NoGarden, GardenText.Safe(BotResponses.DisplayNameFor(target))),
                ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        await Context.Interaction.FollowupCardAsync(
            GardenCards.Build(view, Context.User.Id, BotResponses.DisplayNameFor(target), 0, now));
    }

    [NoPremiumPrank]   // answers through Context.Interaction (FollowupCardAsync)
    [SlashCommand("stats", "Les statistiques de son potager ou de celui de quelqu'un")]
    public async Task StatsAsync([Summary("user", "Le potager de qui (le tien par défaut)")] IUser? user = null)
    {
        var target = user ?? Context.User;
        if (target.IsBot)
        {
            await RespondAsync(GardenText.BotGarden, ephemeral: true);
            return;
        }

        await DeferAsync();
        // One's own garden is started on first sight, as with /garden view; someone else's is only looked at.
        if (target.Id == Context.User.Id) await _garden.GetOrStartAsync(Context.Guild.Id, target.Id, DateTimeOffset.UtcNow);
        var stats = await _garden.StatsAsync(Context.Guild.Id, target.Id);
        if (stats is null)
        {
            await DeleteOriginalResponseAsync();
            await FollowupAsync(string.Format(GardenText.NoGarden, GardenText.Safe(BotResponses.DisplayNameFor(target))),
                ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        await Context.Interaction.FollowupCardAsync(GardenCards.BuildStats(stats, BotResponses.DisplayNameFor(target), 0, 0));
    }
}
