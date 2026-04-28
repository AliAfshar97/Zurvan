using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class init13 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserSubscriptions_SubscriptionSchemas_SubscriptionId",
                table: "UserSubscriptions");

            migrationBuilder.RenameColumn(
                name: "SubscriptionId",
                table: "UserSubscriptions",
                newName: "SubscriptionSchemaId");

            migrationBuilder.RenameIndex(
                name: "IX_UserSubscriptions_SubscriptionId",
                table: "UserSubscriptions",
                newName: "IX_UserSubscriptions_SubscriptionSchemaId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserSubscriptions_SubscriptionSchemas_SubscriptionSchemaId",
                table: "UserSubscriptions",
                column: "SubscriptionSchemaId",
                principalTable: "SubscriptionSchemas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserSubscriptions_SubscriptionSchemas_SubscriptionSchemaId",
                table: "UserSubscriptions");

            migrationBuilder.RenameColumn(
                name: "SubscriptionSchemaId",
                table: "UserSubscriptions",
                newName: "SubscriptionId");

            migrationBuilder.RenameIndex(
                name: "IX_UserSubscriptions_SubscriptionSchemaId",
                table: "UserSubscriptions",
                newName: "IX_UserSubscriptions_SubscriptionId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserSubscriptions_SubscriptionSchemas_SubscriptionId",
                table: "UserSubscriptions",
                column: "SubscriptionId",
                principalTable: "SubscriptionSchemas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
