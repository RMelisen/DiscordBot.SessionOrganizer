using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// Suggests the servers she is on, for a plain string option (<c>/debug silence server:</c>).
/// A string rather than a native option for the same reason as <see cref="ChannelAutocompleteHandler"/>:
/// it has to work from a DM. The value is the server's id; the label its name.
/// </summary>
public sealed class GuildAutocompleteHandler : AutocompleteHandler
{
    public override Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context,
        IAutocompleteInteraction interaction,
        IParameterInfo parameter,
        IServiceProvider services)
    {
        // Owner-only, like the command it serves: nobody else is shown the server list.
        if (context.User.Id != AvailabilityService.OwnerId)
            return Task.FromResult(Suggestions.None);

        var typed = Suggestions.Typed(interaction);
        return Task.FromResult(Suggestions.Of(((DiscordSocketClient)context.Client).Guilds
            .Where(g => Suggestions.Fits(typed, g.Name))
            .OrderBy(g => g.Name)
            .Select(g => (g.Name, (object)g.Id.ToString()))));
    }
}
