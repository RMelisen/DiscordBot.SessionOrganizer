using Discord;
using Discord.Interactions;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Interactions.Autocomplete;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Commands;

// /inventory — what a person holds: the pantry, the collectibles and the book, and the ways
// items change hands. Its own group rather than part of /plynling because items belong to the
// person, not to a Plynling — they survive its death and abandonment — and because /plynling
// was running out of Discord's 25 subcommands.
//
// Guild-only: every query is scoped to Context.Guild.Id.
[CommandContextType(InteractionContextType.Guild)]
[Group("inventory", "Tes objets : garde-manger, collection, échanges")]
public class InventoryModule : SyncsModuleBase
{
    private readonly InventoryService _inventory;
    private readonly TradeOffers _trades;
    private readonly CosmeticService _cosmetics;
    private readonly PlynlingService _plynlings;

    public InventoryModule(InventoryService inventory, TradeOffers trades, CosmeticService cosmetics, PlynlingService plynlings)
    {
        _inventory = inventory;
        _trades = trades;
        _cosmetics = cosmetics;
        _plynlings = plynlings;
    }

    // The cosmetics screen (CosmeticCards), opened on the shop: wardrobe, shop and recipes in one
    // place, with a try-on. /plynling wardrobe opens the same screen on the wardrobe.
    [SlashCommand("cosmetics", "Cosmétiques : essaie, achète, fabrique et habille ton Plynling")]
    public async Task CosmeticsAsync()
    {
        await DeferAsync(ephemeral: true);
        await SendCardAsync(await CosmeticCards.ScreenAsync(_plynlings, _cosmetics, Context.Guild.Id, Context.User.Id,
            new CosmeticView(CosmeticTab.Shop)), ephemeral: true);
    }

    // The shop card: foods, soap and medicine, bought by picking a line then a quantity
    // (ShopCards, ShopComponentHandler).
    [SlashCommand("shop", "La boutique : nourriture, savon et médicaments pour ton garde-manger (−10 % dès 5)")]
    public async Task ShopAsync()
    {
        await DeferAsync(ephemeral: true);
        await SendCardAsync(await ShopCards.ShopAsync(_inventory, Context.Guild.Id, Context.User.Id), ephemeral: true);
    }

    [SlashCommand("give", "Offrir un objet de ton inventaire à quelqu'un")]
    public async Task GiveAsync(
        [Summary("user", "À qui l'offrir")] IUser user,
        [Summary("item", "Quel objet")] [Autocomplete(typeof(InventoryItemAutocompleteHandler))] string item,
        [Summary("quantity", "Combien")] [MinValue(1)] [MaxValue(InputCaps.ItemQuantity)] int quantity = 1)
    {
        if (user.Id == Context.User.Id)
        {
            await RespondAsync(PlynlingText.GiveSelf, ephemeral: true);
            return;
        }
        if (user.IsBot)
        {
            await RespondAsync(PlynlingText.GiveBot, ephemeral: true);
            return;
        }

        var (outcome, completed) = await _inventory.GiveAsync(Context.Guild.Id, Context.User.Id, user.Id, item, quantity, DateTimeOffset.UtcNow);
        if (outcome != InventoryService.GiveOutcome.Given)
        {
            await RespondAsync(outcome == InventoryService.GiveOutcome.UnknownItem ? PlynlingText.UnknownItem : PlynlingText.NotEnoughItems,
                ephemeral: true);
            return;
        }

        var info = ItemCatalog.ByKey(item)!;
        var text = PlynlingText.Gave(Context.User.Id, user.Id, quantity, info);
        foreach (var set in completed) text += "\n" + PlynlingText.SetCompleted(user.Id, set);
        // Public, and it pings the recipient — users only, as every relay here.
        await RespondAsync(text, allowedMentions: new AllowedMentions(AllowedMentionTypes.Users));
    }

