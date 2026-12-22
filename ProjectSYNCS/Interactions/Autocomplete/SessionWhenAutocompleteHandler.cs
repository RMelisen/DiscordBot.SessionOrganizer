using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// Shows what a typed « quand » reads as, before it's sent: « samedi 21h » → « sam. 1 nov. à 21:00 ».
/// The value stays what was typed, so the command parses it again; the preview is only a promise
/// that it will read the same.
/// </summary>
public sealed class SessionWhenAutocompleteHandler : AutocompleteHandler
{
    public override Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context,
        IAutocompleteInteraction interaction,
        IParameterInfo parameter,
        IServiceProvider services)
    {
        var typed = Suggestions.Typed(interaction).Trim();
        if (typed.Length == 0)
            return Task.FromResult(Suggestions.Of([($"ex. {FrenchDate.Examples}", "ce soir")]));

        var label = SessionTime.Parse(typed, DateTimeOffset.UtcNow) is { } at
            ? $"{SessionTime.Preview(at)} — « {typed} »"
            : $"Date non reconnue ou passée — « {typed} »";
        // A choice's value has the label's limit, and is cut bare: the command parses it.
        var value = typed.Length <= Suggestions.MaxLength ? typed : typed[..Suggestions.MaxLength];
        return Task.FromResult(Suggestions.Of([(label, value)]));
    }
}
