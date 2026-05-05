using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class OperationParameterRemoveScheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OperationParameters_OperationParameterSchema_SchemaId",
                table: "OperationParameters");

            migrationBuilder.DropIndex(
                name: "IX_OperationParameters_SchemaId",
                table: "OperationParameters");

            migrationBuilder.DropColumn(
                name: "SchemaId",
                table: "OperationParameters");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "OperationParameters",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "DefaultValue",
                table: "OperationParameters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Format",
                table: "OperationParameters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "OperationParameters",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultValue",
                table: "OperationParameters");

            migrationBuilder.DropColumn(
                name: "Format",
                table: "OperationParameters");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "OperationParameters");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "OperationParameters",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SchemaId",
                table: "OperationParameters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OperationParameters_SchemaId",
                table: "OperationParameters",
                column: "SchemaId");

            migrationBuilder.AddForeignKey(
                name: "FK_OperationParameters_OperationParameterSchema_SchemaId",
                table: "OperationParameters",
                column: "SchemaId",
                principalTable: "OperationParameterSchema",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
