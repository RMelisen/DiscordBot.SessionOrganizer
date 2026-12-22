namespace ProjectSYNCS.Helpers;

/// <summary>Which metric the leaderboard is ranking by.</summary>
/// <remarks>
/// Several views over one row rather than several leaderboards: the numbers all live
/// on MemberXp (Collections excepted, ranked from the inventory's tables), so switching
/// view is a re-order, not a different query shape.
/// </remarks>
public enum LeaderboardView
{
    /// <summary>Total XP earned — the original ranking.</summary>
    Xp,
    /// <summary>Reactions added.</summary>
    Reactions,
    /// <summary>Eligible minutes spent in voice.</summary>
    Voice,
    /// <summary>Collection sets completed (discoveries and turn-ins) — read from InventoryService, not here.</summary>
    Collections,
    /// <summary>Cailloux given to the jar (Helpers/Economy/Patronage).</summary>
    Patrons,
    /// <summary>
    /// The Plynlings' hidden score (PlynlingScore): ranks Plynlings, not people, read from PlynlingService.
    /// Only ever in custom-ids, never stored; appended last like the rest.
    /// </summary>
    Plynlings,
}

/// <summary>One person's standing, carrying every metric the views rank by.</summary>
public readonly record struct MemberTally(ulong UserId, long TotalXp, long ReactionsUsed, long VoiceMinutes, long Completions = 0, long CaillouxSpent = 0)
{
    public int Level => LevelCurve.LevelForXp(TotalXp);

    /// <summary>The number this row is ranked and rendered by, for a given view.</summary>
    public long ValueFor(LeaderboardView view) => view switch
    {
        LeaderboardView.Reactions => ReactionsUsed,
        LeaderboardView.Voice => VoiceMinutes,
        LeaderboardView.Collections => Completions,
        LeaderboardView.Patrons => CaillouxSpent,
        _ => TotalXp,
    };
}
