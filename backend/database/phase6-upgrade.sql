/* Ashkan Pharmacy Phase 6 - SQL Server upgrade. Run after phase4 and phase5 scripts. */
IF OBJECT_ID(N'dbo.FinancialAccounts', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.FinancialAccounts (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_FinancialAccounts PRIMARY KEY,
  Code nvarchar(30) NOT NULL, Name nvarchar(160) NOT NULL, AccountType nvarchar(30) NOT NULL,
  IsSystem bit NOT NULL CONSTRAINT DF_FinancialAccounts_IsSystem DEFAULT(0),
  IsActive bit NOT NULL CONSTRAINT DF_FinancialAccounts_IsActive DEFAULT(1),
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_FinancialAccounts_CreatedAtUtc DEFAULT(SYSUTCDATETIME())
 );
 CREATE UNIQUE INDEX IX_FinancialAccounts_Code ON dbo.FinancialAccounts(Code);
END;
IF OBJECT_ID(N'dbo.JournalEntries', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.JournalEntries (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_JournalEntries PRIMARY KEY,
  EntryNumber nvarchar(40) NOT NULL, EntryDateUtc datetime2 NOT NULL, Description nvarchar(500) NOT NULL,
  SourceType nvarchar(40) NOT NULL, SourceReference nvarchar(100) NULL, CreatedByUserId nvarchar(450) NOT NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_JournalEntries_CreatedAtUtc DEFAULT(SYSUTCDATETIME())
 );
 CREATE UNIQUE INDEX IX_JournalEntries_EntryNumber ON dbo.JournalEntries(EntryNumber);
 CREATE INDEX IX_JournalEntries_EntryDateUtc ON dbo.JournalEntries(EntryDateUtc);
END;
IF OBJECT_ID(N'dbo.JournalLines', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.JournalLines (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_JournalLines PRIMARY KEY,
  JournalEntryId int NOT NULL, FinancialAccountId int NOT NULL,
  Debit decimal(18,2) NOT NULL CONSTRAINT DF_JournalLines_Debit DEFAULT(0),
  Credit decimal(18,2) NOT NULL CONSTRAINT DF_JournalLines_Credit DEFAULT(0), Memo nvarchar(500) NULL,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_JournalLines_CreatedAtUtc DEFAULT(SYSUTCDATETIME()),
  CONSTRAINT FK_JournalLines_JournalEntries FOREIGN KEY(JournalEntryId) REFERENCES dbo.JournalEntries(Id) ON DELETE CASCADE,
  CONSTRAINT FK_JournalLines_FinancialAccounts FOREIGN KEY(FinancialAccountId) REFERENCES dbo.FinancialAccounts(Id),
  CONSTRAINT CK_JournalLines_Positive CHECK ((Debit >= 0 AND Credit >= 0) AND NOT (Debit > 0 AND Credit > 0))
 );
 CREATE INDEX IX_JournalLines_JournalEntryId ON dbo.JournalLines(JournalEntryId);
 CREATE INDEX IX_JournalLines_FinancialAccountId ON dbo.JournalLines(FinancialAccountId);
END;
IF NOT EXISTS(SELECT 1 FROM dbo.FinancialAccounts WHERE Code='CASH')
 INSERT dbo.FinancialAccounts(Code,Name,AccountType,IsSystem,IsActive) VALUES
 ('CASH',N'صندوق','Asset',1,1),('BANK',N'بانک','Asset',1,1),('AR',N'حساب‌های دریافتنی','Asset',1,1),
 ('AP',N'حساب‌های پرداختنی','Liability',1,1),('CAPITAL',N'سرمایه','Equity',1,1),('SALES',N'درآمد فروش','Income',1,1),
 ('EXP-GENERAL',N'هزینه‌های عمومی','Expense',1,1),('PURCHASE',N'بهای خرید کالا','Expense',1,1);
