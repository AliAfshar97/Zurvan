using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zurvan.Migrations
{
    /// <inheritdoc />
    public partial class addEndpointTimeout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TimeOut",
                table: "Operations",
                newName: "Timeout");

            migrationBuilder.AddColumn<int>(
                name: "TimeOut",
                table: "Operations",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeOut",
                table: "Operations");

            migrationBuilder.RenameColumn(
                name: "Timeout",
                table: "Operations",
                newName: "TimeOut");
        }
    }
}
