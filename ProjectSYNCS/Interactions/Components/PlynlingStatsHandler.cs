using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /plynling stats' tabs (PlynlingStatsCards): anyone may switch, the card is public like the graveyard's pager.
// Each click defers (a sheet reads a lot), re-reads, and redraws the message in place through CardSend.
public class PlynlingStatsHandler : SyncsModuleBase
{
    private readonly PlynlingService _plynlings;

    public PlynlingStatsHandler(PlynlingService plynlings) => _plynlings = plynlings;

    [ComponentInteraction("plst:tab:*:*", ignoreGroupNames: true)]
    public async Task OnTabAsync(string idStr, string tabStr)
    {
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        await (await _plynlings.FindAsync(idStr, now) is { } plynling
            ? ShowCardAsync(await PlynlingStatsCards.BuildAsync(_plynlings, plynling, Tab(tabStr), now))
            : RefuseAsync(PlynlingText.StatsGone));
    }

    [ComponentInteraction("plst:duel:*:*:*", ignoreGroupNames: true)]
    public async Task OnDuelAsync(string aStr, string bStr, string tabStr)
    {
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        await (await _plynlings.FindAsync(aStr, now) is { } a && await _plynlings.FindAsync(bStr, now) is { } b
            ? ShowCardAsync(await PlynlingStatsCards.BuildDuelAsync(_plynlings, a, b, Tab(tabStr), now))
            : RefuseAsync(PlynlingText.StatsGone));
    }

    private static StatsTab Tab(string s) =>
        int.TryParse(s, out var t) && Enum.IsDefined(typeof(StatsTab), t) ? (StatsTab)t : StatsTab.Life;
}
