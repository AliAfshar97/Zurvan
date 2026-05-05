using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class renameEndpoint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EndpointParameters_ServiceEndpoints_ServiceEndpointId",
                table: "EndpointParameters");

            migrationBuilder.DropForeignKey(
                name: "FK_Headers_ServiceEndpoints_ServiceEndpointId",
                table: "Headers");

            migrationBuilder.RenameColumn(
                name: "ServiceEndpointId",
                table: "Headers",
                newName: "OperationId");

            migrationBuilder.RenameIndex(
                name: "IX_Headers_ServiceEndpointId",
                table: "Headers",
                newName: "IX_Headers_OperationId");

            migrationBuilder.RenameColumn(
                name: "ServiceEndpointId",
                table: "EndpointParameters",
                newName: "OperationId");

            migrationBuilder.RenameIndex(
                name: "IX_EndpointParameters_ServiceEndpointId",
                table: "EndpointParameters",
                newName: "IX_EndpointParameters_OperationId");

            migrationBuilder.AddForeignKey(
                name: "FK_EndpointParameters_ServiceEndpoints_OperationId",
                table: "EndpointParameters",
                column: "OperationId",
                principalTable: "ServiceEndpoints",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Headers_ServiceEndpoints_OperationId",
                table: "Headers",
                column: "OperationId",
                principalTable: "ServiceEndpoints",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EndpointParameters_ServiceEndpoints_OperationId",
                table: "EndpointParameters");

            migrationBuilder.DropForeignKey(
                name: "FK_Headers_ServiceEndpoints_OperationId",
                table: "Headers");

            migrationBuilder.RenameColumn(
                name: "OperationId",
                table: "Headers",
                newName: "ServiceEndpointId");

            migrationBuilder.RenameIndex(
                name: "IX_Headers_OperationId",
                table: "Headers",
                newName: "IX_Headers_ServiceEndpointId");

            migrationBuilder.RenameColumn(
                name: "OperationId",
                table: "EndpointParameters",
                newName: "ServiceEndpointId");

            migrationBuilder.RenameIndex(
                name: "IX_EndpointParameters_OperationId",
                table: "EndpointParameters",
                newName: "IX_EndpointParameters_ServiceEndpointId");

            migrationBuilder.AddForeignKey(
                name: "FK_EndpointParameters_ServiceEndpoints_ServiceEndpointId",
                table: "EndpointParameters",
                column: "ServiceEndpointId",
                principalTable: "ServiceEndpoints",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Headers_ServiceEndpoints_ServiceEndpointId",
                table: "Headers",
                column: "ServiceEndpointId",
                principalTable: "ServiceEndpoints",
                principalColumn: "Id");
        }
    }
}
