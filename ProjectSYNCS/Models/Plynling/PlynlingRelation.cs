using ProjectSYNCS.Helpers;

namespace ProjectSYNCS.Models;

// What two Plynlings are to each other (Helpers/Plynling/PlynlingBonds holds the rules). One row per
// pair that has met, the lower id always first, so a pair has exactly one row whichever of the
// two visited — enforced by a unique index. Deleted with either Plynling (abandoned); kept when
// one dies, so the living one still remembers.
public class PlynlingRelation : IVersioned
{
    public int Id { get; set; }
    public int PlynlingAId { get; set; }
    public int PlynlingBId { get; set; }

    // −100…+100, moved by every visit's scene. The bond follows it, except a couple.
    public int Affinity { get; set; }
    public PlynlingBond Bond { get; set; }
    public int Meetings { get; set; }

    // When the current bond began.
    public DateTimeOffset Since { get; set; }

    // The Paris day (AppTime.DayKey) of the pair's last visit, 0 for never: the once-a-day rule,
    // stored so a restart does not reopen it (PlynlingCooldowns only answers a double click faster).
    public int LastVisitDay { get; set; }

    // When a confession between the two was last refused, either way, or null: no confession for
    // PlynlingBonds.RefusalCooldown after it. Stored, so a restart does not lift the wait.
    public DateTimeOffset? LastRefusalAt { get; set; }

    // The bonds this pair has already scored for (PlynlingScore), one bit per PlynlingBond value: each
    // bond scores once per pair, so drifting across a band edge or making up after a breakup adds nothing.
    public int ScoredBonds { get; set; }

    // Concurrency token, bumped on every save of the row (AppDbContext): a visit and an event moving
    // the same pair at once must not overwrite each other's affinity.
    public int Version { get; set; }
}
