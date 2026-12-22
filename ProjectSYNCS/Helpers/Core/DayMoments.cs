namespace ProjectSYNCS.Helpers;

/// <summary>
/// When she drops by on her own: a few moments of a day, worked out from its date alone, so a restart finds
/// the same ones and nothing is stored.
/// </summary>
public static class DayMoments
{
    /// <summary>
    /// 0 to <paramref name="max"/> moments of that day (Paris), in order, each number as likely: every one in an
    /// hour from <paramref name="firstHour"/> to <paramref name="lastHour"/>, <paramref name="hoursApart"/> hours
    /// or more from the others. <paramref name="salt"/> says whose they are; the two numbers after it are taken too.
    /// </summary>
    public static IReadOnlyList<DateTimeOffset> Of(int dayKey, int salt, int firstHour, int lastHour, int max, int hoursApart = 1)
    {
        var count = StableRoll.Pick(Enumerable.Range(0, max + 1).ToList(), dayKey, salt, 0);
        var picked = new List<int>();
        foreach (var hour in Enumerable.Range(firstHour, lastHour - firstHour + 1).OrderBy(h => StableRoll.Unit(dayKey, salt + 1, h)))
        {
            if (picked.Count == count) break;
            if (picked.All(p => Math.Abs(p - hour) >= hoursApart)) picked.Add(hour);
        }
        var date = AppTime.FromDayKey(dayKey);
        return picked.Order()
            .Select(h => AppTime.AtWallClock(date.AddHours(h).AddMinutes((int)(StableRoll.Unit(dayKey, salt + 2, h) * 60))))
            .ToList();
    }
}
