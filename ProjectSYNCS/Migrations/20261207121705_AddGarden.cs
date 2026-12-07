using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectSYNCS.Migrations
{
    /// <inheritdoc />
    public partial class AddGarden : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GardenHelps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PlotId = table.Column<int>(type: "INTEGER", nullable: false),
                    Sowing = table.Column<int>(type: "INTEGER", nullable: false),
                    GuildId = table.Column<long>(type: "INTEGER", nullable: false),
                    OwnerId = table.Column<long>(type: "INTEGER", nullable: false),
                    HelperId = table.Column<long>(type: "INTEGER", nullable: false),
                    Day = table.Column<int>(type: "INTEGER", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    CutSeconds = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GardenHelps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GardenPlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GuildId = table.Column<long>(type: "INTEGER", nullable: false),
                    UserId = table.Column<long>(type: "INTEGER", nullable: false),
                    Slot = table.Column<int>(type: "INTEGER", nullable: false),
                    TypeKey = table.Column<string>(type: "TEXT", nullable: false),
                    Size = table.Column<int>(type: "INTEGER", nullable: false),
                    CropKey = table.Column<string>(type: "TEXT", nullable: true),
                    SownAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    ReadyAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    Units = table.Column<int>(type: "INTEGER", nullable: false),
                    Sowing = table.Column<int>(type: "INTEGER", nullable: false),
                    Helps = table.Column<int>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GardenPlots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GardenProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    GuildId = table.Column<long>(type: "INTEGER", nullable: false),
                    UserId = table.Column<long>(type: "INTEGER", nullable: false),
                    Xp = table.Column<long>(type: "INTEGER", nullable: false),
                    HelpsGiven = table.Column<long>(type: "INTEGER", nullable: false),
                    Harvests = table.Column<long>(type: "INTEGER", nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GardenProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GardenHelps_GuildId_OwnerId_HelperId_Day",
                table: "GardenHelps",
                columns: new[] { "GuildId", "OwnerId", "HelperId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GardenHelps_PlotId",
                table: "GardenHelps",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_GardenPlots_GuildId_UserId_Slot",
                table: "GardenPlots",
                columns: new[] { "GuildId", "UserId", "Slot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GardenProfiles_GuildId_UserId",
                table: "GardenProfiles",
                columns: new[] { "GuildId", "UserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GardenHelps");

            migrationBuilder.DropTable(
                name: "GardenPlots");

            migrationBuilder.DropTable(
                name: "GardenProfiles");
        }
    }
}
