/* READ-ONLY diagnostics. Run against a restored copy or with DBA approval. */
SET NOCOUNT ON;
SELECT DB_NAME() AS DatabaseName, SYSDATETIMEOFFSET() AS CheckedAt;
SELECT CASE WHEN OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL THEN 0 ELSE 1 END AS HasEfMigrationsHistory;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
    SELECT MigrationId, ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT s.name AS SchemaName, t.name AS TableName
FROM sys.tables AS t JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.name IN (N'AspNetUsers',N'AspNetRoles',N'Categories',N'Products',N'Orders',N'OrderItems',N'Prescriptions',N'Warehouses',N'InventoryBatches',N'FinancialAccounts',N'JournalEntries',N'Employees',N'PayrollRuns',N'SalesReturns',N'AuditEvents')
ORDER BY s.name, t.name;
/* This report is not proof of model equivalence. Compare every column, index, FK,
   default, precision, nullability and Identity table against the generated migration. */
