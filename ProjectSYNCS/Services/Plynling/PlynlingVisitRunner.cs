using Discord;
using ProjectSYNCS.Commands;
using ProjectSYNCS.Helpers;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Services;

/// <summary>A visit that may open: the scene it drew, both Plynlings, and what their relation allows today.</summary>
public sealed record VisitPrep(VisitScene Scene, Plynling Visitor, Plynling Host, VisitTerms Terms);

/// <summary>
/// The visit's message to post (the scene and the visitor's options), or why there is none. <see cref="Pings"/>:
/// whether its first send may ping the invited owner (never at her home; <c>;pl visit</c> never pings anyway).
/// </summary>
public sealed record VisitOpening(MessageComponent? Card, string? Refusal, bool Pings = false);

// A visit from end to end, for /plynling visit, its typed shortcut, her own outings and the buttons, so none of
// them can drift: whether it may open and on which scene; then, both choices made, the once-a-day claim (in
// memory, and the day stored on the relation), the odds of the two choices judged by the other Plynling's
// personality, the scene itself (decided and saved by PlynlingService.VisitAsync), and the claim released whenever
// nothing happened. Transient: it wraps PlynlingService.
public class PlynlingVisitRunner
{
    private readonly PlynlingService _plynlings;
    private readonly PlynlingCooldowns _cooldowns;
    private readonly ResponsePicker _picker;

    public PlynlingVisitRunner(PlynlingService plynlings, PlynlingCooldowns cooldowns, ResponsePicker picker)
    {
        _plynlings = plynlings;
        _cooldowns = cooldowns;
        _picker = picker;
    }

    /// <summary>
    /// What /plynling visit and <c>;pl visit</c> post: the scene and the visitor's options, « 💌 » among them when
    /// the pair may confess today. Each only sends what it returns, with its own mention rules.
    /// </summary>
    public async Task<VisitOpening> OpenAsync(ulong guildId, ulong visitorId, ulong hostId, DateTimeOffset now)
    {
        var (visit, refusal) = await PrepareAsync(guildId, visitorId, hostId, now);
        if (visit is null) return new VisitOpening(null, refusal);
        var card = PlynlingVisitCards.BuildChoice(visit.Scene, visit.Visitor, visit.Host, hostId, now + PlynlingLife.VisitInviteLife,
            visit.Terms.ConfessionOpen, now);
        // At her home too the visitor picks (she reacts herself, on their click), but nobody is invited there.
        return new VisitOpening(card, null, Pings: !PlynlingMascot.Is(visit.Host));
    }

    /// <summary>
    /// Every check a visit runs before anything is sent, and the scene it draws; or the refusal. Her own outings
    /// (MascotVisitService) start here: she skips the visitor's choice and picks hers at once.
    /// </summary>
    public async Task<(VisitPrep? Visit, string? Refusal)> PrepareAsync(ulong guildId, ulong visitorId, ulong hostId, DateTimeOffset now)
    {
        if (hostId == visitorId) return (null, PlynlingText.VisitSelf);

        var visitor = await _plynlings.GetCurrentAsync(guildId, visitorId, now);
        if (visitor is null) return (null, PlynlingText.NoPlynling);
        if (visitor.DiedAt is not null) return (null, PlynlingText.Dead(visitor.Gender));
        var host = await _plynlings.GetCurrentAsync(guildId, hostId, now);
        if (host is null || host.DiedAt is not null) return (null, PlynlingText.NoneFor(hostId));
        if (Unfit(visitor, host, reader: visitor, now) is { } unfit) return (null, unfit);

        // The pair's relation, read once (this answers without a defer): met today, as stored, the bond before the
        // visit, and « 💌 ». « Today » also counts the in-memory claim of a visit a moment ago.
        var terms = await _plynlings.VisitTermsAsync(visitor, host, now);
        if (terms.VisitedToday || _cooldowns.VisitedToday(visitorId, hostId, AppTime.DayKey(now)))
            return (null, PlynlingText.VisitedToday(hostId));

        var scene = DrawScene(terms.Bond, now, PlynlingLife.Stage(visitor, now), PlynlingLife.Stage(host, now), _picker);
        return (new VisitPrep(scene, visitor, host, terms), null);
    }

    // Why these two can't meet right now. « Il dort » agrees with the reader's own.
    private static string? Unfit(Plynling visitor, Plynling host, Plynling reader, DateTimeOffset now) =>
        visitor.FrozenAt is not null || host.FrozenAt is not null ? PlynlingText.VisitFrozen
        : PlynlingLife.IsAsleep(now) ? PlynlingText.Asleep(reader.Gender)
        : PlynlingLife.IsSick(visitor) ? PlynlingText.VisitSick(PlynlingCardUi.SafeName(visitor.Name))
        : PlynlingLife.IsSick(host) ? PlynlingText.VisitSick(PlynlingCardUi.SafeName(host.Name))
        : null;

