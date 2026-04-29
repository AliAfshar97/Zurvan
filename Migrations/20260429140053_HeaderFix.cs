using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class HeaderFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "value",
                table: "Headers",
                newName: "Value");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "Headers",
                newName: "Name");

            migrationBuilder.RenameColumn(
                name: "description",
                table: "Headers",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "id",
                table: "Headers",
                newName: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Value",
                table: "Headers",
                newName: "value");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Headers",
                newName: "name");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "Headers",
                newName: "description");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "Headers",
                newName: "id");
        }
    }
}
