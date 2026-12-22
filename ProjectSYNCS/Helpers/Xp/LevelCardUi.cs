namespace ProjectSYNCS.Helpers;

// The text that goes inside /level's card and /leaderboard's rows, as functions of numbers. The other
// rankings (/emotestats, /goodbot) have no level, no progress and no podium: what they share with this one
// is the period and the pages (StatsPeriodUi, Paging).
public static class LevelCardUi
{
    /// <summary>Cells in the progress bar. 20 gives 5% resolution, which is as fine as
    /// anyone reads a bar, and stays narrow enough not to wrap on a phone.</summary>
    public const int BarCells = 20;

    // Full block / light shade. Both are plain text glyphs, so they scale with the
    // client's font instead of rendering as images the way emoji squares would.
    private const char Filled = '█';
    private const char Empty = '░';

    /// <summary>
    /// The rank marker: a medal for the podium, a plain number below it. Bounded to the
    /// top three deliberately — every row wearing one would read as decoration rather
    /// than as rank.
    /// </summary>
    public static string RankMarker(int rank) => rank switch
    {
        1 => "🥇",
        2 => "🥈",
        3 => "🥉",
        _ => $"**#{rank}**",
    };

    /// <summary>
    /// How far through the current level, 0–100. <paramref name="span"/> is the whole
    /// level's cost, not the cumulative total.
    /// </summary>
    public static int Percent(long into, long span)
    {
        if (span <= 0) return 100;
        return (int)Math.Clamp(into * 100 / span, 0, 100);
    }

    /// <summary>
    /// The bar itself. Clamped at both ends: a level's span is never really zero or
    /// negative, but a bar is decoration and must not be the thing that throws.
    /// </summary>
    public static string ProgressBar(long into, long span)
    {
        var filled = span <= 0
            ? BarCells
            : (int)Math.Clamp(into * BarCells / span, 0, BarCells);

        return new string(Filled, filled) + new string(Empty, BarCells - filled);
    }

    /// <summary>
    /// One leaderboard row. Two lines on purpose: a Section gives real vertical room
    /// beside its avatar, and a single line next to one looks stranded. Rendered as a
    /// mention so the name stays current and stays clickable — callers must send with
    /// AllowedMentions.None, since a TextDisplay is real message content and would
    /// otherwise ping everyone on the page on every re-render.
    /// </summary>
    /// <remarks>
    /// The second line is whatever the current view ranks by, and only that: showing
    /// all three numbers on every row would make the ordering look arbitrary, since
    /// two of them wouldn't explain it. The XP view keeps the level alongside, because
    /// there the level *is* the headline and the XP is how it was reached.
    /// </remarks>
    public static string Row(int rank, ulong userId, LeaderboardView view, StatsPeriod period, MemberTally tally) =>
        $"{RankMarker(rank)} **<@{userId}>**\n{RowValue(view, period, tally)}";

    private static string RowValue(LeaderboardView view, StatsPeriod period, MemberTally tally) =>
        view == LeaderboardView.Xp && period == StatsPeriod.AllTime
            ? $"Niveau {tally.Level} · {FrenchText.Number(tally.TotalXp)} XP"
            : Value(view, period, tally);

    /// <summary>
    /// What a view ranks someone by, as it reads inside a sentence: « 12 réactions », « niveau 4 (1 200 XP) ».
    /// A level belongs to the lifetime total: a window shows only the XP earned in it.
    /// </summary>
    public static string Value(LeaderboardView view, StatsPeriod period, MemberTally tally) => view switch
    {
        LeaderboardView.Reactions => FrenchText.Count(tally.ReactionsUsed, "réaction", "réactions"),
        LeaderboardView.Voice => FrenchText.Duration(tally.VoiceMinutes),
        LeaderboardView.Collections => Completions(tally.Completions),
        LeaderboardView.Patrons => Spent(tally.CaillouxSpent),
        _ when period != StatsPeriod.AllTime => $"{FrenchText.Number(tally.TotalXp)} XP gagnés",
        _ => $"niveau {tally.Level} ({FrenchText.Number(tally.TotalXp)} XP)",
    };

