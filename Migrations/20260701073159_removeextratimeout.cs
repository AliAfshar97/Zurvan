using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zurvan.Migrations
{
    /// <inheritdoc />
    public partial class removeextratimeout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeOut",
                table: "Operations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimeOut",
                table: "Operations",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }
    }
}
