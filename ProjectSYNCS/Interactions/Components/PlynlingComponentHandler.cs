using Discord.Interactions;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// The Plynling card's care buttons, and the pages of /plynling journal, relations, graveyard and list. All of it
// reads the database before it can show anything, so every click defers first: the message is then redrawn in
// place, or left untouched and the refusal sent privately to whoever pressed.
public class PlynlingComponentHandler : SyncsModuleBase
{
    private readonly PlynlingCareService _care;
    private readonly PlynlingService _plynlings;

    public PlynlingComponentHandler(PlynlingCareService care, PlynlingService plynlings)
    {
        _care = care;
        _plynlings = plynlings;
    }

    [ComponentInteraction("plyn:pet:*", ignoreGroupNames: true)]
    public Task OnPetAsync(string id) => CareAsync(id, (plynling, now) => _care.PetAsync(plynling, Context.User.Id, now));

    [ComponentInteraction("plyn:bath:*", ignoreGroupNames: true)]
    public Task OnBathAsync(string id) => CareAsync(id, (plynling, now) => _care.BathAsync(plynling, Context.User.Id, now, soapOffered: false));

    // « Laver » while the free bath waits: the card said it uses a soap (see BuildCard).
    [ComponentInteraction("plyn:soap:*", ignoreGroupNames: true)]
    public Task OnSoapAsync(string id) => CareAsync(id, (plynling, now) => _care.BathAsync(plynling, Context.User.Id, now, soapOffered: true));

    [ComponentInteraction("plyn:heal:*", ignoreGroupNames: true)]
    public Task OnHealAsync(string id) => CareAsync(id, (plynling, now) => _care.MedicateAsync(plynling, Context.User.Id, now));

    [ComponentInteraction("plyn:feed:*", ignoreGroupNames: true)]
    public Task OnFeedAsync(string id, string[] selected) =>
        Enum.TryParse<PlynlingFood>(selected.FirstOrDefault(), out var food)
            ? CareAsync(id, (plynling, now) => _care.FeedAsync(plynling, Context.User.Id, food, now))
            : RefuseAsync(PlynlingText.Unknown);

    // A success rewrites the card with her line on it, rather than posting a second message.
    private async Task CareAsync(string idStr, Func<int, DateTimeOffset, Task<CareReply>> care)
    {
        if (await IdsOrRefuseAsync(PlynlingText.Unknown, idStr) is not [var id]) return;
        await DeferAsync();
        var reply = await care(id, DateTimeOffset.UtcNow);
        await (reply.Card is { } card ? ShowCardAsync(card) : RefuseAsync(reply.Refusal ?? PlynlingText.Unknown));
    }

    // ---- /plynling journal's pages: four verbs, one redraw, re-read on every click.
    [ComponentInteraction("plyn:jfirst:*:*", ignoreGroupNames: true)]
    public Task OnJournalFirstAsync(string id, string page) => ShowJournalAsync(id, page);

    [ComponentInteraction("plyn:jprev:*:*", ignoreGroupNames: true)]
    public Task OnJournalPrevAsync(string id, string page) => ShowJournalAsync(id, page);

    [ComponentInteraction("plyn:jnext:*:*", ignoreGroupNames: true)]
    public Task OnJournalNextAsync(string id, string page) => ShowJournalAsync(id, page);

    [ComponentInteraction("plyn:jlast:*:*", ignoreGroupNames: true)]
    public Task OnJournalLastAsync(string id, string page) => ShowJournalAsync(id, page);

    private async Task ShowJournalAsync(string id, string pageStr)
    {
        var now = DateTimeOffset.UtcNow;
        if (await FindOrRefuseAsync(id, now) is not { } plynling) return;
        int.TryParse(pageStr, out var page);
        await ShowCardAsync(await PlynlingJournalCards.BuildJournalAsync(_plynlings, plynling, page, now));
    }

    // ---- /plynling relations' two tabs (living / dead), re-read on every click.
    [ComponentInteraction("plyn:rel:*:*", ignoreGroupNames: true)]
    public async Task OnRelationsTabAsync(string id, string tab)
    {
        if (await FindOrRefuseAsync(id, DateTimeOffset.UtcNow) is not { } plynling) return;
        await ShowCardAsync(PlynlingJournalCards.BuildRelations(plynling, await _plynlings.GetRelationsAsync(plynling.Id), dead: tab == "dead"));
    }

    // The Plynling a page is about, or null once refused: it was abandoned since.
    private async Task<Plynling?> FindOrRefuseAsync(string id, DateTimeOffset now)
    {
        await DeferAsync();
        var plynling = await _plynlings.FindAsync(id, now);
        if (plynling is null) await RefuseAsync(PlynlingText.Unknown);
        return plynling;
    }

    // ---- /plynling graveyard: the sort toggle and the pages, two verbs, one redraw.
    [ComponentInteraction("grave:page:*:*:*", ignoreGroupNames: true)]
    public Task OnGravePageAsync(string sort, string owner, string page) => ShowGraveyardAsync(sort, owner, page);

    [ComponentInteraction("grave:sort:*:*:*", ignoreGroupNames: true)]
    public Task OnGraveSortAsync(string sort, string owner, string page) => ShowGraveyardAsync(sort, owner, page);

    private async Task ShowGraveyardAsync(string sortStr, string ownerStr, string pageStr)
    {
        if (!Enum.TryParse<GraveSort>(sortStr, out var sort)) sort = GraveSort.Recent;
        ulong.TryParse(ownerStr, out var owner);
        int.TryParse(pageStr, out var page);

        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var graves = await _plynlings.GetGraveyardAsync(Context.Guild.Id, owner == 0 ? null : owner, now);
        await ShowCardAsync(PlynlingGraveyardCards.BuildPage(graves, sort, owner, page, now));
    }

    // /plynling list's pages. Two verbs for the two arrows; both land here and redraw the
    // list in place, re-read so a page always shows who is alive now.
    [ComponentInteraction("plyn:lprev:*", ignoreGroupNames: true)]
    public Task OnListPrevAsync(string pageStr) => ShowListAsync(pageStr);

    [ComponentInteraction("plyn:lnext:*", ignoreGroupNames: true)]
    public Task OnListNextAsync(string pageStr) => ShowListAsync(pageStr);

    private async Task ShowListAsync(string pageStr)
    {
        await DeferAsync();
        var now = DateTimeOffset.UtcNow;
        var living = await _plynlings.GetLivingAsync(Context.Guild.Id, now);
        int.TryParse(pageStr, out var page);
        await ShowCardAsync(PlynlingCards.BuildList(living, page, now));
    }
}
