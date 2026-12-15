using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// The garden card's controls (GardenCards lists the ids). Every handler defers first (the Pi's
// database can outrun 3 s), then re-checks who clicked: the verbs that carry the owner's id answer
// anyone else with a private refusal before touching anything, the ones that carry a plot id let the
// service check the plot is the clicker's (NotOwner), and « coup de main » is anyone but the owner.
// « Ouvrir » is anyone's: on a message they opened it turns the card into the plot's card in place;
// on someone else's (an owner's posted card) it answers with the plot's card privately, so a neighbour
// can help without taking over the card. The owner-id verbs start the garden first, so buying never
// skips the free Potager; the plot verbs don't need to. A refusal is a private follow-up; a harvest,
// a purchase, a help or a level-up puts one short public line of hers above the card.
public class GardenComponentHandler : InteractionModuleBase<SocketInteractionContext>
{
    private readonly GardenService _garden;
    private readonly BadgeAwarder _badges;
    private readonly ResponsePicker _picker;

    public GardenComponentHandler(GardenService garden, BadgeAwarder badges, ResponsePicker picker)
    {
        _garden = garden;
        _badges = badges;
        _picker = picker;
    }

    // ---- Opening a plot --------------------------------------------------------------------------

    // « Ouvrir » on the overview, and « Non » under the enlarge step.
    [ComponentInteraction("gdn:plot:*:*", ignoreGroupNames: true)]
    public async Task OnOpenPlotAsync(string ownerStr, string plotStr)
    {
        if (!ulong.TryParse(ownerStr, out var ownerId) || !int.TryParse(plotStr, out var plotId)) return;
        var inPlace = OpenerId() == Context.User.Id;
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var view = await _garden.PeekAsync(Context.Guild.Id, ownerId, now);
        if (view is null)
        {
            await FollowupAsync(string.Format(GardenText.NoGarden, GardenText.Safe(NameOf(ownerId))), ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        var plot = view.Plots.FirstOrDefault(p => p.Id == plotId);
        if (plot is null)
        {
            await FollowupAsync(GardenText.Refusal(GardenOutcome.UnknownPlot), ephemeral: true, allowedMentions: AllowedMentions.None);
            if (inPlace) await Redraw(view, 0, now, null);
            return;
        }
        var card = GardenCards.BuildPlot(view, plot, Context.User.Id, NameOf(ownerId), now);
        if (inPlace) await Context.Interaction.ModifyCardAsync(card);
        else await Context.Interaction.FollowupCardAsync(card, ephemeral: true);
    }

    // ---- The owner's plots -----------------------------------------------------------------------

    // Sowing ends what there was to do on the plot: back to the overview, on the plot's page.
    // The menu priced the seeds for the plot's size, which the id carries: enlarged since, it is Stale.
    [ComponentInteraction("gdn:seed:*:*", ignoreGroupNames: true)]
    public Task OnSeedAsync(string plotStr, string sizeStr, string[] selected) =>
        int.TryParse(sizeStr, out var size) ? SowAsync(plotStr, size, selected) : Task.CompletedTask;

    // A sow menu drawn before 9.4.0 showed no seed price: always Stale, nothing charged.
    [ComponentInteraction("gdn:sow:*", ignoreGroupNames: true)]
    public Task OnSowAsync(string plotStr, string[] selected) => SowAsync(plotStr, -1, selected);

    private async Task SowAsync(string plotStr, int size, string[] selected)
    {
        if (!int.TryParse(plotStr, out var plotId) || selected.Length == 0) return;
        var (result, now) = await RunAsync((g, now) => g.SowAsync(Context.Guild.Id, Context.User.Id, plotId, selected[0], now, size), start: false);
        await ShowAsync(result, now, result.View is { } v ? GardenCards.PageOf(v, plotId) : 0, null);
    }

    // A harvest stays on the plot's card, now idle, so it can be sown again at once.
    [ComponentInteraction("gdn:harv:*", ignoreGroupNames: true)]
    public async Task OnHarvestAsync(string plotStr)
    {
        if (!int.TryParse(plotStr, out var plotId)) return;
        var (result, now) = await RunAsync((g, now) => g.HarvestAsync(Context.Guild.Id, Context.User.Id, plotId, now), start: false);
        await ShowAsync(result, now, result.View is { } v ? GardenCards.PageOf(v, plotId) : 0, HarvestNotice(result), plotId);
    }

    [ComponentInteraction("gdn:harvall:*:*", ignoreGroupNames: true)]
    public async Task OnHarvestAllAsync(string ownerStr, string pageStr)
    {
        if (!await OwnerOnlyAsync(ownerStr)) return;
        var (result, now) = await RunAsync((g, now) => g.HarvestAllAsync(Context.Guild.Id, Context.User.Id, now));
        await ShowAsync(result, now, int.TryParse(pageStr, out var page) ? page : 0, HarvestNotice(result));
    }

    // ---- Buying and enlarging --------------------------------------------------------------------

    // « Acheter une parcelle »: the card gives way to the choice of terrain, with the price.
    [ComponentInteraction("gdn:buy:*", ignoreGroupNames: true)]
    public async Task OnBuyAsync(string ownerStr)
    {
        if (!await OwnerOnlyAsync(ownerStr)) return;
        await DeferAsync();
        var view = await _garden.GetOrStartAsync(Context.Guild.Id, Context.User.Id, DateTimeOffset.UtcNow);
        await Context.Interaction.ModifyCardAsync(GardenCards.BuildBuy(Context.User.Id, GardenRules.LevelFor(view.Profile.Xp), view.Plots.Count));
    }

    // Picking the terrain buys it: the step already showed the price, which the id carries (9.1.0), so a
    // step drawn before a price change is Stale rather than charging what it never showed.
    [ComponentInteraction("gdn:pick:*:*:*", ignoreGroupNames: true)]
    public async Task OnPickAsync(string ownerStr, string ownedStr, string priceStr, string[] selected)
    {
        if (!long.TryParse(priceStr, out var price)) return;
        await BuyAsync(ownerStr, ownedStr, price, selected);
    }

    // A buy step drawn before 9.1.0 (no price in its id) showed the old flat price: always Stale.
    [ComponentInteraction("gdn:type:*:*", ignoreGroupNames: true)]
    public Task OnTypeAsync(string ownerStr, string ownedStr, string[] selected) => BuyAsync(ownerStr, ownedStr, -1, selected);

    private async Task BuyAsync(string ownerStr, string ownedStr, long price, string[] selected)
    {
        if (!await OwnerOnlyAsync(ownerStr) || selected.Length == 0 || !int.TryParse(ownedStr, out var owned)) return;
        var (result, now) = await RunAsync((g, now) => g.BuyAsync(Context.Guild.Id, Context.User.Id, selected[0], owned, now, price));
        var type = GardenCatalog.Type(selected[0]);
        var notice = result.Outcome == GardenOutcome.Done && type is not null
            ? Line(GardenText.BoughtLines, $"{type.Emoji} {type.Name}") : null;
        // The new plot is the last one: show the page it is on.
        await ShowAsync(result, now, result.View is { } v ? GardenCards.Pages(v.Plots.Count) - 1 : 0, notice);
    }

    // « Agrandir » on a plot's card opens the confirmation with the next size's price.
    [ComponentInteraction("gdn:grow:*:*", ignoreGroupNames: true)]
    public async Task OnGrowAsync(string ownerStr, string plotStr)
    {
        if (!await OwnerOnlyAsync(ownerStr) || !int.TryParse(plotStr, out var plotId)) return;
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var view = await _garden.GetOrStartAsync(Context.Guild.Id, Context.User.Id, now);
        var plot = view.Plots.FirstOrDefault(p => p.Id == plotId);
        if (plot is null || GardenCatalog.Type(plot.TypeKey) is not { } type || plot.Size >= type.MaxSize)
        {
            await FollowupAsync(GardenText.Refusal(plot is null ? GardenOutcome.UnknownPlot : GardenOutcome.MaxSize), ephemeral: true, allowedMentions: AllowedMentions.None);
            await Redraw(view, plot is null ? 0 : GardenCards.PageOf(view, plotId), now, null, plot?.Id);
            return;
        }
        await Context.Interaction.ModifyCardAsync(GardenCards.BuildGrow(Context.User.Id, plot));
    }

    // The id carries the size the step priced: a repeated click or a second open step is Stale, not charged.
    [ComponentInteraction("gdn:growok:*:*", ignoreGroupNames: true)]
    public async Task OnGrowConfirmedAsync(string plotStr, string sizeStr)
    {
        if (!int.TryParse(plotStr, out var plotId) || !int.TryParse(sizeStr, out var toSize)) return;
        var (result, now) = await RunAsync((g, now) => g.EnlargeAsync(Context.Guild.Id, Context.User.Id, plotId, toSize, now), start: false);
        await ShowAsync(result, now, result.View is { } v ? GardenCards.PageOf(v, plotId) : 0,
            result.Outcome == GardenOutcome.Done ? Line(GardenText.EnlargedLines) : null, plotId);
    }

    // ---- A neighbour's hand ----------------------------------------------------------------------

    [ComponentInteraction("gdn:help:*:*", ignoreGroupNames: true)]
    public async Task OnHelpAsync(string ownerStr, string plotStr)
    {
        if (!ulong.TryParse(ownerStr, out var ownerId) || !int.TryParse(plotStr, out var plotId)) return;
        if (ownerId == Context.User.Id)
        {
            await RespondAsync(GardenText.Refusal(GardenOutcome.OwnGarden), ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }

        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var owner = Context.Guild.GetUser(ownerId);
        var result = await _garden.HelpAsync(Context.Guild.Id, Context.User.Id, ownerId, plotId, Context.User.IsBot, owner?.IsBot ?? false, now);

        string? notice = null;
        if (result.Outcome == GardenOutcome.Done)
        {
            _badges.Increment(Context.Guild.Id, Context.User.Id, MemberBadges.Keys.Voisin);   // after the save
            var crop = result.View?.Plots.FirstOrDefault(p => p.Id == plotId)?.CropKey is { } key ? GardenCatalog.Product(key) : null;
            notice = Line(GardenText.HelpedLines, GardenText.Safe(NameOf(Context.User.Id)), GardenText.Safe(NameOf(ownerId)),
                crop is null ? "la culture" : GardenText.ProductLabel(crop));
            if (result.NewLevel > 0) notice += "\n" + LevelUpNotice(Context.User.Id, result.NewLevel);
        }
        else
            await FollowupAsync(GardenText.Refusal(result.Outcome), ephemeral: true, allowedMentions: AllowedMentions.None);

        if (result.View is { } view) await Redraw(view, GardenCards.PageOf(view, plotId), now, notice, plotId);
    }

    // ---- Stats -----------------------------------------------------------------------------------

    // « Statistiques » on the overview and the stats card's tabs (gdn:stats), its pagers (gdn:statpg): one
    // verb per row, one handler. Like « Ouvrir »: on a message the clicker opened it redraws in place; on
    // anyone else's it answers privately, so nobody takes over a posted card.
    // The last number is the overview page « Statistiques » was clicked on, where « Retour » lands.
    [ComponentInteraction("gdn:stats:*:*:*:*", ignoreGroupNames: true)]
    public Task OnStatsAsync(string ownerStr, string tabStr, string pageStr, string backStr) => ShowStatsAsync(ownerStr, tabStr, pageStr, backStr);

    [ComponentInteraction("gdn:statpg:*:*:*:*", ignoreGroupNames: true)]
    public Task OnStatsPageAsync(string ownerStr, string tabStr, string pageStr, string backStr) => ShowStatsAsync(ownerStr, tabStr, pageStr, backStr);

    private async Task ShowStatsAsync(string ownerStr, string tabStr, string pageStr, string backStr)
    {
        if (!ulong.TryParse(ownerStr, out var ownerId) || !int.TryParse(tabStr, out var tab) || !int.TryParse(pageStr, out var page)
            || !int.TryParse(backStr, out var back)) return;
        var inPlace = OpenerId() == Context.User.Id;
        await DeferAsync();
        var stats = await _garden.StatsAsync(Context.Guild.Id, ownerId);
        if (stats is null)
        {
            await FollowupAsync(string.Format(GardenText.NoGarden, GardenText.Safe(NameOf(ownerId))), ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        var card = GardenCards.BuildStats(stats, NameOf(ownerId), tab, page, back);
        if (inPlace) await Context.Interaction.ModifyCardAsync(card);
        else await Context.Interaction.FollowupCardAsync(card, ephemeral: true);
    }

    // ---- Paging, and the way back from a plot or a step ------------------------------------------

    [ComponentInteraction("gdn:page:*:*", ignoreGroupNames: true)]
    public async Task OnPageAsync(string ownerStr, string pageStr)
    {
        if (!ulong.TryParse(ownerStr, out var ownerId) || !int.TryParse(pageStr, out var page)) return;
        // Only whoever opened the message turns its pages (a visitor pages their own visitor card; « Retour »
        // closes their own plot card or step): anyone else is turned away before the database.
        if (OpenerId() != Context.User.Id)
        {
            await RespondAsync(GardenText.NotYourCard, ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var view = await _garden.PeekAsync(Context.Guild.Id, ownerId, now);
        if (view is null)
        {
            await FollowupAsync(string.Format(GardenText.NoGarden, GardenText.Safe(NameOf(ownerId))), ephemeral: true, allowedMentions: AllowedMentions.None);
            return;
        }
        await Redraw(view, page, now, null);
    }

    // ---- Shared ----------------------------------------------------------------------------------

    // Defers, starts the clicker's garden (unless `start` is false), then runs the action. The plot verbs
    // don't start it: a plot exists only in a started garden, and a passer-by clicking the owner's
    // posted card must get the private NotOwner, not a garden of their own as a side effect.
    private async Task<(GardenResult Result, DateTimeOffset Now)> RunAsync(Func<GardenService, DateTimeOffset, Task<GardenResult>> act, bool start = true)
    {
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        if (start) await _garden.GetOrStartAsync(Context.Guild.Id, Context.User.Id, now);
        return (await act(_garden, now), now);
    }

    // The verbs that carry the owner's id: anyone else is turned away before the database is touched.
    private async Task<bool> OwnerOnlyAsync(string ownerStr)
    {
        if (ulong.TryParse(ownerStr, out var ownerId) && ownerId == Context.User.Id) return true;
        await RespondAsync(GardenText.OwnerOnly, ephemeral: true, allowedMentions: AllowedMentions.None);
        return false;
    }

    // A refusal is private and redraws the garden as it is now (unless it is not the clicker's: nothing
    // to show); an accepted action redraws it with its public line. With `plotId`, the plot's card is
    // redrawn (if the plot still exists), else the overview on `page`.
    private async Task ShowAsync(GardenResult result, DateTimeOffset now, int page, string? notice, int? plotId = null)
    {
        if (result.Outcome != GardenOutcome.Done)
        {
            await FollowupAsync(GardenText.Refusal(result.Outcome), ephemeral: true, allowedMentions: AllowedMentions.None);
            if (result.Outcome == GardenOutcome.NotOwner) return;
        }
        else if (result.NewLevel > 0)
            notice = (notice is null ? "" : notice + "\n") + LevelUpNotice(Context.User.Id, result.NewLevel);
        if (result.View is { } view) await Redraw(view, page, now, notice, plotId);
    }

    // The garden is shown to whoever opened the message: the owner's card for them, a visitor's for anyone
    // else. A message's opener is in its interaction metadata; without it, the clicker.
    private async Task Redraw(GardenView view, int page, DateTimeOffset now, string? notice, int? plotId = null)
    {
        var ownerId = view.Profile.UserId;
        var plot = plotId is { } id ? view.Plots.FirstOrDefault(p => p.Id == id) : null;
        await Context.Interaction.ModifyCardAsync(plot is null
            ? GardenCards.Build(view, OpenerId(), NameOf(ownerId), page, now, notice)
            : GardenCards.BuildPlot(view, plot, OpenerId(), NameOf(ownerId), now, notice));
    }

    private ulong OpenerId() =>
        (Context.Interaction as SocketMessageComponent)?.Message?.InteractionMetadata?.User?.Id ?? Context.User.Id;

    // « 🥕 16 kg de carottes » on the card, as a line of hers; null when nothing came in.
    private string? HarvestNotice(GardenResult result) =>
        result.Outcome == GardenOutcome.Done && result.Harvested.Count > 0
            ? Line(GardenText.HarvestLines, GardenText.Harvested(result.Harvested))
            : null;

    // The level only: what it opens is not announced (the owner's call).
    private string LevelUpNotice(ulong userId, int level) =>
        Line(GardenText.LevelUpLines, GardenText.Safe(NameOf(userId)), level);

    // The template first, then the format: a stray brace in a name must not reach the template.
    private string Line(string[] pool, params object[] args) => string.Format(_picker.Pick(pool), args);

    private string NameOf(ulong userId) =>
        Context.Guild.GetUser(userId) is { } user ? BotResponses.DisplayNameFor(user) : "Un voisin";
}
