using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectSYNCS.Migrations
{
    /// <summary>
    /// Data migration (docs/agents/architecture.md): the garden's XP is counted ten times finer
    /// (9.1.0, the owner's call). GardenRules.XpFor is now exactly ten times the old curve, so every
    /// stored garden XP is multiplied by ten and nobody changes level. No schema change. Down divides
    /// back (integer division: XP earned at the new rates rounds down).
    /// </summary>
    public partial class ScaleGardenXp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE GardenProfiles SET Xp = Xp * 10;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE GardenProfiles SET Xp = Xp / 10;");
        }
    }
}
