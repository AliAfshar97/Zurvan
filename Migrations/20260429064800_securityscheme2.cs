using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class securityscheme2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Name",
                table: "ServiceSecuritySchemes");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ServiceSecuritySchemes");

            migrationBuilder.AddColumn<int>(
                name: "SecuritySchemeId",
                table: "ServiceSecuritySchemes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SecuritySchemes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Handler = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecuritySchemes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceSecuritySchemes_SecuritySchemeId",
                table: "ServiceSecuritySchemes",
                column: "SecuritySchemeId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceSecuritySchemes_SecuritySchemes_SecuritySchemeId",
                table: "ServiceSecuritySchemes",
                column: "SecuritySchemeId",
                principalTable: "SecuritySchemes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceSecuritySchemes_SecuritySchemes_SecuritySchemeId",
                table: "ServiceSecuritySchemes");

            migrationBuilder.DropTable(
                name: "SecuritySchemes");

            migrationBuilder.DropIndex(
                name: "IX_ServiceSecuritySchemes_SecuritySchemeId",
                table: "ServiceSecuritySchemes");

            migrationBuilder.DropColumn(
                name: "SecuritySchemeId",
                table: "ServiceSecuritySchemes");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "ServiceSecuritySchemes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "ServiceSecuritySchemes",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
