using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QueeProject.Migrations
{
    /// <inheritdoc />
    public partial class condition_on_close_counter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CounterId",
                table: "ServiceAlerts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsApproved",
                table: "ServiceAlerts",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsProcessed",
                table: "ServiceAlerts",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CounterId",
                table: "ServiceAlerts");

            migrationBuilder.DropColumn(
                name: "IsApproved",
                table: "ServiceAlerts");

            migrationBuilder.DropColumn(
                name: "IsProcessed",
                table: "ServiceAlerts");
        }
    }
}
