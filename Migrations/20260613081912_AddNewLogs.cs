using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EsbOne.Migrations
{
    /// <inheritdoc />
    public partial class AddNewLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[dbo].[ServiceCallDailySummaries]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[ServiceCallDailySummaries] (
                        [Id] bigint NOT NULL IDENTITY,
                        [UserId] int NOT NULL,
                        [ServiceId] int NULL,
                        [Date] date NOT NULL,
                        [TotalCalls] int NOT NULL,
                        [SuccessCount] int NOT NULL,
                        [FailCount] int NOT NULL,
                        [AvgElapsedMs] int NOT NULL,
                        [MaxElapsedMs] bigint NOT NULL,
                        CONSTRAINT [PK_ServiceCallDailySummaries] PRIMARY KEY ([Id])
                    );
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_ServiceCallDailySummaries_UserId_Date'
                      AND object_id = OBJECT_ID(N'[dbo].[ServiceCallDailySummaries]'))
                BEGIN
                    CREATE INDEX [IX_ServiceCallDailySummaries_UserId_Date]
                        ON [dbo].[ServiceCallDailySummaries] ([UserId], [Date]);
                END

                IF EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_ServiceCallDailySummaries_UserId_ServiceId_Date'
                      AND object_id = OBJECT_ID(N'[dbo].[ServiceCallDailySummaries]'))
                BEGIN
                    DROP INDEX [IX_ServiceCallDailySummaries_UserId_ServiceId_Date]
                        ON [dbo].[ServiceCallDailySummaries];
                END

                IF OBJECT_ID(N'[dbo].[ServiceCallDailySummaries]', N'U') IS NOT NULL
                   AND NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_ServiceCallDailySummaries_UserId_ServiceId_Date'
                      AND object_id = OBJECT_ID(N'[dbo].[ServiceCallDailySummaries]'))
                BEGIN
                    CREATE UNIQUE INDEX [IX_ServiceCallDailySummaries_UserId_ServiceId_Date]
                        ON [dbo].[ServiceCallDailySummaries] ([UserId], [ServiceId], [Date])
                        WHERE [ServiceId] IS NOT NULL;
                END

                IF OBJECT_ID(N'[dbo].[ServiceCallLogs]', N'U') IS NULL
                BEGIN
                    CREATE TABLE [dbo].[ServiceCallLogs] (
                        [Id] bigint NOT NULL IDENTITY,
                        [UserId] int NOT NULL,
                        [ServiceId] int NULL,
                        [ServiceName] nvarchar(128) NULL,
                        [ServiceVersion] nvarchar(32) NULL,
                        [OperationId] int NULL,
                        [EndpointPath] nvarchar(512) NULL,
                        [Method] nvarchar(16) NOT NULL,
                        [Path] nvarchar(1024) NOT NULL,
                        [StatusCode] int NOT NULL,
                        [Outcome] nvarchar(16) NOT NULL,
                        [ElapsedMs] bigint NOT NULL,
                        [AccessBy] nvarchar(32) NULL,
                        [CorrelationId] nvarchar(64) NULL,
                        [OccurredAt] datetime2 NOT NULL,
                        CONSTRAINT [PK_ServiceCallLogs] PRIMARY KEY ([Id])
                    );
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_ServiceCallLogs_CorrelationId'
                      AND object_id = OBJECT_ID(N'[dbo].[ServiceCallLogs]'))
                BEGIN
                    CREATE INDEX [IX_ServiceCallLogs_CorrelationId]
                        ON [dbo].[ServiceCallLogs] ([CorrelationId]);
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_ServiceCallLogs_UserId_OccurredAt'
                      AND object_id = OBJECT_ID(N'[dbo].[ServiceCallLogs]'))
                BEGIN
                    CREATE INDEX [IX_ServiceCallLogs_UserId_OccurredAt]
                        ON [dbo].[ServiceCallLogs] ([UserId], [OccurredAt]);
                END

                IF NOT EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = N'IX_ServiceCallLogs_UserId_ServiceId'
                      AND object_id = OBJECT_ID(N'[dbo].[ServiceCallLogs]'))
                BEGIN
                    CREATE INDEX [IX_ServiceCallLogs_UserId_ServiceId]
                        ON [dbo].[ServiceCallLogs] ([UserId], [ServiceId]);
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceCallLogs");

            migrationBuilder.DropTable(
                name: "ServiceCallDailySummaries");
        }
    }
}
