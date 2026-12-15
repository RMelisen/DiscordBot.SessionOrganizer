namespace ProjectSYNCS.Models;

// What a ledger row records. Stored as int: append-only, never reordered nor renamed.
public enum GardenEntryKind
{
    Harvest = 0,
    Seed = 1,
    Plot = 2,
    Enlarge = 3,
}

// One row per garden event, written in the action's own save (GardenService): a harvest (one per plot
// collected), the seeds of a sowing, a plot bought, an enlargement. The garden's stats and a future
// Wrapped are computed from these and the GardenHelp rows, for any window (Day, AppTime.DayKey).
// Cailloux is always positive: the harvest's value at that day's price, or what was paid. ProductKey
// is set for Harvest and Seed; PlotId is null for Plot (the new plot has no id before the one save).
public class GardenLedgerEntry
{
    public int Id { get; set; }
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public GardenEntryKind Kind { get; set; }
    public string? ProductKey { get; set; }
    public string TypeKey { get; set; } = "";
    public int? PlotId { get; set; }
    public int Units { get; set; }
    public long Cailloux { get; set; }
    public int Day { get; set; }
    public DateTimeOffset At { get; set; }
}
