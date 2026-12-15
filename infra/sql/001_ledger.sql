-- Ledger, including its outbox. Idempotent. No passwords and no server names.
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'ledger')
    EXEC(N'CREATE SCHEMA ledger');
GO

IF OBJECT_ID(N'ledger.Accounts', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Accounts (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ledger_Accounts PRIMARY KEY,
        DisplayName NVARCHAR(80) NOT NULL,
        Institution NVARCHAR(80) NOT NULL,
        Type NVARCHAR(40) NOT NULL,
        MaskedNumber NVARCHAR(32) NOT NULL,
        OpeningBalance DECIMAL(18, 2) NOT NULL,
        OpeningDate DATE NOT NULL,
        OwnerId UNIQUEIDENTIFIER NOT NULL
    );
END

IF OBJECT_ID(N'ledger.Cards', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Cards (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ledger_Cards PRIMARY KEY,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        Last4 NVARCHAR(4) NOT NULL,
        Label NVARCHAR(40) NOT NULL,
        IsActive BIT NOT NULL
    );
END

IF OBJECT_ID(N'ledger.Transactions', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Transactions (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ledger_Transactions PRIMARY KEY,
        AccountId UNIQUEIDENTIFIER NOT NULL,
        OwnerId UNIQUEIDENTIFIER NOT NULL,
        Date DATE NOT NULL,
        Time TIME NULL,
        TimeSource NVARCHAR(20) NOT NULL,
        Description NVARCHAR(200) NOT NULL,
        Amount DECIMAL(18, 2) NOT NULL,
        Balance DECIMAL(18, 2) NOT NULL,
        Fingerprint NVARCHAR(64) NOT NULL,
        CategoryId UNIQUEIDENTIFIER NULL,
        Channel NVARCHAR(20) NOT NULL CONSTRAINT DF_ledger_Transactions_Channel DEFAULT N'Unknown',
        CardId UNIQUEIDENTIFIER NULL,
        CardLast4 NVARCHAR(4) NULL,
        Kind NVARCHAR(32) NOT NULL CONSTRAINT DF_ledger_Transactions_Kind DEFAULT N'Other'
    );
    CREATE UNIQUE INDEX IX_ledger_Transactions_Fingerprint ON ledger.Transactions (AccountId, Fingerprint);
END

IF OBJECT_ID(N'ledger.AccountShares', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.AccountShares (
        AccountId UNIQUEIDENTIFIER NOT NULL,
        GranteeUserId UNIQUEIDENTIFIER NOT NULL,
        Level INT NOT NULL,
        CONSTRAINT PK_ledger_AccountShares PRIMARY KEY (AccountId, GranteeUserId)
    );
END

IF OBJECT_ID(N'ledger.BalanceSnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.BalanceSnapshots (
        AccountId UNIQUEIDENTIFIER NOT NULL,
        Date DATE NOT NULL,
        Balance DECIMAL(18, 2) NOT NULL,
        Source NVARCHAR(20) NOT NULL,
        CONSTRAINT PK_ledger_BalanceSnapshots PRIMARY KEY (AccountId, Date)
    );
END

IF OBJECT_ID(N'ledger.Outbox', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Outbox (
        EventId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ledger_Outbox PRIMARY KEY,
        CorrelationId UNIQUEIDENTIFIER NOT NULL,
        OccurredUtc DATETIMEOFFSET NOT NULL,
        Type NVARCHAR(200) NOT NULL,
        Payload NVARCHAR(MAX) NOT NULL,
        Status TINYINT NOT NULL CONSTRAINT DF_ledger_Outbox_Status DEFAULT 0,
        Attempts INT NOT NULL CONSTRAINT DF_ledger_Outbox_Attempts DEFAULT 0,
        NextAttemptUtc DATETIMEOFFSET NOT NULL,
        LastError NVARCHAR(2000) NULL,
        ProcessedUtc DATETIMEOFFSET NULL
    );
    CREATE INDEX IX_ledger_Outbox_Pending ON ledger.Outbox (Status, NextAttemptUtc);
END
