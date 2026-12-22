namespace ProjectSYNCS.Helpers;

/// <summary>Which window a leaderboard covers.</summary>
public enum StatsPeriod
{
    /// <summary>The last 30 days, today included.</summary>
    Month,
    /// <summary>The last 7 days, today included.</summary>
    Week,
    /// <summary>Everything ever counted, including before daily buckets existed.</summary>
    AllTime,
}

public static class StatsPeriods
{
    /// <summary>
    /// The first day it covers (6 days ago plus today is a week), as an <see cref="AppTime.DayKey(DateTimeOffset)"/>:
    /// compared to a daily bucket's Day, an int, so the database itself filters.
    /// </summary>
    public static int FirstDay(this StatsPeriod period) => period.FirstDay(DateTimeOffset.UtcNow);

    /// <summary>The same, seen from <paramref name="now"/>.</summary>
    public static int FirstDay(this StatsPeriod period, DateTimeOffset now) => period switch
    {
        StatsPeriod.Month => AppTime.DayKey(now.AddDays(-29)),
        StatsPeriod.Week => AppTime.DayKey(now.AddDays(-6)),
        _ => 0,
    };
}
