namespace ProjectSYNCS.Models;

// A badge one Plynling earned (Helpers/Plynling/PlynlingBadges holds the catalog). One row per
// (Plynling, badge), enforced by a unique index — which is what makes the reward paid once.
// Deleted with the Plynling (abandoned); kept when it dies, as part of its legacy.
public class PlynlingBadge
{
    public int Id { get; set; }
    public int PlynlingId { get; set; }

    // PlynlingBadges key — stable, never renamed.
    public string Key { get; set; } = string.Empty;
    public DateTimeOffset EarnedAt { get; set; }

    // Ping-Qilin only: earned where no reply showed it (her own care, time, an event), so the sweep announces it
    // once in the bots channel and clears it. False for every other badge, for one a reply listed
    // (AwardAsync's `shown`), for the rebuilt ones, and for every row from before 8.33.0 (the column's default).
    public bool Unseen { get; set; }
}
