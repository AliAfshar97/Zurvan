using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class init3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Headers",
                table: "ServiceEndpoints");

            migrationBuilder.CreateTable(
                name: "Headers",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    value = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ServiceEndpointId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Headers", x => x.id);
                    table.ForeignKey(
                        name: "FK_Headers_ServiceEndpoints_ServiceEndpointId",
                        column: x => x.ServiceEndpointId,
                        principalTable: "ServiceEndpoints",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Headers_ServiceEndpointId",
                table: "Headers",
                column: "ServiceEndpointId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Headers");

            migrationBuilder.AddColumn<string>(
                name: "Headers",
                table: "ServiceEndpoints",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
