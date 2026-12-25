/*
  Ashkan Pharmacy - Phase 4 SQL Server upgrade
  Run against the existing Ashkan Pharmacy database.
  Safe to re-run: checks columns/tables/indexes before creating them.
*/
IF COL_LENGTH('dbo.Orders', 'DiscountAmount') IS NULL
    ALTER TABLE dbo.Orders ADD DiscountAmount decimal(18,2) NOT NULL CONSTRAINT DF_Orders_DiscountAmount DEFAULT(0);
IF COL_LENGTH('dbo.Orders', 'CouponCode') IS NULL
    ALTER TABLE dbo.Orders ADD CouponCode nvarchar(40) NULL;
IF COL_LENGTH('dbo.Orders', 'PaymentMethod') IS NULL
    ALTER TABLE dbo.Orders ADD PaymentMethod nvarchar(40) NOT NULL CONSTRAINT DF_Orders_PaymentMethod DEFAULT(N'CashOnDelivery');

IF OBJECT_ID('dbo.Coupons', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Coupons (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Coupons PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Coupons_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
        Code nvarchar(40) NOT NULL,
        DiscountType nvarchar(20) NOT NULL,
        DiscountValue decimal(18,2) NOT NULL,
        MaximumDiscount decimal(18,2) NULL,
        MinimumOrderAmount decimal(18,2) NOT NULL CONSTRAINT DF_Coupons_MinimumOrderAmount DEFAULT(0),
        UsageLimit int NULL,
        UsageCount int NOT NULL CONSTRAINT DF_Coupons_UsageCount DEFAULT(0),
        StartsAtUtc datetime2 NULL,
        ExpiresAtUtc datetime2 NULL,
        IsActive bit NOT NULL CONSTRAINT DF_Coupons_IsActive DEFAULT(1)
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Coupons_Code' AND object_id=OBJECT_ID('dbo.Coupons'))
    CREATE UNIQUE INDEX IX_Coupons_Code ON dbo.Coupons(Code);

IF OBJECT_ID('dbo.CustomerAddresses', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerAddresses (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerAddresses PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_CustomerAddresses_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
        UserId nvarchar(450) NOT NULL,
        Title nvarchar(100) NOT NULL,
        RecipientName nvarchar(120) NOT NULL,
        PhoneNumber nvarchar(30) NOT NULL,
        Country nvarchar(100) NOT NULL,
        Province nvarchar(100) NOT NULL,
        City nvarchar(100) NOT NULL,
        PostalCode nvarchar(30) NOT NULL,
        AddressLine nvarchar(1000) NOT NULL,
        IsDefault bit NOT NULL CONSTRAINT DF_CustomerAddresses_IsDefault DEFAULT(0),
        CONSTRAINT FK_CustomerAddresses_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_CustomerAddresses_UserId_IsDefault' AND object_id=OBJECT_ID('dbo.CustomerAddresses'))
    CREATE INDEX IX_CustomerAddresses_UserId_IsDefault ON dbo.CustomerAddresses(UserId, IsDefault);

IF OBJECT_ID('dbo.WishlistItems', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.WishlistItems (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_WishlistItems PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_WishlistItems_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
        UserId nvarchar(450) NOT NULL,
        ProductId int NOT NULL,
        CONSTRAINT FK_WishlistItems_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
        CONSTRAINT FK_WishlistItems_Products_ProductId FOREIGN KEY(ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_WishlistItems_UserId_ProductId' AND object_id=OBJECT_ID('dbo.WishlistItems'))
    CREATE UNIQUE INDEX IX_WishlistItems_UserId_ProductId ON dbo.WishlistItems(UserId, ProductId);

IF OBJECT_ID('dbo.CustomerNotifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CustomerNotifications (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_CustomerNotifications PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_CustomerNotifications_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
        UserId nvarchar(450) NOT NULL,
        Title nvarchar(160) NOT NULL,
        Message nvarchar(1000) NOT NULL,
        Type nvarchar(40) NOT NULL,
        IsRead bit NOT NULL CONSTRAINT DF_CustomerNotifications_IsRead DEFAULT(0),
        RelatedOrderId int NULL,
        CONSTRAINT FK_CustomerNotifications_AspNetUsers_UserId FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
        CONSTRAINT FK_CustomerNotifications_Orders_RelatedOrderId FOREIGN KEY(RelatedOrderId) REFERENCES dbo.Orders(Id) ON DELETE SET NULL
    );
END;
IF OBJECT_ID('dbo.PaymentTransactions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentTransactions (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PaymentTransactions PRIMARY KEY,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PaymentTransactions_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
        OrderId int NOT NULL,
        Provider nvarchar(60) NOT NULL,
        Status nvarchar(40) NOT NULL,
        Amount decimal(18,2) NOT NULL,
        ProviderReference nvarchar(200) NULL,
        CONSTRAINT FK_PaymentTransactions_Orders_OrderId FOREIGN KEY(OrderId) REFERENCES dbo.Orders(Id) ON DELETE CASCADE
    );
END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_CustomerNotifications_UserId_CreatedAtUtc' AND object_id=OBJECT_ID('dbo.CustomerNotifications'))
    CREATE INDEX IX_CustomerNotifications_UserId_CreatedAtUtc ON dbo.CustomerNotifications(UserId, CreatedAtUtc DESC);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_PaymentTransactions_OrderId' AND object_id=OBJECT_ID('dbo.PaymentTransactions'))
    CREATE INDEX IX_PaymentTransactions_OrderId ON dbo.PaymentTransactions(OrderId);
