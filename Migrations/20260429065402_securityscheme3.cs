using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class securityscheme3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "SecuritySchemes");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "SecuritySchemes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "SecuritySchemes");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "SecuritySchemes",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
