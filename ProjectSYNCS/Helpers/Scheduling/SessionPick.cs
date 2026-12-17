using System.Text.RegularExpressions;

namespace ProjectSYNCS.Helpers;

/// <summary>
/// Which session a chat message means (« inscris-moi à la session de samedi », « annule la soirée
/// Valo »), and where « décale la session de samedi à 22h » moves it, pure. A session is named by its
/// day (the day the message reads, Paris), by a word of its title (three letters at least, the
/// generic nouns aside), or by being the only one there is. The caller gives the sessions it may act
/// on (upcoming, this server's, the asker's own for a change) and decides what none or several mean.
/// </summary>
public static partial class SessionPick
{
    public sealed record Candidate(int Id, string Title, DateTimeOffset At);

    // Title words that name nothing in particular.
    private static readonly HashSet<string> Generic = new()
    {
        "session", "soiree", "partie", "game", "games", "seance", "sortie", "event", "rdv", "les", "des", "une", "pour",
        "avec", "entre", "the", "and", "chez", "sur", "dans", "nuit", "jeu", "jeux",
    };

    /// <summary>The sessions the text names; all of them when it names none and there is one only.</summary>
    public static IReadOnlyList<int> Match(string text, IReadOnlyList<Candidate> sessions, DateTimeOffset nowUtc) =>
        Match(text, sessions, nowUtc, out _);

    /// <summary>The same, and whether a title word named them (<paramref name="byTitle"/>).</summary>
    public static IReadOnlyList<int> Match(string text, IReadOnlyList<Candidate> sessions, DateTimeOffset nowUtc,
        out bool byTitle)
    {
        byTitle = false;
        if (sessions.Count == 0) return Array.Empty<int>();
        IEnumerable<Candidate> found = sessions;
        var named = false;

        if (ChatRequest.ReadSessionWhen(text, nowUtc) is { } when)
        {
            var day = AppTime.ToZoned(when).Date;
            // « ce soir » read at 21:30 for a session under way since 21:00: still today.
            found = found.Where(s => AppTime.ToZoned(s.At).Date == day);
            named = true;
        }

        // A title word said whole, or its start (« valo » for Valorant, four letters at least).
        var words = Rating.Normalize(text).Split(' ').Where(w => w.Length >= 3 && !Generic.Contains(w)).ToList();
        var titled = found.Where(s => TitleWords(s.Title)
            .Any(t => words.Any(w => w == t || (w.Length >= 4 && t.StartsWith(w, StringComparison.Ordinal))))).ToList();
        if (titled.Count > 0)
        {
            found = titled;
            named = true;
            byTitle = true;
        }

        var list = found.Select(s => s.Id).ToList();
        return named || sessions.Count == 1 ? list : sessions.Select(s => s.Id).ToList();
    }

    private static IEnumerable<string> TitleWords(string title) =>
        Rating.Normalize(title).Split(' ').Where(w => w.Length >= 3 && !Generic.Contains(w));

    // « … à 22h », « … pour dimanche 21h », « … au 25 »: the last link whose right side reads as a date.
    [GeneratedRegex(@"\s(?:à|a|au|pour|vers|jusqu['’]?à)\s", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ToRegex();

    // An hour alone (« 22h », « 21h30 », « 21:30 », « midi »): on the session's own day.
    [GeneratedRegex(@"^\s*(?:\d{1,2}\s*[h:]\s*\d{0,2}|midi|minuit)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex HourAloneRegex();

    // « de 30 min », « d'une heure », « de 2h »: a shift.
    [GeneratedRegex(@"\b(?:de|d)\s+(?<n>\d{1,3}|une|un|deux|trois|quatre)\s*(?<u>h|heures?|min|mn|minutes?)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex ShiftRegex();

    [GeneratedRegex(@"\b(?:avance|avancer|avancez)\b", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex EarlierRegex();

    [GeneratedRegex(@"[\s,!.?]*(?:stp|svp|s il te plait|merci|syncs?)?[\s,!.?]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 200)]
    private static partial Regex TailRegex();

    /// <summary>
    /// Where a move goes, for a session or a reminder: the text left to name it (before « à 22h »),
    /// and its new time from its old one: a time (« à demain 21h »), an hour alone, which keeps its day
    /// (« à 22h »), or a shift (« d'une heure », « avance-la de 30 min »). Null: no time read.
    /// </summary>
    public static (string Which, Func<DateTimeOffset, DateTimeOffset?> NewTime)? ReadMove(string text, DateTimeOffset nowUtc)
    {
        try
        {
            // A target first (« de 21h à 22h » moves to 22h), then a shift (« de 30 min »).
            var links = ToRegex().Matches(text).Cast<Match>().Reverse();
            foreach (var link in links)
            {
                var right = TailRegex().Replace(text[(link.Index + link.Length)..], "");
                if (right.Length == 0) continue;
                var which = text[..link.Index];
                if (HourAloneRegex().IsMatch(right))
                    return (which, at =>
                    {
                        // That hour on the thing's own day: read from its Paris midnight.
                        var midnight = AppTime.AtWallClock(AppTime.ToZoned(at).Date);
                        return SessionTime.Parse(right, midnight);
                    });
                if (SessionTime.Parse(right, nowUtc) is { } absolute) return (which, _ => absolute);
            }

            var folded = Rating.Normalize(text);
            if (ShiftRegex().Match(folded) is { Success: true } shift)
            {
                var n = shift.Groups["n"].Value switch
                {
                    "une" or "un" => 1, "deux" => 2, "trois" => 3, "quatre" => 4, var digits => int.Parse(digits),
                };
                var unit = shift.Groups["u"].Value.StartsWith('h') ? TimeSpan.FromHours(n) : TimeSpan.FromMinutes(n);
                if (EarlierRegex().IsMatch(folded)) unit = -unit;
                if (unit.Duration() > TimeSpan.FromDays(7) || unit == TimeSpan.Zero) return null;
                return (text, at => at + unit);
            }
            return null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }
}
