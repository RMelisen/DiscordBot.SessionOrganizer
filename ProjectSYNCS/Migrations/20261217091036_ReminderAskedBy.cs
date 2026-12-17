using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectSYNCS.Migrations
{
    /// <inheritdoc />
    public partial class ReminderAskedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AskedById",
                table: "PersonalReminders",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "IX_PersonalReminders_AskedById_Sent",
                table: "PersonalReminders",
                columns: new[] { "AskedById", "Sent" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PersonalReminders_AskedById_Sent",
                table: "PersonalReminders");

            migrationBuilder.DropColumn(
                name: "AskedById",
                table: "PersonalReminders");
        }
    }
}
