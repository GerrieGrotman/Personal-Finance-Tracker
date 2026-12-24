-- Staff payment notes and percentage allocation splits. Idempotent.
GO

IF COL_LENGTH(N'ledger.Allocations', N'Percentage') IS NULL
    ALTER TABLE ledger.Allocations ADD Percentage DECIMAL(5, 2) NULL;
GO

IF COL_LENGTH(N'ledger.Allocations', N'Note') IS NULL
    ALTER TABLE ledger.Allocations ADD Note NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'ledger.Transactions', N'StaffPayment') IS NULL
    ALTER TABLE ledger.Transactions ADD StaffPayment BIT NOT NULL CONSTRAINT DF_ledger_Transactions_StaffPayment DEFAULT 0;
GO

IF COL_LENGTH(N'ledger.Transactions', N'WorkNote') IS NULL
    ALTER TABLE ledger.Transactions ADD WorkNote NVARCHAR(200) NULL;
GO
