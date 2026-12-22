using Discord.Interactions;
using Microsoft.Extensions.Logging;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;
using ProjectSYNCS.Services;

namespace ProjectSYNCS.Interactions.Components;

// /plynling visit: one message from the first pick to the ending (PlynlingVisitCards), redrawn by each click. An
// edit never pings; the visitor's drawn picture goes with it, and the ending, which shows none, takes the knock's off.
public class PlynlingVisitHandler : SyncsModuleBase
{
    private readonly PlynlingService _plynlings;
    private readonly PlynlingVisitRunner _visits;
    private readonly PlynlingAnnouncer _announcer;
    private readonly ResponsePicker _picker;
    private readonly ILogger<PlynlingVisitHandler> _logger;

    public PlynlingVisitHandler(PlynlingService plynlings, PlynlingVisitRunner visits, PlynlingAnnouncer announcer,
        ResponsePicker picker, ILogger<PlynlingVisitHandler> logger)
    {
        _plynlings = plynlings;
        _visits = visits;
        _announcer = announcer;
        _picker = picker;
        _logger = logger;
    }

    // The visitor's option, pressed by the visitor's owner. At her home she reacts at once and the visit plays;
    // elsewhere the message becomes the knock, the host's reactions for the invited owner.
    [ComponentInteraction("pvc:*:*:*:*:*", ignoreGroupNames: true)]
    public async Task OnOptionAsync(string visitor, string host, string expires, string sceneKey, string optionKey)
    {
        if (await OpenAsync(visitor, host, expires, sceneKey, s => s.Option(optionKey) is not null, byHost: false) is not { } click) return;
        var option = click.Scene.Option(optionKey)!;
        if (!PlynlingMascot.Is(click.Host))
        {
            await ShowCardAsync(PlynlingVisitCards.BuildKnock(click.Scene, option, click.Visitor, click.Host, click.Host.OwnerId, click.Expires, click.Now));
            return;
        }

        // Her own Plynling: she picks its reaction from its traits, and the visit plays at once.
        var reaction = VisitOdds.MascotReaction(click.Scene, await _plynlings.AxesAsync(click.Host));
        var welcome = _picker.Format(BotResponses.MascotWelcomeLines, PlynlingCardUi.SafeName(click.Visitor.Name), $"<@{click.Visitor.OwnerId}>");
        await PlayAsync(click, option, reaction, welcome);
    }

    // « 💌 Lui avouer ses sentiments », pressed by the visitor's owner: the visit switches to the
    // confession scene, whose options are ways of confessing. Whether the pair may still confess is
    // asked again here (offer day aside) — a pair that stopped qualifying is told now and goes back
    // to the scene it was offered, rather than after the host's reaction — and again by the save.
    [ComponentInteraction("pvx:*:*:*:*", ignoreGroupNames: true)]
    public async Task OnConfessAsync(string visitor, string host, string expires, string sceneKey)
    {
        if (await OpenAsync(visitor, host, expires, sceneKey, s => !s.Confession, byHost: false) is not { } click) return;
        var open = await _plynlings.MayConfessNowAsync(click.Visitor, click.Host, click.Now);
        if (!open) await RefuseAsync(PlynlingText.ConfessionGone);
        await ShowCardAsync(PlynlingVisitCards.BuildChoice(open ? VisitCatalog.Confession : click.Scene, click.Visitor, click.Host,
            click.Host.OwnerId, click.Expires, offerConfession: false, click.Now));
    }

    // The host's reaction, pressed by the invited owner within two hours: that is accepting the visit.
    [ComponentInteraction("pvr:*:*:*:*:*:*", ignoreGroupNames: true)]
    public async Task OnReactionAsync(string visitor, string host, string expires, string sceneKey, string optionKey, string reactionKey)
    {
        if (await OpenAsync(visitor, host, expires, sceneKey, s => s.Option(optionKey) is not null && s.Reaction(reactionKey) is not null, byHost: true)
            is not { } click) return;
        await PlayAsync(click, click.Scene.Option(optionKey)!, click.Scene.Reaction(reactionKey)!, lead: null);
    }

