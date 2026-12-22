using Discord;
using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// « 📜 Personnalité » on the Plynling card: its traits and stats, answered privately to whoever
// pressed — with the RPG's point buttons when its owner pressed and points wait, so a dismissed drill
// answer never strands them.
public class PlynlingPersonalityHandler : SyncsModuleBase
{
    private readonly PlynlingService _plynlings;

    public PlynlingPersonalityHandler(PlynlingService plynlings) => _plynlings = plynlings;

    [ComponentInteraction("plyn:traits:*", ignoreGroupNames: true)]
    public async Task OnTraitsAsync(string idStr)
    {
        // It reads before anything can be shown: defer first (the Pi can outrun Discord's 3 s).
        await DeferAsync(ephemeral: true);
        var now = DateTimeOffset.UtcNow;
        if (await _plynlings.FindAsync(idStr, now) is not { } plynling)
        {
            await FollowupAsync(PlynlingText.Unknown, ephemeral: true);
            return;
        }
        var traits = await _plynlings.GetTraitsAsync(plynling);
        await FollowupAsync(embed: PlynlingPersonality.DetailEmbed(plynling, traits, now, await _plynlings.GetStoryRecordAsync(plynling)),
            components: PlynlingTrainCards.OwnerPointButtons(plynling, Context.User.Id, now), ephemeral: true,
            allowedMentions: AllowedMentions.None);
    }
}
