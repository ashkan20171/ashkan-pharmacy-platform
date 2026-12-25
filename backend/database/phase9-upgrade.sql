/*
  Ashkan Pharmacy - Phase 9
  Run after Phase 8 on the existing SQL Server database.
  Back up the database before applying this script.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.AuditEvents', N'U') IS NULL
    THROW 51009, 'AuditEvents table is missing. Apply Phase 8 database upgrade first.', 1;

IF COL_LENGTH(N'dbo.AuditEvents', N'Action') IS NULL
   OR COL_LENGTH(N'dbo.AuditEvents', N'CreatedAtUtc') IS NULL
   OR COL_LENGTH(N'dbo.AuditEvents', N'ActorUserId') IS NULL
   OR COL_LENGTH(N'dbo.AuditEvents', N'IpAddress') IS NULL
    THROW 51010, 'AuditEvents schema is incomplete. Verify Phase 8 upgrade.', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_AuditEvents_Action_CreatedAtUtc'
      AND object_id = OBJECT_ID(N'dbo.AuditEvents')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_AuditEvents_Action_CreatedAtUtc
        ON dbo.AuditEvents(Action, CreatedAtUtc DESC)
        INCLUDE (ActorUserId, EntityType, EntityId, IpAddress);
END;

COMMIT TRANSACTION;
GO
