/* Ashkan Pharmacy Phase 7 - SQL Server upgrade. Run after phase4, phase5 and phase6 scripts. */
IF OBJECT_ID(N'dbo.TaxProfiles', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.TaxProfiles (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TaxProfiles PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_TaxProfiles_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  Name nvarchar(100) NOT NULL, RatePercent decimal(6,3) NOT NULL,
  IsDefault bit NOT NULL CONSTRAINT DF_TaxProfiles_IsDefault DEFAULT 0,
  IsActive bit NOT NULL CONSTRAINT DF_TaxProfiles_IsActive DEFAULT 1,
  CONSTRAINT CK_TaxProfiles_Rate CHECK (RatePercent >= 0 AND RatePercent <= 100)
 );
END;
IF NOT EXISTS (SELECT 1 FROM dbo.TaxProfiles)
 INSERT dbo.TaxProfiles(Name,RatePercent,IsDefault,IsActive) VALUES(N'VAT - configure per jurisdiction',0,1,1);

IF OBJECT_ID(N'dbo.Employees', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.Employees (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Employees PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_Employees_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  EmployeeNumber nvarchar(40) NOT NULL, FullName nvarchar(200) NOT NULL,
  Email nvarchar(256) NULL, JobTitle nvarchar(160) NULL,
  BaseSalary decimal(18,2) NOT NULL, IsActive bit NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT 1,
  CONSTRAINT CK_Employees_BaseSalary CHECK (BaseSalary >= 0)
 );
 CREATE UNIQUE INDEX IX_Employees_EmployeeNumber ON dbo.Employees(EmployeeNumber);
END;
IF OBJECT_ID(N'dbo.PayrollRuns', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.PayrollRuns (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PayrollRuns PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PayrollRuns_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  Period nvarchar(7) NOT NULL, PaymentDateUtc datetime2 NOT NULL,
  Status nvarchar(20) NOT NULL, TotalGross decimal(18,2) NOT NULL,
  TotalDeductions decimal(18,2) NOT NULL, TotalNet decimal(18,2) NOT NULL,
  JournalEntryId int NULL
 );
 CREATE UNIQUE INDEX IX_PayrollRuns_Period ON dbo.PayrollRuns(Period);
END;
IF OBJECT_ID(N'dbo.PayrollLines', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.PayrollLines (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PayrollLines PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_PayrollLines_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  PayrollRunId int NOT NULL, EmployeeId int NOT NULL,
  GrossAmount decimal(18,2) NOT NULL, Deductions decimal(18,2) NOT NULL,
  NetAmount decimal(18,2) NOT NULL, Note nvarchar(500) NULL,
  CONSTRAINT FK_PayrollLines_PayrollRuns FOREIGN KEY(PayrollRunId) REFERENCES dbo.PayrollRuns(Id) ON DELETE CASCADE,
  CONSTRAINT FK_PayrollLines_Employees FOREIGN KEY(EmployeeId) REFERENCES dbo.Employees(Id),
  CONSTRAINT CK_PayrollLines_Amounts CHECK(GrossAmount >= 0 AND Deductions >= 0 AND Deductions <= GrossAmount AND NetAmount = GrossAmount - Deductions)
 );
END;
IF OBJECT_ID(N'dbo.BankStatementLines', N'U') IS NULL
BEGIN
 CREATE TABLE dbo.BankStatementLines (
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_BankStatementLines PRIMARY KEY,
  CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_BankStatementLines_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
  FinancialAccountId int NOT NULL, TransactionDateUtc datetime2 NOT NULL,
  Description nvarchar(500) NOT NULL, ExternalReference nvarchar(120) NOT NULL,
  Amount decimal(18,2) NOT NULL, IsReconciled bit NOT NULL CONSTRAINT DF_BankStatementLines_IsReconciled DEFAULT 0,
  JournalEntryId int NULL, ReconciledAtUtc datetime2 NULL,
  CONSTRAINT FK_BankStatementLines_Accounts FOREIGN KEY(FinancialAccountId) REFERENCES dbo.FinancialAccounts(Id),
  CONSTRAINT FK_BankStatementLines_JournalEntries FOREIGN KEY(JournalEntryId) REFERENCES dbo.JournalEntries(Id),
  CONSTRAINT CK_BankStatementLines_Amount CHECK(Amount <> 0)
 );
 CREATE UNIQUE INDEX IX_BankStatementLines_Account_Reference ON dbo.BankStatementLines(FinancialAccountId,ExternalReference);
END;

/* Ensure required payroll ledger accounts exist. */
IF NOT EXISTS(SELECT 1 FROM dbo.FinancialAccounts WHERE Code='EXP-PAYROLL') INSERT dbo.FinancialAccounts(Code,Name,AccountType,IsSystem,IsActive,CreatedAtUtc) VALUES('EXP-PAYROLL',N'هزینه حقوق و دستمزد','Expense',1,1,SYSUTCDATETIME());
IF NOT EXISTS(SELECT 1 FROM dbo.FinancialAccounts WHERE Code='PAYROLL-PAYABLE') INSERT dbo.FinancialAccounts(Code,Name,AccountType,IsSystem,IsActive,CreatedAtUtc) VALUES('PAYROLL-PAYABLE',N'حقوق پرداختنی','Liability',1,1,SYSUTCDATETIME());
IF NOT EXISTS(SELECT 1 FROM dbo.FinancialAccounts WHERE Code='PAYROLL-DEDUCTIONS') INSERT dbo.FinancialAccounts(Code,Name,AccountType,IsSystem,IsActive,CreatedAtUtc) VALUES('PAYROLL-DEDUCTIONS',N'کسورات حقوق پرداختنی','Liability',1,1,SYSUTCDATETIME());
