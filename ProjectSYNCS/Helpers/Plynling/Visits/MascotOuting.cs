using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// SYNCS taking Ping-Qilin to visit someone (MascotVisitService): when, and who may receive her. Pure.
/// The day's moments come from the date alone, like Quokka's slots (<see cref="QuokkaRaid.SlotsFor"/>): a
/// restart finds the same ones and nothing is stored. 0, 1 or 2 a day (about one on average), between
/// 10:00 and 20:00 Paris, in different hours at least two apart, so never under an hour between two.
/// </summary>
public static class MascotOuting
{
    public const int FirstHour = 10;
    public const int LastHour = 19;     // the last hour a moment may start in: always before 20:00
    public const int MaxPerDay = 2;
    private const int Salt = 7441;

    public static IReadOnlyList<DateTimeOffset> MomentsFor(int dayKey)
    {
        var count = StableRoll.Pick(Enumerable.Range(0, MaxPerDay + 1).ToList(), dayKey, Salt, 0);
        var picked = new List<int>();
        foreach (var h in Enumerable.Range(FirstHour, LastHour - FirstHour + 1).OrderBy(h => StableRoll.Unit(dayKey, Salt + 1, h)))
        {
            if (picked.Count == count) break;
            if (picked.All(p => Math.Abs(p - h) >= 2)) picked.Add(h);
        }
        var date = AppTime.FromDayKey(dayKey);
        return picked.OrderBy(h => h)
            .Select(h => AppTime.AtWallClock(date.AddHours(h).AddMinutes((int)(StableRoll.Unit(dayKey, Salt + 2, h) * 60))))
            .ToList();
    }

    /// <summary>Whether this Plynling can receive her now: alive, not hers, not frozen, not sick, awake. The
    /// owner's presence and today's visits are the loop's to check.</summary>
    public static bool CanHost(Plynling p, DateTimeOffset now) =>
        p.DiedAt is null && !PlynlingMascot.Is(p) && !PlynlingLife.IsFrozen(p) && !PlynlingLife.IsSick(p)
        && !PlynlingLife.IsAsleep(now);
}
