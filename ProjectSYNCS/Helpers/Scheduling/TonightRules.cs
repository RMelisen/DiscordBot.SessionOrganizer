using System.Text.RegularExpressions;
using ProjectSYNCS.Models;

namespace ProjectSYNCS.Helpers;

/// <summary>The rules of a /tonight call that don't need Discord: the hour typed, when it closes, who's in. Pure, for the checks.</summary>
public static partial class TonightRules
{
    /// <summary>How many « chauds » it takes when nobody says.</summary>
    public const int DefaultMinimum = 4;

    /// <summary>The hour when none is given, on the command or in chat (ChatterService.Requests).</summary>
    public const string DefaultHour = "21:00";

    [GeneratedRegex(@"^\s*(\d{1,2})\s*(?:h|:)\s*(\d{2})?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex HourRegex();

    /// <summary>« 21h » today, Paris time. A small hour already past (« 1h » at 22:00) means after midnight.</summary>
    public static bool TryParseHour(string text, DateTimeOffset now, out DateTimeOffset startsAt)
    {
        startsAt = default;
        var m = HourRegex().Match(text);
        if (!m.Success) return false;
        var h = int.Parse(m.Groups[1].Value);
        var min = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
        if (h > 23 || min > 59) return false;

        var today = AppTime.ToZoned(now).Date;
        startsAt = AppTime.AtWallClock(today.AddHours(h).AddMinutes(min));
        if (startsAt <= now && h < 6)
            startsAt = AppTime.AtWallClock(today.AddDays(1).AddHours(h).AddMinutes(min));
        return true;
    }

    /// <summary>Midnight Paris after the call, or an hour after the start for a late-night one.</summary>
    public static DateTimeOffset ExpiryFor(DateTimeOffset startsAt, DateTimeOffset now)
    {
        var midnight = AppTime.AtWallClock(AppTime.ToZoned(now).Date.AddDays(1));
        var afterStart = startsAt + TimeSpan.FromHours(1);
        return afterStart > midnight ? afterStart : midnight;
    }

    public static int CountIn(TonightCall call) => call.Responses.Count(r => r.Status == TonightStatus.In);
}