    private sealed record Click(VisitScene Scene, Plynling Visitor, Plynling Host, DateTimeOffset Expires, DateTimeOffset Now);

    // What every click opens with; null once it is answered. The ids carry the visitor's Plynling, the invited
    // owner and the expiry, then the scene and the choices: a key no longer in VisitCatalog reads as expired, and
    // closes the message. The rest needs the database, so it defers first (on the Pi that outran Discord's 3 s: a
    // visit was saved and its knock never closed), and a refusal leaves the message as it was.
    private async Task<Click?> OpenAsync(string visitorText, string hostText, string expiresText, string sceneKey,
        Func<VisitScene, bool> stillOffers, bool byHost)
    {
        if (!int.TryParse(visitorText, out var visitorId) || !ulong.TryParse(hostText, out var hostOwnerId)
            || !long.TryParse(expiresText, out var expiry))
        {
            await RefuseAsync(PlynlingText.Unknown);
            return null;
        }
        // Before the expiry: a stranger never closes someone's knock.
        if (byHost && Context.User.Id != hostOwnerId)
        {
            await RefuseAsync(PlynlingText.NotYourInvite);
            return null;
        }
        var now = DateTimeOffset.UtcNow;
        var expires = DateTimeOffset.FromUnixTimeSeconds(expiry);
        if (now > expires || VisitCatalog.ByKey(sceneKey) is not { } scene || !stillOffers(scene))
        {
            await ShowCardAsync(PlynlingVisitCards.BuildClosed(PlynlingText.InviteExpired));
            return null;
        }

        await DeferAsync();
        var visitor = await _plynlings.GetByIdAsync(visitorId, now);
        var host = await _plynlings.GetCurrentAsync(Context.Guild.Id, hostOwnerId, now);
        if (visitor is null || visitor.DiedAt is not null)
        {
            await RefuseAsync(PlynlingText.VisitorGone);
            return null;
        }
        if (!byHost && visitor.OwnerId != Context.User.Id)
        {
            await RefuseAsync(PlynlingText.NotYourChoice);
            return null;
        }
        if (host is null || host.DiedAt is not null)
        {
            await RefuseAsync(PlynlingText.NoneFor(hostOwnerId, Context.User.Id));
            return null;
        }
        return new Click(scene, visitor, host, expires, now);
    }

    // The visit, and its ending in place of the message. A refusal leaves the message as it was, except « trop
    // tard », which closes it: that visit can no longer happen, and the pair may still meet today.
    private async Task PlayAsync(Click click, VisitChoice option, VisitChoice reaction, string? lead)
    {
        var (outcome, refusal, untold) = await _visits.RunAsync(click.Visitor, click.Host, click.Scene, option, reaction, click.Now);
        if (outcome is not { TooLate: false } played)
        {
            await RefuseAsync(refusal ?? PlynlingText.Unknown);
            if (outcome is { TooLate: true }) await ShowCardAsync(PlynlingVisitCards.BuildClosed(PlynlingText.VisitTooLate));
            return;
        }
        // The visit is saved: from here on, a refused edit must not swallow it (the knock left live,
        // nobody told, « déjà vus » on the next click). ShowEndingAsync falls back to a closed card.
        var ending = PlynlingVisitCards.BuildEnding(click.Scene, option, reaction, played, click.Now, lead);
        await PlynlingVisitRunner.ShowEndingAsync(ShowCardAsync, ending, PlynlingVisitCards.OutcomeLines(played),
            ex => _logger.LogWarning(ex, "Visit {VisitorId} → {HostId} ({Scene}) was saved, but its ending could not be shown.",
                played.Visitor.Id, played.Host.Id, click.Scene.Key));
        // An after-visit event the mascot already decided, if she was in it — after the ending.
        await _announcer.TellAsync(_plynlings, untold, Context.Guild.Id, click.Now, Context.Channel);
    }
}