    [SlashCommand("trade", "Proposer un échange d'objets à quelqu'un (l'offre dure 1 h)")]
    public async Task TradeAsync(
        [Summary("user", "Avec qui échanger")] IUser user,
        [Summary("give", "Ce que tu donnes")] [Autocomplete(typeof(InventoryItemAutocompleteHandler))] string give,
        [Summary("want", "Ce que tu veux en échange")] [Autocomplete(typeof(TradeWantAutocompleteHandler))] string want,
        [Summary("give_quantity", "Combien tu en donnes")] [MinValue(1)] [MaxValue(InputCaps.ItemQuantity)] int giveQuantity = 1,
        [Summary("want_quantity", "Combien tu en veux")] [MinValue(1)] [MaxValue(InputCaps.ItemQuantity)] int wantQuantity = 1)
    {
        var g = Context.Guild.Id;
        var fromGive = 0;
        var toWant = 0;
        string? refusal =
            user.Id == Context.User.Id ? PlynlingText.TradeSelf
            : user.IsBot ? PlynlingText.GiveBot
            : ItemCatalog.ByKey(give) is null || ItemCatalog.ByKey(want) is null ? PlynlingText.UnknownItem
            : give == want ? PlynlingText.TradeSameItem
            : (fromGive = await _inventory.CountAsync(g, Context.User.Id, give)) < giveQuantity ? PlynlingText.NotEnoughItems
            : (toWant = await _inventory.CountAsync(g, user.Id, want)) < wantQuantity ? PlynlingText.TradeTheyLack(user.Id)
            : null;
        if (refusal is not null)
        {
            await RespondAsync(refusal, ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }

        // What each side already holds of both items, as of the offer — the recipient's « do I
        // need it, can I spare mine » at a glance.
        var holdings = PlynlingText.TradeHolding(ItemCatalog.ByKey(give)!, user.Id, await _inventory.CountAsync(g, user.Id, give), Context.User.Id, fromGive)
                       + "\n" + PlynlingText.TradeHolding(ItemCatalog.ByKey(want)!, user.Id, toWant, Context.User.Id, await _inventory.CountAsync(g, Context.User.Id, want));

        var offer = _trades.Open(g, Context.User.Id, user.Id, give, giveQuantity, want, wantQuantity,
            DateTimeOffset.UtcNow, Random.Shared);
        var (giveText, wantText) = InventoryCards.TradeSides(offer);
        var buttons = new ComponentBuilder()
            .WithButton("Accepter", $"plyn:tacc:{offer.Id}", ButtonStyle.Success, new Emoji("🤝"))
            .WithButton("Refuser", $"plyn:tdec:{offer.Id}", ButtonStyle.Danger)
            .Build();
        // Public, pinging only the person being asked.
        await RespondAsync(PlynlingText.TradeOffered(offer.FromId, offer.ToId, giveText, wantText, holdings, offer.ExpiresAt),
            components: buttons, allowedMentions: new AllowedMentions { UserIds = new List<ulong> { user.Id } });
    }

    [SlashCommand("sell", "Vendre des objets contre des cailloux")]
    public async Task SellAsync(
        [Summary("item", "Quel objet")] [Autocomplete(typeof(InventoryItemAutocompleteHandler))] string item,
        [Summary("quantity", "Combien")] [MinValue(1)] [MaxValue(InputCaps.ItemQuantity)] int quantity = 1)
    {
        var (outcome, earned, balance) = await _inventory.SellAsync(Context.Guild.Id, Context.User.Id, item, quantity);
        await RespondAsync(outcome switch
        {
            InventoryService.GiveOutcome.Given => PlynlingText.Sold(quantity, ItemCatalog.ByKey(item)!, earned, balance),
            InventoryService.GiveOutcome.UnknownItem => PlynlingText.UnknownItem,
            InventoryService.GiveOutcome.NotSellable => PlynlingText.NotSellable,
            _ => PlynlingText.NotEnoughItems,
        }, ephemeral: true);
    }

    [SlashCommand("view", "Ton inventaire : garde-manger, objets trouvés, cailloux")]
    public async Task InventoryAsync()
    {
        await DeferAsync(ephemeral: true);
        await SendCardAsync(await InventoryCards.PageAsync(_inventory, Context.Guild.Id, Context.User.Id), ephemeral: true);
    }

    [SlashCommand("collection", "Le carnet de collection : ce que tu as trouvé et ce qui manque (le tien par défaut)")]
    public async Task CollectionAsync([Summary("user", "De qui (par défaut : toi)")] IUser? user = null)
    {
        await DeferAsync();
        await SendCardAsync(await InventoryCards.BookAsync(_inventory, Context.Guild.Id, (user ?? Context.User).Id));
    }
}
