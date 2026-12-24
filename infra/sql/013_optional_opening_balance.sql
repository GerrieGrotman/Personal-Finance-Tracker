-- Optional opening balance, and statement headers for out-of-order imports. Idempotent.
GO

IF COL_LENGTH(N'ledger.Accounts', N'OpeningBalance') IS NOT NULL
    ALTER TABLE ledger.Accounts ALTER COLUMN OpeningBalance DECIMAL(18, 2) NULL;
GO

IF COL_LENGTH(N'ledger.Accounts', N'OpeningDate') IS NOT NULL
    ALTER TABLE ledger.Accounts ALTER COLUMN OpeningDate DATE NULL;
GO

IF OBJECT_ID(N'ledger.Statements', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Statements (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ledger_Statements PRIMARY KEY,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        StatementNumber INT NULL,
        ClosingDate DATE NOT NULL,
        OpeningBalance DECIMAL(18, 2) NULL,
        ClosingBalance DECIMAL(18, 2) NOT NULL
    );
    CREATE INDEX IX_ledger_Statements_Account ON ledger.Statements (AccountId, ClosingDate);
END
GO
