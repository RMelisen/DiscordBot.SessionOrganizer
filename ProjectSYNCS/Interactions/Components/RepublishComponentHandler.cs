using Discord;
using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// The « Republier … dans ce salon » menu under /schedule list, /when list, /vote list and /giveaway list
// (RepublishMenu): the card picked comes back down, in this channel. Whoever may see the list may use it.
[CommandContextType(InteractionContextType.Guild)]
public class RepublishComponentHandler : SyncsModuleBase
{
    private readonly PostedCards _cards;

    public RepublishComponentHandler(PostedCards cards)
    {
        _cards = cards;
    }

    [ComponentInteraction("card:republish:*")]
    public async Task OnRepublishAsync(string kindText, string[] values)
    {
        if (!Enum.TryParse<CardKind>(kindText, out var kind)) return;
        if (await IdsOrRefuseAsync("Carte invalide.", values[0]) is not [var id]) return;

        await DeferAsync(ephemeral: true);
        var (missing, over, done) = Words(kind, id);
        await FollowupAsync(await _cards.RepostAsync(Context.Guild, Context.Channel, new CardRef(kind, id)) switch
        {
            RepostResult.NotFound => missing,
            RepostResult.Closed => over,
            _ => done,
        }, ephemeral: true);
    }

    private static (string Missing, string Over, string Done) Words(CardKind kind, int id) => kind switch
    {
        CardKind.Session => ("Session introuvable.", "Cette session est annulée.", $"Session **#{id}** republiée ici."),
        CardKind.Giveaway => ("Tirage introuvable.", "Ce tirage est terminé.", $"Tirage **#{id}** republié ici."),
        _ => ("Sondage introuvable.", "Ce sondage est clôturé.", $"Sondage **#{id}** republié ici."),
    };
}
