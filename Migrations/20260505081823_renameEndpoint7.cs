using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class renameEndpoint7 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EndpointParameters_EndpointParametersSchema_SchemaId",
                table: "EndpointParameters");

            migrationBuilder.DropForeignKey(
                name: "FK_EndpointParameters_ServiceEndpoints_OperationId",
                table: "EndpointParameters");

            migrationBuilder.DropForeignKey(
                name: "FK_Headers_ServiceEndpoints_OperationId",
                table: "Headers");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceEndpoints_Services_ServiceId",
                table: "ServiceEndpoints");

            migrationBuilder.DropTable(
                name: "EndpointParametersSchema");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ServiceEndpoints",
                table: "ServiceEndpoints");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EndpointParameters",
                table: "EndpointParameters");

            migrationBuilder.RenameTable(
                name: "ServiceEndpoints",
                newName: "Operations");

            migrationBuilder.RenameTable(
                name: "EndpointParameters",
                newName: "OperationParameters");

            migrationBuilder.RenameIndex(
                name: "IX_ServiceEndpoints_ServiceId",
                table: "Operations",
                newName: "IX_Operations_ServiceId");

            migrationBuilder.RenameIndex(
                name: "IX_EndpointParameters_SchemaId",
                table: "OperationParameters",
                newName: "IX_OperationParameters_SchemaId");

            migrationBuilder.RenameIndex(
                name: "IX_EndpointParameters_OperationId",
                table: "OperationParameters",
                newName: "IX_OperationParameters_OperationId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Operations",
                table: "Operations",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OperationParameters",
                table: "OperationParameters",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "OperationParameterSchema",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperationParameterSchema", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_Headers_Operations_OperationId",
                table: "Headers",
                column: "OperationId",
                principalTable: "Operations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_OperationParameters_OperationParameterSchema_SchemaId",
                table: "OperationParameters",
                column: "SchemaId",
                principalTable: "OperationParameterSchema",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OperationParameters_Operations_OperationId",
                table: "OperationParameters",
                column: "OperationId",
                principalTable: "Operations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Operations_Services_ServiceId",
                table: "Operations",
                column: "ServiceId",
                principalTable: "Services",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Headers_Operations_OperationId",
                table: "Headers");

            migrationBuilder.DropForeignKey(
                name: "FK_OperationParameters_OperationParameterSchema_SchemaId",
                table: "OperationParameters");

            migrationBuilder.DropForeignKey(
                name: "FK_OperationParameters_Operations_OperationId",
                table: "OperationParameters");

            migrationBuilder.DropForeignKey(
                name: "FK_Operations_Services_ServiceId",
                table: "Operations");

            migrationBuilder.DropTable(
                name: "OperationParameterSchema");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Operations",
                table: "Operations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_OperationParameters",
                table: "OperationParameters");

            migrationBuilder.RenameTable(
                name: "Operations",
                newName: "ServiceEndpoints");

            migrationBuilder.RenameTable(
                name: "OperationParameters",
                newName: "EndpointParameters");

            migrationBuilder.RenameIndex(
                name: "IX_Operations_ServiceId",
                table: "ServiceEndpoints",
                newName: "IX_ServiceEndpoints_ServiceId");

            migrationBuilder.RenameIndex(
                name: "IX_OperationParameters_SchemaId",
                table: "EndpointParameters",
                newName: "IX_EndpointParameters_SchemaId");

            migrationBuilder.RenameIndex(
                name: "IX_OperationParameters_OperationId",
                table: "EndpointParameters",
                newName: "IX_EndpointParameters_OperationId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ServiceEndpoints",
                table: "ServiceEndpoints",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EndpointParameters",
                table: "EndpointParameters",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "EndpointParametersSchema",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndpointParametersSchema", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_EndpointParameters_EndpointParametersSchema_SchemaId",
                table: "EndpointParameters",
                column: "SchemaId",
                principalTable: "EndpointParametersSchema",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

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

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceEndpoints_Services_ServiceId",
                table: "ServiceEndpoints",
                column: "ServiceId",
                principalTable: "Services",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
