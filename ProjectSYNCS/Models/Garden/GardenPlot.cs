namespace ProjectSYNCS.Models;

// One plot of someone's garden. TypeKey is a GardenCatalog type; CropKey the product in the ground
// (null when idle). Units is fixed at sowing; Sowing counts the sowings of this plot, so a help row
// names the production it cut. Version is a concurrency token bumped by AppDbContext.
public class GardenPlot : IVersioned
{
    public int Id { get; set; }
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public int Slot { get; set; }
    public string TypeKey { get; set; } = "";
    public int Size { get; set; } = 1;
    public string? CropKey { get; set; }
    public DateTimeOffset? SownAt { get; set; }
    public DateTimeOffset? ReadyAt { get; set; }
    public int Units { get; set; }
    public int Sowing { get; set; }
    public int Helps { get; set; }
    public int Version { get; set; }
}
