using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QueeProject.Migrations
{
    /// <inheritdoc />
    public partial class Add_Agent_Reclamation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedByName",
                table: "ServiceAlerts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreatedByUserId",
                table: "ServiceAlerts",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedByName",
                table: "ServiceAlerts");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "ServiceAlerts");
        }
    }
}