    /// <summary>
    /// The scene a visit opens on: one the pair may have — its bond before the visit, the Paris hour,
    /// both stages (<see cref="VisitCatalog.Eligible"/>, never empty: the catalog's coverage holds it) —
    /// through the picker, so the same scene does not come back twice in a row.
    /// </summary>
    public static VisitScene DrawScene(PlynlingBond bond, DateTimeOffset now, PlynlingStage visitor, PlynlingStage host, ResponsePicker picker)
    {
        var eligible = VisitCatalog.Eligible(bond, AppTime.ToZoned(now).Hour, visitor, host);
        var key = picker.Pick(eligible.Select(s => PickKey + s.Key).ToArray());
        return VisitCatalog.ByKey(key[PickKey.Length..])!;
    }

    // The picker's memory is shared with every pool she speaks from: a prefix keeps a scene key from
    // ever being the same string as one of her lines.
    private const string PickKey = "visit-scene:";

    // The outcome, or the refusal to send privately. Untold: the event stories the visit brought that the
    // mascot already decided (an after-visit event at her home) — the caller tells them after the
    // ending; this service is its own PlynlingService instance, so only it can hand them over.
    public async Task<(VisitOutcome? Outcome, string? Refusal, IReadOnlyList<int> Untold)> RunAsync(
        Plynling visitor, Plynling host, VisitScene scene, VisitChoice option, VisitChoice reaction, DateTimeOffset now)
    {
        // Checked when the visit opened, but a custom-id is the client's to send, and the knock may have waited two
        // hours: the play asks again rather than trust what it was handed.
        if (visitor.OwnerId == host.OwnerId) return (null, PlynlingText.VisitSelf, Array.Empty<int>());
        if (Unfit(visitor, host, reader: host, now) is { } unfit) return (null, unfit, Array.Empty<int>());

        // The stored day is what survives a restart; the memory claim, taken after it (so a failed
        // read holds nothing), turns a double click away before the database is asked.
        var day = AppTime.DayKey(now);
        if (await _plynlings.VisitedTodayAsync(visitor.Id, host.Id, now)
            || !_cooldowns.TryClaimVisit(visitor.OwnerId, host.OwnerId, day))
            return (null, PlynlingText.VisitedToday(visitor.OwnerId), Array.Empty<int>());

        // A throw here means nothing was saved (the save is VisitAsync's last step), so the claim
        // goes back — left held, the pair would be told « déjà vus » for a visit that never happened.
        VisitOutcome? met;
        try
        {
            // The visitor's option is judged by the host, the host's reaction by the visitor.
            var shift = VisitOdds.Shift(option.Lean, await _plynlings.AxesAsync(host))
                        + VisitOdds.Shift(reaction.Lean, await _plynlings.AxesAsync(visitor));
            met = await _plynlings.VisitAsync(visitor.Id, host.Id, now, new VisitPlay(shift, scene.Confession));
        }
        catch
        {
            _cooldowns.ReleaseVisit(visitor.OwnerId, host.OwnerId, day);
            throw;
        }
        if (met is not { TooLate: false } pair)
        {
            _cooldowns.ReleaseVisit(visitor.OwnerId, host.OwnerId, day);
            return (met, met is null ? PlynlingText.Unknown : PlynlingText.VisitTooLate, _plynlings.TakeUntold());
        }
        return (pair, null, _plynlings.TakeUntold());
    }

    /// <summary>
    /// Puts a visit's ending in place of its message, after the visit is saved. If Discord refuses the
    /// ending, the message is closed with <paramref name="outcome"/> instead (a plain card, no buttons),
    /// so the knock never stays live over a visit that happened with nobody told; if that fails too,
    /// both errors are logged and nothing escapes (CLAUDE.md: a Discord side effect never breaks the
    /// flow). Returns whether the ending itself was shown.
    /// </summary>
    public static async Task<bool> ShowEndingAsync(Func<MessageComponent, Task> edit, MessageComponent ending,
        string outcome, Action<Exception> log)
    {
        try
        {
            await edit(ending);
            return true;
        }
        catch (Exception ex)
        {
            log(ex);
        }
        try
        {
            await edit(PlynlingVisitCards.BuildClosed(outcome));
        }
        catch (Exception ex)
        {
            log(ex);
        }
        return false;
    }
}
