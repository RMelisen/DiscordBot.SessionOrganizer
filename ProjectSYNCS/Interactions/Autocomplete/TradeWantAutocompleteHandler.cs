using Discord;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Autocomplete;

/// <summary>
/// <c>/inventory trade</c>'s <c>want</c>: what the chosen person holds, once the <c>user</c>
/// option is filled in — asking for something they do not have would only be refused. Before
/// that, the whole catalog. Each line also says how many the person typing already has, so they
/// can tell what they actually need.
/// </summary>
public sealed class TradeWantAutocompleteHandler : AutocompleteHandler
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
        var mine = (await inventory.GetAllAsync(context.Guild.Id, context.User.Id)).ToDictionary(i => i.Key, i => i.Quantity);
        string Mine(ItemInfo i) => $" · tu en as {ItemCatalog.CountLabel(i, mine.GetValueOrDefault(i.Key))}";

        var userOption = interaction.Data.Options.FirstOrDefault(o => o.Name == "user")?.Value?.ToString();
        if (!ulong.TryParse(userOption, out var userId))
            return Suggestions.Of(TradeAutocomplete.InOrder(ItemCatalog.All.Where(i => Suggestions.Fits(typed, i.Name)), i => i)
                .Select(i => ($"{ItemCatalog.TextEmoji(i)}{ItemCatalog.ClearName(i)}{Mine(i)}", (object)i.Key)));

        return Suggestions.Of(TradeAutocomplete.Holdings(await inventory.GetAllAsync(context.Guild.Id, userId), typed)
            .Select(x => ($"{ItemCatalog.HeldLine(x.Info, x.Quantity)}{Mine(x.Info)}", (object)x.Info.Key)));
    }
}

// What the two trade autocompletes share.
internal static class TradeAutocomplete
{
    private const int MaxName = 20;

    // What someone holds, narrowed to what was typed.
    public static IEnumerable<(ItemInfo Info, int Quantity)> Holdings(IEnumerable<InventoryItem> held, string typed) =>
        InOrder(held.Where(r => r.Quantity > 0)
            .Select(r => (Info: ItemCatalog.ByKey(r.Key)!, r.Quantity))
            .Where(x => x.Info is not null && Suggestions.Fits(typed, x.Info.Name)), x => x.Info);

    public static IEnumerable<T> InOrder<T>(IEnumerable<T> items, Func<T, ItemInfo> info) =>
        items.OrderBy(i => info(i).Kind).ThenBy(i => info(i).Name, StringComparer.Create(AppCulture.Fr, true));

    // The other side's name, short enough to leave room for the item; « l'autre » when they
    // aren't in the member cache.
    public static async Task<string> NameAsync(IGuild guild, ulong userId)
    {
        var user = await guild.GetUserAsync(userId, CacheMode.CacheOnly);
        return user is null ? "l'autre" : FrenchText.Clip(BotResponses.DisplayNameFor(user), MaxName);
    }
}
