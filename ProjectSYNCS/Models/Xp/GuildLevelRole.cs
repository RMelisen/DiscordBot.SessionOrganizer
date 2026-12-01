namespace ProjectSYNCS.Models;

// A level tier: the role SYNCS keeps on everyone in this guild whose level is at least Level and
// below the next tier's, and off everyone else (a strict mirror, see Services/Xp/LevelRoleService).
// One tier at a time: reaching the next tier swaps the role. Set by /config level-roles. One row per
// (guild, level), and one tier per role.
public class GuildLevelRole
{
    public int Id { get; set; }

    public ulong GuildId { get; set; }
    public int Level { get; set; }
    public ulong RoleId { get; set; }
}
