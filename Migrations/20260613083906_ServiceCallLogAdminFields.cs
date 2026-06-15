using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class ServiceCallLogAdminFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.ServiceCallLogs', 'UserName') IS NULL
                    ALTER TABLE [dbo].[ServiceCallLogs] ADD [UserName] nvarchar(256) NULL;

                IF COL_LENGTH('dbo.ServiceCallLogs', 'IpAddress') IS NULL
                    ALTER TABLE [dbo].[ServiceCallLogs] ADD [IpAddress] nvarchar(64) NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.ServiceCallLogs', 'UserName') IS NOT NULL
                    ALTER TABLE [dbo].[ServiceCallLogs] DROP COLUMN [UserName];

                IF COL_LENGTH('dbo.ServiceCallLogs', 'IpAddress') IS NOT NULL
                    ALTER TABLE [dbo].[ServiceCallLogs] DROP COLUMN [IpAddress];
                """);
        }
    }
}
