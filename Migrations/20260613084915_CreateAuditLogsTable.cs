using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class CreateAuditLogsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[dbo].[AuditLogs]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[AuditLogs] (
                        [Id] bigint NOT NULL IDENTITY,
                        [EntityType] nvarchar(128) NOT NULL,
                        [EntityId] nvarchar(64) NOT NULL,
                        [Action] nvarchar(16) NOT NULL,
                        [UserId] int NULL,
                        [UserName] nvarchar(256) NULL,
                        [AccessBy] nvarchar(32) NULL,
                        [Changes] nvarchar(max) NULL,
                        [OccurredAt] datetime2 NOT NULL,
                        [IpAddress] nvarchar(64) NULL,
                        [CorrelationId] nvarchar(64) NULL,
                        [Source] nvarchar(32) NULL,
                        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
                    );
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_AuditLogs_EntityType_EntityId'
                      AND object_id = OBJECT_ID(N'[dbo].[AuditLogs]'))
                BEGIN
                    CREATE INDEX [IX_AuditLogs_EntityType_EntityId]
                        ON [dbo].[AuditLogs] ([EntityType], [EntityId]);
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_AuditLogs_OccurredAt'
                      AND object_id = OBJECT_ID(N'[dbo].[AuditLogs]'))
                BEGIN
                    CREATE INDEX [IX_AuditLogs_OccurredAt]
                        ON [dbo].[AuditLogs] ([OccurredAt]);
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_AuditLogs_UserId'
                      AND object_id = OBJECT_ID(N'[dbo].[AuditLogs]'))
                BEGIN
                    CREATE INDEX [IX_AuditLogs_UserId]
                        ON [dbo].[AuditLogs] ([UserId]);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogs");
        }
    }
}
