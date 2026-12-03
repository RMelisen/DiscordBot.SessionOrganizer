using System.Collections.Concurrent;
using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Services;

// The in-memory Plynling cooldowns — a singleton, like every gate here. Only petting is
// rationed this way: a restart lets people pet once more early, which costs nothing,
// since petting can never keep a Plynling alive. Anything that touches money or death
// (/work, self-freeze) is stored in the database instead.
public sealed class PlynlingCooldowns
{
    public CooldownGate<(ulong Petter, int PlynlingId)> Pet { get; } =
        new(PlynlingLife.PetCooldown, forget: TimeSpan.FromHours(8));

    // One bath every PlynlingLife.BathCooldown per Plynling — only its owner washes it. In memory
    // like the pet gate, and for the same reason: a restart granting one early bath costs nothing.
    public CooldownGate<int> Bath { get; } = new(PlynlingLife.BathCooldown, forget: TimeSpan.FromHours(12));

    // One game an hour per Plynling, claimed when the game *starts*, so abandoning a game
    // never rolls a new one.
    public CooldownGate<int> Play { get; } = new(PlynlingLife.PlayCooldown, forget: TimeSpan.FromHours(2));

    // One visit a (Paris) day per pair of owners, whichever of the two knocked. Only the fast half of
    // the rule: a visit finds items and moves the bond, so the day is also stored on the pair's
    // relation (PlynlingRelation.LastVisitDay), which a restart cannot clear.
    private readonly ConcurrentDictionary<(ulong Low, ulong High, int Day), byte> _visits = new();

    public bool TryClaimVisit(ulong a, ulong b, int day)
    {
        foreach (var key in _visits.Keys)
            if (key.Day < day) _visits.TryRemove(key, out _);            // yesterday's are done with
        return _visits.TryAdd(Pair(a, b, day), 0);
    }

    public void ReleaseVisit(ulong a, ulong b, int day) => _visits.TryRemove(Pair(a, b, day), out _);

    public bool VisitedToday(ulong a, ulong b, int day) => _visits.ContainsKey(Pair(a, b, day));

    private static (ulong, ulong, int) Pair(ulong a, ulong b, int day) => (Math.Min(a, b), Math.Max(a, b), day);

    // Her outings (MascotVisitService): one knock per host and day, answered or not — a visit is only claimed
    // when it plays, so an unanswered knock would leave the host free for her second outing (two pings, one
    // visitor). In memory: a restart may knock again, which a restart's skipped moments mostly offset.
    private readonly ConcurrentDictionary<(ulong Guild, ulong Host, int Day), byte> _outings = new();

    public bool TryClaimOuting(ulong guildId, ulong hostOwnerId, int day)
    {
        foreach (var key in _outings.Keys)
            if (key.Day < day) _outings.TryRemove(key, out _);
        return _outings.TryAdd((guildId, hostOwnerId, day), 0);
    }

    public bool OutingClaimed(ulong guildId, ulong hostOwnerId, int day) => _outings.ContainsKey((guildId, hostOwnerId, day));

    // After /plynling abandon, no adoption for PlynlingLife.AbandonCooldown. In memory like
    // the pet gate: a restart clears it, which costs nothing at 30 minutes.
    private readonly ConcurrentDictionary<(ulong Guild, ulong User), DateTimeOffset> _abandoned = new();

    public void MarkAbandoned(ulong guildId, ulong userId, DateTimeOffset now)
    {
        foreach (var (key, until) in _abandoned)
            if (until <= now) _abandoned.TryRemove(key, out _);         // keep it from growing
        _abandoned[(guildId, userId)] = now + PlynlingLife.AbandonCooldown;
    }

    // When they may adopt again, or null when they already may.
    public DateTimeOffset? AdoptBlockedUntil(ulong guildId, ulong userId, DateTimeOffset now) =>
        _abandoned.TryGetValue((guildId, userId), out var until) && until > now ? until : null;
}
