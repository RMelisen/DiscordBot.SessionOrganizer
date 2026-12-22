namespace ProjectSYNCS.Models;

// A person's garden progress, one row per (guild, person), created on their first /garden. Xp is garden
// XP (the level is derived: GardenRules.LevelFor). Version is a concurrency token bumped by AppDbContext.
public class GardenProfile : IVersioned
{
    public int Id { get; set; }
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public long Xp { get; set; }
    public long HelpsGiven { get; set; }
    public long Harvests { get; set; }
    public int Version { get; set; }
}
