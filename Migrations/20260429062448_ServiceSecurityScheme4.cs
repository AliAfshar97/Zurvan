using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class ServiceSecurityScheme4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ServiceSecuritySchemeId",
                table: "Services",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Services_ServiceSecuritySchemeId",
                table: "Services",
                column: "ServiceSecuritySchemeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Services_ServiceSecuritySchemes_ServiceSecuritySchemeId",
                table: "Services",
                column: "ServiceSecuritySchemeId",
                principalTable: "ServiceSecuritySchemes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Services_ServiceSecuritySchemes_ServiceSecuritySchemeId",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Services_ServiceSecuritySchemeId",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ServiceSecuritySchemeId",
                table: "Services");
        }
    }
}
