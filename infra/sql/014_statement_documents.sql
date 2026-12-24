-- Original statement file metadata. Bytes stay in Drive (ADR-0015). Idempotent.
GO

IF COL_LENGTH(N'ledger.Statements', N'FileId') IS NULL
    ALTER TABLE ledger.Statements ADD FileId NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'ledger.Statements', N'FileName') IS NULL
    ALTER TABLE ledger.Statements ADD FileName NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'ledger.Statements', N'ContentType') IS NULL
    ALTER TABLE ledger.Statements ADD ContentType NVARCHAR(100) NULL;
GO

IF COL_LENGTH(N'ledger.Statements', N'ByteSize') IS NULL
    ALTER TABLE ledger.Statements ADD ByteSize BIGINT NULL;
GO

IF COL_LENGTH(N'ledger.Statements', N'FileHash') IS NULL
    ALTER TABLE ledger.Statements ADD FileHash NVARCHAR(64) NULL;
GO

IF COL_LENGTH(N'ledger.Statements', N'StoredUtc') IS NULL
    ALTER TABLE ledger.Statements ADD StoredUtc DATETIMEOFFSET NULL;
GO

IF COL_LENGTH(N'ledger.Statements', N'Provider') IS NULL
    ALTER TABLE ledger.Statements ADD Provider NVARCHAR(40) NULL;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_ledger_Statements_FileHash'
      AND object_id = OBJECT_ID(N'ledger.Statements'))
    CREATE INDEX IX_ledger_Statements_FileHash ON ledger.Statements (FileHash);
GO
