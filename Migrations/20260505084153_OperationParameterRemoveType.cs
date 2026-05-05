using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class OperationParameterRemoveType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                table: "OperationParameters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "OperationParameters",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
