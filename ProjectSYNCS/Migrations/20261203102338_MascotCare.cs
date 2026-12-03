using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectSYNCS.Migrations
{
    /// <inheritdoc />
    public partial class MascotCare : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CareRebuilt",
                table: "Plynlings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastTendBathAt",
                table: "Plynlings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastTendMealAt",
                table: "Plynlings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastTendPetAt",
                table: "Plynlings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Unseen",
                table: "PlynlingBadges",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CareRebuilt",
                table: "Plynlings");

            migrationBuilder.DropColumn(
                name: "LastTendBathAt",
                table: "Plynlings");

            migrationBuilder.DropColumn(
                name: "LastTendMealAt",
                table: "Plynlings");

            migrationBuilder.DropColumn(
                name: "LastTendPetAt",
                table: "Plynlings");

            migrationBuilder.DropColumn(
                name: "Unseen",
                table: "PlynlingBadges");
        }
    }
}
