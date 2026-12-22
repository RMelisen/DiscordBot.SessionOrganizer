using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>What every autocomplete shares: the text typed so far, and Discord's limits on what it's offered.</summary>
public static class Suggestions
{
    // Discord rejects a longer list, and a longer label or value.
    private const int Max = 25;
    public const int MaxLength = 100;

    public static AutocompletionResult None => AutocompletionResult.FromSuccess();

    public static string Typed(IAutocompleteInteraction interaction) => interaction.Data.Current.Value?.ToString() ?? "";

    /// <summary>Whether something is worth suggesting: nothing typed yet, or the text is in one of its names.</summary>
    public static bool Fits(string typed, params string[] names) =>
        typed.Length == 0 || names.Any(n => n.Contains(typed, StringComparison.OrdinalIgnoreCase));

    /// <summary>The first 25, long labels cut.</summary>
    public static AutocompletionResult Of(IEnumerable<(string Label, object Value)> choices) =>
        AutocompletionResult.FromSuccess(choices.Take(Max)
            .Select(c => new AutocompleteResult(FrenchText.Clip(c.Label, MaxLength), c.Value)).ToList());
}
