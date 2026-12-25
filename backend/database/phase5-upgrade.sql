/* Ashkan Pharmacy - Phase 5 SQL Server upgrade. Run after phase4-upgrade.sql. */
IF OBJECT_ID('dbo.Warehouses','U') IS NULL
BEGIN
 CREATE TABLE dbo.Warehouses (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Warehouses PRIMARY KEY, Name nvarchar(200) NOT NULL, Code nvarchar(40) NOT NULL, Address nvarchar(1000) NULL, IsActive bit NOT NULL CONSTRAINT DF_Warehouses_IsActive DEFAULT(1), CreatedAtUtc datetime2 NOT NULL);
 CREATE UNIQUE INDEX IX_Warehouses_Code ON dbo.Warehouses(Code);
END;
IF OBJECT_ID('dbo.Suppliers','U') IS NULL
 CREATE TABLE dbo.Suppliers (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY, Name nvarchar(200) NOT NULL, ContactName nvarchar(160) NULL, Phone nvarchar(40) NULL, Email nvarchar(200) NULL, Address nvarchar(1000) NULL, TaxNumber nvarchar(80) NULL, IsActive bit NOT NULL CONSTRAINT DF_Suppliers_IsActive DEFAULT(1), CreatedAtUtc datetime2 NOT NULL);
IF OBJECT_ID('dbo.InventoryBatches','U') IS NULL
BEGIN
 CREATE TABLE dbo.InventoryBatches (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventoryBatches PRIMARY KEY, ProductId int NOT NULL, WarehouseId int NOT NULL, BatchNumber nvarchar(100) NOT NULL, ExpiryDate date NULL, Quantity int NOT NULL, UnitCost decimal(18,2) NOT NULL, Notes nvarchar(1000) NULL, CreatedAtUtc datetime2 NOT NULL, CONSTRAINT FK_InventoryBatches_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id), CONSTRAINT FK_InventoryBatches_Warehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.Warehouses(Id));
 CREATE UNIQUE INDEX IX_InventoryBatches_ProductId_WarehouseId_BatchNumber ON dbo.InventoryBatches(ProductId,WarehouseId,BatchNumber);
END;
IF OBJECT_ID('dbo.StockMovements','U') IS NULL
 CREATE TABLE dbo.StockMovements (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_StockMovements PRIMARY KEY, ProductId int NOT NULL, WarehouseId int NOT NULL, BatchId int NULL, QuantityChange int NOT NULL, MovementType nvarchar(40) NOT NULL, Reference nvarchar(100) NULL, Notes nvarchar(1000) NULL, ActorUserId nvarchar(450) NOT NULL, CreatedAtUtc datetime2 NOT NULL, CONSTRAINT FK_StockMovements_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id), CONSTRAINT FK_StockMovements_Warehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.Warehouses(Id), CONSTRAINT FK_StockMovements_InventoryBatches FOREIGN KEY(BatchId) REFERENCES dbo.InventoryBatches(Id));
IF OBJECT_ID('dbo.PurchaseOrders','U') IS NULL
BEGIN
 CREATE TABLE dbo.PurchaseOrders (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PurchaseOrders PRIMARY KEY, PurchaseNumber nvarchar(60) NOT NULL, SupplierId int NOT NULL, WarehouseId int NOT NULL, Status nvarchar(30) NOT NULL, TotalAmount decimal(18,2) NOT NULL, Notes nvarchar(1000) NULL, ReceivedAtUtc datetime2 NULL, CreatedAtUtc datetime2 NOT NULL, CONSTRAINT FK_PurchaseOrders_Suppliers FOREIGN KEY(SupplierId) REFERENCES dbo.Suppliers(Id), CONSTRAINT FK_PurchaseOrders_Warehouses FOREIGN KEY(WarehouseId) REFERENCES dbo.Warehouses(Id));
 CREATE UNIQUE INDEX IX_PurchaseOrders_PurchaseNumber ON dbo.PurchaseOrders(PurchaseNumber);
END;
IF OBJECT_ID('dbo.PurchaseOrderLines','U') IS NULL
 CREATE TABLE dbo.PurchaseOrderLines (Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PurchaseOrderLines PRIMARY KEY, PurchaseOrderId int NOT NULL, ProductId int NOT NULL, Quantity int NOT NULL, UnitCost decimal(18,2) NOT NULL, BatchNumber nvarchar(100) NOT NULL, ExpiryDate date NULL, CreatedAtUtc datetime2 NOT NULL, CONSTRAINT FK_PurchaseOrderLines_PurchaseOrders FOREIGN KEY(PurchaseOrderId) REFERENCES dbo.PurchaseOrders(Id) ON DELETE CASCADE, CONSTRAINT FK_PurchaseOrderLines_Products FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id));
IF NOT EXISTS (SELECT 1 FROM dbo.Warehouses WHERE Code='MAIN')
 INSERT dbo.Warehouses(Name,Code,Address,IsActive,CreatedAtUtc) VALUES(N'انبار اصلی','MAIN',NULL,1,SYSUTCDATETIME());
GO
