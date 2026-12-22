using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// Suggests QuizBank keys for <c>/debug quiz</c>, matched on the key or the question.
/// Owner-only like the command: everyone else gets nothing, since the labels give the
/// questions away (the answers are a click further, but still).
/// </summary>
public sealed class QuizKeyAutocompleteHandler : AutocompleteHandler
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
        return Task.FromResult(Suggestions.Of(QuizBank.All
            .Where(q => Suggestions.Fits(typed, q.Key, q.Prompt))
            .Select(q => ($"{q.Key} — {(q.IsChoice ? "QCM" : "libre")} — {q.Prompt}", (object)q.Key))));
    }
}
