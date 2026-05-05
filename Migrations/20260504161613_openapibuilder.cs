using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class openapibuilder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Tag",
                table: "Services",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Summary",
                table: "ServiceEndpoints",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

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

            migrationBuilder.CreateTable(
                name: "EndpointParameters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    In = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SchemaId = table.Column<int>(type: "int", nullable: false),
                    ServiceEndpointId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EndpointParameters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EndpointParameters_EndpointParametersSchema_SchemaId",
                        column: x => x.SchemaId,
                        principalTable: "EndpointParametersSchema",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EndpointParameters_ServiceEndpoints_ServiceEndpointId",
                        column: x => x.ServiceEndpointId,
                        principalTable: "ServiceEndpoints",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_EndpointParameters_SchemaId",
                table: "EndpointParameters",
                column: "SchemaId");

            migrationBuilder.CreateIndex(
                name: "IX_EndpointParameters_ServiceEndpointId",
                table: "EndpointParameters",
                column: "ServiceEndpointId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EndpointParameters");

            migrationBuilder.DropTable(
                name: "EndpointParametersSchema");

            migrationBuilder.DropColumn(
                name: "Tag",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Summary",
                table: "ServiceEndpoints");
        }
    }
}
