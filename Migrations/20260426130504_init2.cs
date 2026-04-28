using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class init2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TargetUrl",
                table: "ServiceEndpoints",
                newName: "Headers");

            migrationBuilder.AddColumn<string>(
                name: "TargetUrl",
                table: "Services",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Body",
                table: "ServiceEndpoints",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TargetUrl",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Body",
                table: "ServiceEndpoints");

            migrationBuilder.RenameColumn(
                name: "Headers",
                table: "ServiceEndpoints",
                newName: "TargetUrl");
        }
    }
}