    /// <summary>The heading above the ranking, naming what is being ranked.</summary>
    public static string Title(LeaderboardView view) => view switch
    {
        LeaderboardView.Reactions => "## Classement des réactions",
        LeaderboardView.Voice => "## Classement du vocal",
        LeaderboardView.Collections => "## Classement des collectionneurs",
        LeaderboardView.Patrons => "## Classement des mécènes",
        LeaderboardView.Plynlings => "## Classement des Plynlings",
        _ => "## Classement",
    };

    /// <summary>The button label for a view.</summary>
    public static string ViewLabel(LeaderboardView view) => view switch
    {
        LeaderboardView.Reactions => "Réactions",
        LeaderboardView.Voice => "Vocal",
        LeaderboardView.Collections => "Collections",
        LeaderboardView.Patrons => "Mécènes",
        LeaderboardView.Plynlings => "Plynlings",
        _ => "Niveaux",
    };

    /// <summary>
    /// One row of the Plynlings view: rank, name (hostile text, sanitised), a candle once dead, its owner as a
    /// mention (callers send with AllowedMentions.None, like every row), then its points.
    /// </summary>
    public static string PlynlingRow(int rank, Models.Plynling p, long points) =>
        $"{RankMarker(rank)} **{PlynlingCardUi.SafeName(p.Name)}**{(p.DiedAt is null ? "" : " 🕯️")} · <@{p.OwnerId}>\n{Points(points)}";

    // The Plynling score, the Plynlings view's number.
    public static string Points(long n) => FrenchText.Count(n, "point", "points");

    // Sets completed — a discovery and every turn-in each count one.
    public static string Completions(long n) => FrenchText.Count(n, "collection complétée", "collections complétées");

    // Cailloux given to the jar (Patronage) — the Mécènes view.
    public static string Spent(long n) => $"{PebbleEconomy.Cailloux(n)} {FrenchText.Plural(n, "versé", "versés")} au bocal";

    /// <summary>
    /// What an empty board says. A window being empty is ordinary — nobody did this
    /// *lately* — while an empty all-time board really does mean nobody ever, so the
    /// two read differently and neither gets reported as broken.
    /// </summary>
    public static string EmptyLine(LeaderboardView view, StatsPeriod period)
    {
        if (period != StatsPeriod.AllTime)
            return "Rien sur cette période. Vous étiez tous où ? (ᵕ • ᴗ •)";

        return view switch
        {
            LeaderboardView.Reactions =>
                "Personne n'a encore réagi à quoi que ce soit. Je compte depuis peu, laissez-moi le temps (ᵕ • ᴗ •)",
            LeaderboardView.Voice =>
                "Personne n'a encore passé de temps en vocal. Je compte depuis peu, laissez-moi le temps (ᵕ • ᴗ •)",
            LeaderboardView.Collections =>
                "Personne n'a encore complété de collection. Les carnets sont là, les objets aussi (ᵕ • ᴗ •)",
            LeaderboardView.Patrons =>
                "Personne n'a encore rien versé au bocal. Les cailloux, ça ne se garde pas sous le matelas (ᵕ • ᴗ •)",
            LeaderboardView.Plynlings =>
                "Aucun Plynling n'a encore de points. Occupez-vous d'eux, je compte tout (ᵕ • ᴗ •)",
            _ => "Personne n'a encore gagné d'XP. Parlez, réagissez, faites du bruit ദ്ദി◝ ⩊ ◜.ᐟ",
        };
    }

    /// <summary>
    /// The headline of /level's card: who, what level, and where they place. Rank is
    /// null for someone with no XP at all — they still get a card, so the placement
    /// line has to say something rather than being omitted.
    /// </summary>
    public static string CardHeading(ulong userId, int level, int? rank) =>
        $"## <@{userId}>\nNiveau **{level}** · {(rank is { } r ? $"rang **#{r}**" : "non classé")}";

    /// <summary>
    /// The progress block under the heading. <paramref name="into"/> is XP earned into
    /// the current level and <paramref name="span"/> what the level costs in full, so
    /// the two numbers shown are the ones the bar is actually drawn from.
    /// </summary>
    public static string CardProgress(long into, long span, int nextLevel, long totalXp) =>
        $"`{ProgressBar(into, span)}`  {Percent(into, span)}%\n"
        + $"{FrenchText.Number(into)} / {FrenchText.Number(span)} XP vers le niveau {nextLevel}  ·  {FrenchText.Number(totalXp)} XP au total";
}
