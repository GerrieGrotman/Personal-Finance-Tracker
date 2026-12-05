-- Azure SQL shape for the Ledger schema. Phase 0 tests use SQLite via EnsureCreated.
-- Apply this when the Azure SQL database exists. Do not put secrets in this file.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'ledger')
    EXEC(N'CREATE SCHEMA ledger');

IF OBJECT_ID(N'ledger.Accounts', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Accounts (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Accounts PRIMARY KEY,
        DisplayName NVARCHAR(80) NOT NULL,
        Institution NVARCHAR(80) NOT NULL,
        Type NVARCHAR(40) NOT NULL,
        MaskedNumber NVARCHAR(32) NOT NULL,
        OpeningBalance DECIMAL(18, 2) NOT NULL,
        OpeningDate DATE NOT NULL,
        OwnerId UNIQUEIDENTIFIER NOT NULL
    );
END

IF OBJECT_ID(N'ledger.Outbox', N'U') IS NULL
BEGIN
    CREATE TABLE ledger.Outbox (
        EventId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Outbox PRIMARY KEY,
        CorrelationId UNIQUEIDENTIFIER NOT NULL,
        OccurredUtc DATETIMEOFFSET NOT NULL,
        Type NVARCHAR(200) NOT NULL,
        Payload NVARCHAR(MAX) NOT NULL,
        Status TINYINT NOT NULL CONSTRAINT DF_Outbox_Status DEFAULT 0,
        Attempts INT NOT NULL CONSTRAINT DF_Outbox_Attempts DEFAULT 0,
        NextAttemptUtc DATETIMEOFFSET NOT NULL,
        LastError NVARCHAR(2000) NULL,
        ProcessedUtc DATETIMEOFFSET NULL
    );
    CREATE INDEX IX_Outbox_Pending ON ledger.Outbox (Status, NextAttemptUtc) INCLUDE (Type);
END
