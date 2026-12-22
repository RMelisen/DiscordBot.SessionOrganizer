using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /ship: how well two things go together, out of 100. Hashed from both sides (Helpers/Personality/
// Shipping), so the same pair always gets the same score, in either order; a few pairs get fixed
// verdicts. Like /rate, no [CommandContextType]: nothing here needs Context.Guild, so it works in a
// DM too (names then come from the global profile).
public class ShipModule : SyncsModuleBase
{
    private readonly ResponsePicker _picker;

    private readonly BadgeAwarder _badges;

    public ShipModule(ResponsePicker picker, BadgeAwarder badges)
    {
        _picker = picker;
        _badges = badges;
    }

    [SlashCommand("ship", "Je calcule si deux choses (ou deux personnes) vont bien ensemble")]
    public Task ShipAsync(
        [Summary("a", "Le premier : quelqu'un, un jeu, un plat… ou « @random »")]
        [MaxLength(InputCaps.Ship)]
        string a,
        [Summary("b", "Le second (vide ou « @random » : quelqu'un du serveur au hasard)")]
        [MaxLength(InputCaps.Ship)]
        string? b = null)
    {
        // No second side means « at random », unless the first holds a couple she knows whole.
        if (string.IsNullOrWhiteSpace(b)
            && Shipping.SplitCouple(a, Context.User.Id, Context.Client.CurrentUser.Id, AvailabilityService.OwnerId, BotResponses.TataId) is { } couple)
            (a, b) = couple;
        b = string.IsNullOrWhiteSpace(b) ? "@random" : b;
        if (!Verdicts.DrawSides(ref a, ref b, Context.User.Id, Context.Guild?.Users))
            return RespondAsync(Context.Guild is null
                ? "Le « @random », c'est sur un serveur. Ici, il y a que toi et moi, et c'est 0 %."
                : "J'ai cherché quelqu'un à tirer au sort. Il y a personne d'autre ici.", ephemeral: true);

        // After the draws, with the sides as shipped; a DM is guild 0 and earns nothing.
        if (Shipping.IsSelfWithHer(a, b, Context.User.Id, Context.Client.CurrentUser.Id, AvailabilityService.OwnerId, BotResponses.TataId))
            _badges.Award(Context.Guild?.Id ?? 0, Context.User.Id, MemberBadges.Keys.Heart);

        var content = Verdicts.Ship(a, b, Context.User.Id, Context.Client.CurrentUser.Id, _picker,
            side => Verdicts.NameOf(side, Context.Guild, Context.Client));
        return RespondAsync(content, allowedMentions: AllowedMentions.None);
    }
}
