using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// SYNCS taking Ping-Qilin to visit someone (MascotVisitService): when, and who may receive her. Pure.
/// 0, 1 or 2 a day (<see cref="DayMoments"/>), about one on average, between 10:00 and 20:00 Paris, in
/// hours at least two apart, so never under an hour between two.
/// </summary>
public static class MascotOuting
{
    public const int FirstHour = 10;
    public const int LastHour = 19;     // the last hour a moment may start in: always before 20:00
    public const int MaxPerDay = 2;
    private const int Salt = 7441;

    public static IReadOnlyList<DateTimeOffset> MomentsFor(int dayKey) =>
        DayMoments.Of(dayKey, Salt, FirstHour, LastHour, MaxPerDay, hoursApart: 2);

    /// <summary>Whether this Plynling can receive her now: alive, not hers, not frozen, not sick, awake. The
    /// owner's presence and today's visits are the loop's to check.</summary>
    public static bool CanHost(Plynling p, DateTimeOffset now) =>
        p.DiedAt is null && !PlynlingMascot.Is(p) && !PlynlingLife.IsFrozen(p) && !PlynlingLife.IsSick(p)
        && !PlynlingLife.IsAsleep(now);
}
