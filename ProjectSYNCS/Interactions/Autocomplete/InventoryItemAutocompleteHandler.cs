using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// Suggests the items the person typing actually holds — for <c>/inventory give</c>, trade and
/// sell. The value sent back is the item's stable catalog key, the display its emoji, name and
/// count, so nothing ever has to parse a name back into an item. In <c>/inventory trade</c>'s
/// <c>give</c>, once the <c>user</c> option is filled in, each line also says how many that person
/// already has — whether they need it is the whole question of an offer.
/// </summary>
/// <remarks>
/// A suggestion is only a convenience: the command still re-checks the key and the count,
/// since anyone can type a value the list never offered.
/// </remarks>
public sealed class InventoryItemAutocompleteHandler : AutocompleteHandler
{
    public override async Task<AutocompletionResult> GenerateSuggestionsAsync(
        IInteractionContext context,
        IAutocompleteInteraction interaction,
        IParameterInfo parameter,
        IServiceProvider services)
    {
        if (context.Guild is null) return Suggestions.None;

        var typed = Suggestions.Typed(interaction);
        await using var scope = services.CreateAsyncScope();
        var inventory = scope.ServiceProvider.GetRequiredService<InventoryService>();
        var held = await inventory.GetAllAsync(context.Guild.Id, context.User.Id);

        // The other side of a trade, when there is one yet.
        Dictionary<string, int>? theirs = null;
        var otherName = "";
        if (interaction.Data.Current.Name == "give"
            && ulong.TryParse(interaction.Data.Options.FirstOrDefault(o => o.Name == "user")?.Value?.ToString(), out var otherId)
            && otherId != context.User.Id)
        {
            theirs = (await inventory.GetAllAsync(context.Guild.Id, otherId)).ToDictionary(i => i.Key, i => i.Quantity);
            otherName = await TradeAutocomplete.NameAsync(context.Guild, otherId);
        }

        return Suggestions.Of(TradeAutocomplete.Holdings(held, typed)
            .Select(x =>
            {
                var line = ItemCatalog.HeldLine(x.Info, x.Quantity);
                if (theirs is not null) line += $" · {otherName} en a {ItemCatalog.CountLabel(x.Info, theirs.GetValueOrDefault(x.Info.Key))}";
                return (line, (object)x.Info.Key);
            }));
    }
}
