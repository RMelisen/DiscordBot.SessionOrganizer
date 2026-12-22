using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// Suggests the sticker strips for <c>/debug sticker</c> (<see cref="Sticker.AllStrips"/>, the
/// glitch included), matched on the stem. Owner-only like the command. There are more strips than
/// Discord's 25 suggestions: the empty list shows the first 25, typing narrows it.
/// </summary>
public sealed class StickerMoodAutocompleteHandler : AutocompleteHandler
{
    public override Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context,
        IAutocompleteInteraction interaction,
        IParameterInfo parameter,
        IServiceProvider services)
    {
        if (context.User.Id != AvailabilityService.OwnerId)
            return Task.FromResult(Suggestions.None);

        var typed = Suggestions.Typed(interaction);
        return Task.FromResult(Suggestions.Of(Sticker.AllStrips
            .Where(m => Suggestions.Fits(typed, m))
            .Select(m => (m, (object)m))));
    }
}
