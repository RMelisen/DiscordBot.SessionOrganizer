namespace ProjectSYNCS.Models;

// A neighbour's help on a plot: one per (garden owner, helper, Paris day). (PlotId, Sowing) names the
// production it shortened; CutSeconds is the time it removed.
public class GardenHelp
{
    public int Id { get; set; }
    public int PlotId { get; set; }
    public int Sowing { get; set; }
    public ulong GuildId { get; set; }
    public ulong OwnerId { get; set; }
    public ulong HelperId { get; set; }
    public int Day { get; set; }
    public DateTimeOffset At { get; set; }
    public long CutSeconds { get; set; }
}
