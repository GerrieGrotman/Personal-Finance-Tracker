-- Chart of accounts, allocations, triage support, and slip lines. Idempotent.
-- Existing category ids stay. One allocation is backfilled per transaction.
IF COL_LENGTH(N'categorisation.Categories', N'AccountGroup') IS NULL
    ALTER TABLE categorisation.Categories ADD AccountGroup NVARCHAR(40) NOT NULL CONSTRAINT DF_categorisation_Categories_Group DEFAULT N'Household';
GO

IF COL_LENGTH(N'categorisation.Categories', N'AccountType') IS NULL
    ALTER TABLE categorisation.Categories ADD AccountType NVARCHAR(20) NOT NULL CONSTRAINT DF_categorisation_Categories_Type DEFAULT N'expense';
GO

IF COL_LENGTH(N'categorisation.Categories', N'CountsInSpending') IS NULL
    ALTER TABLE categorisation.Categories ADD CountsInSpending BIT NOT NULL CONSTRAINT DF_categorisation_Categories_Spending DEFAULT 1;
GO

IF COL_LENGTH(N'categorisation.Categories', N'Farm') IS NULL
    ALTER TABLE categorisation.Categories ADD Farm BIT NOT NULL CONSTRAINT DF_categorisation_Categories_Farm DEFAULT 0;
GO

IF COL_LENGTH(N'categorisation.Categories', N'CapitalGains') IS NULL
    ALTER TABLE categorisation.Categories ADD CapitalGains BIT NOT NULL CONSTRAINT DF_categorisation_Categories_Cgt DEFAULT 0;
GO

IF COL_LENGTH(N'categorisation.Categories', N'Tax') IS NULL
    ALTER TABLE categorisation.Categories ADD Tax BIT NOT NULL CONSTRAINT DF_categorisation_Categories_Tax DEFAULT 0;
GO

UPDATE categorisation.Categories
SET AccountGroup = CASE Bucket
        WHEN N'farm' THEN N'Farm running costs'
        WHEN N'tax' THEN N'Tax'
        WHEN N'employee-ra' THEN N'Employee retirement'
        WHEN N'capital-gain' THEN N'Farm property improvements'
        ELSE N'Household' END,
    AccountType = CASE WHEN Bucket = N'employee-ra' THEN N'transfer' ELSE N'expense' END,
    CountsInSpending = CASE WHEN Bucket IN (N'tax', N'employee-ra', N'capital-gain') THEN 0 ELSE 1 END,
    Farm = CASE WHEN Bucket IN (N'farm', N'capital-gain') THEN 1 ELSE 0 END,
    CapitalGains = CASE WHEN Bucket = N'capital-gain' THEN 1 ELSE 0 END,
    Tax = CASE WHEN Bucket = N'tax' THEN 1 ELSE 0 END
WHERE AccountGroup = N'Household' AND Bucket <> N'';
GO

IF NOT EXISTS (SELECT 1 FROM categorisation.Categories WHERE Id = '00000000-0000-0000-0000-0000000000a1')
    INSERT INTO categorisation.Categories (Id, Name, Bucket, AccountGroup, AccountType, CountsInSpending, Farm, CapitalGains, Tax)
    VALUES ('00000000-0000-0000-0000-0000000000a1', N'Unallocated', N'', N'Unallocated', N'expense', 1, 0, 0, 0);
GO

IF COL_LENGTH(N'categorisation.Rules', N'Level') IS NULL
    ALTER TABLE categorisation.Rules ADD Level INT NOT NULL CONSTRAINT DF_categorisation_Rules_Level DEFAULT 1;
GO

IF OBJECT_ID(N'categorisation.MixedSuppliers', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.MixedSuppliers (
        Token NVARCHAR(80) NOT NULL CONSTRAINT PK_categorisation_MixedSuppliers PRIMARY KEY
    );
END
GO

IF OBJECT_ID(N'categorisation.AllocationChoices', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.AllocationChoices (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_categorisation_AllocationChoices PRIMARY KEY,
        Token NVARCHAR(80) NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        TransactionId UNIQUEIDENTIFIER NOT NULL
    );
    CREATE INDEX IX_categorisation_AllocationChoices_Token ON categorisation.AllocationChoices (Token);
END
GO

IF OBJECT_ID(N'ledger.Allocations', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Allocations (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ledger_Allocations PRIMARY KEY,
        TransactionId UNIQUEIDENTIFIER NOT NULL,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        Amount DECIMAL(18, 2) NOT NULL,
        SlipLineId UNIQUEIDENTIFIER NULL,
        Source NVARCHAR(20) NOT NULL
    );
    CREATE INDEX IX_ledger_Allocations_Transaction ON ledger.Allocations (TransactionId);
END
GO

INSERT INTO ledger.Allocations (Id, TransactionId, AccountId, Amount, SlipLineId, Source)
SELECT NEWID(), t.Id, COALESCE(t.CategoryId, '00000000-0000-0000-0000-0000000000a1'), t.Amount, NULL, N'backfill'
FROM ledger.Transactions t
WHERE NOT EXISTS (SELECT 1 FROM ledger.Allocations a WHERE a.TransactionId = t.Id);
GO

IF OBJECT_ID(N'documents.Slips', N'U') IS NULL
BEGIN
    CREATE TABLE documents.Slips (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_documents_Slips PRIMARY KEY,
        FileId NVARCHAR(200) NOT NULL,
        Total DECIMAL(18, 2) NOT NULL,
        Vat DECIMAL(18, 2) NOT NULL,
        Discount DECIMAL(18, 2) NOT NULL,
        MatchedTransactionId UNIQUEIDENTIFIER NULL,
        Cash BIT NOT NULL
    );
END
GO

IF OBJECT_ID(N'documents.SlipLines', N'U') IS NULL
BEGIN
    CREATE TABLE documents.SlipLines (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_documents_SlipLines PRIMARY KEY,
        SlipId UNIQUEIDENTIFIER NOT NULL,
        LineText NVARCHAR(200) NOT NULL,
        Amount DECIMAL(18, 2) NOT NULL,
        AccountId UNIQUEIDENTIFIER NULL,
        Remainder BIT NOT NULL
    );
    CREATE INDEX IX_documents_SlipLines_Slip ON documents.SlipLines (SlipId);
END
GO
