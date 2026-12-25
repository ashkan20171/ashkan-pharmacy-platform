/* Ashkan Pharmacy Phase 8 - SQL Server upgrade
   Run after phase4, phase5, phase6 and phase7 upgrade scripts.
   Back up the database before applying. Idempotent for existing Phase 7 databases.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.FifoCostLayers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FifoCostLayers (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_FifoCostLayers PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        ProductId int NOT NULL,
        WarehouseId int NOT NULL,
        BatchId int NULL,
        SourceReference nvarchar(max) NOT NULL,
        OriginalQuantity int NOT NULL,
        RemainingQuantity int NOT NULL,
        UnitCost decimal(18,2) NOT NULL,
        ExpiryDate date NULL
    );
    CREATE INDEX IX_FifoCostLayers_ProductId_WarehouseId_CreatedAtUtc ON dbo.FifoCostLayers(ProductId, WarehouseId, CreatedAtUtc);
    CREATE INDEX IX_FifoCostLayers_BatchId ON dbo.FifoCostLayers(BatchId);
END;

IF OBJECT_ID(N'dbo.SaleCostAllocations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SaleCostAllocations (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SaleCostAllocations PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        OrderId int NOT NULL,
        OrderItemId int NOT NULL,
        ProductId int NOT NULL,
        CostLayerId int NULL,
        Quantity int NOT NULL,
        UnitCost decimal(18,2) NOT NULL,
        CostEstimated bit NOT NULL
    );
    CREATE INDEX IX_SaleCostAllocations_OrderId ON dbo.SaleCostAllocations(OrderId);
    CREATE INDEX IX_SaleCostAllocations_OrderItemId ON dbo.SaleCostAllocations(OrderItemId);
END;

IF OBJECT_ID(N'dbo.SalesReturns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesReturns (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SalesReturns PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        ReturnNumber nvarchar(450) NOT NULL,
        OrderId int NOT NULL,
        UserId nvarchar(450) NOT NULL,
        Status nvarchar(max) NOT NULL,
        Reason nvarchar(max) NOT NULL,
        RefundAmount decimal(18,2) NOT NULL,
        ProcessedAtUtc datetime2 NULL,
        ProcessedByUserId nvarchar(max) NULL
    );
    CREATE UNIQUE INDEX IX_SalesReturns_ReturnNumber ON dbo.SalesReturns(ReturnNumber);
    CREATE INDEX IX_SalesReturns_OrderId ON dbo.SalesReturns(OrderId);
END;

IF OBJECT_ID(N'dbo.SalesReturnLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SalesReturnLines (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SalesReturnLines PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        SalesReturnId int NOT NULL,
        OrderItemId int NOT NULL,
        ProductId int NOT NULL,
        Quantity int NOT NULL,
        UnitRefund decimal(18,2) NOT NULL,
        CONSTRAINT FK_SalesReturnLines_SalesReturns_SalesReturnId FOREIGN KEY(SalesReturnId) REFERENCES dbo.SalesReturns(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_SalesReturnLines_SalesReturnId ON dbo.SalesReturnLines(SalesReturnId);
    CREATE INDEX IX_SalesReturnLines_OrderItemId ON dbo.SalesReturnLines(OrderItemId);
END;

IF OBJECT_ID(N'dbo.AuditEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditEvents (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditEvents PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL,
        ActorUserId nvarchar(450) NOT NULL,
        Action nvarchar(80) NOT NULL,
        EntityType nvarchar(80) NOT NULL,
        EntityId nvarchar(100) NOT NULL,
        Details nvarchar(2000) NULL,
        IpAddress nvarchar(64) NULL
    );
    CREATE INDEX IX_AuditEvents_ActorUserId_CreatedAtUtc ON dbo.AuditEvents(ActorUserId, CreatedAtUtc);
END;

IF OBJECT_ID(N'dbo.Warehouses', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Warehouses WHERE Code=N'RETURNS-QUARANTINE')
    INSERT dbo.Warehouses(Name, Code, Address, IsActive, CreatedAtUtc)
    VALUES(N'قرنطینه مرجوعی', N'RETURNS-QUARANTINE', N'محل نگهداری اقلام مرجوعی تا زمان بازرسی', 1, SYSUTCDATETIME());

COMMIT TRANSACTION;
