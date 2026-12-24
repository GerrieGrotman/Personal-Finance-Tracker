-- Purchase identity and page hashes for any-order slip ingestion. Idempotent.
GO

IF COL_LENGTH(N'documents.Slips', N'FileHash') IS NULL
    ALTER TABLE documents.Slips ADD FileHash NVARCHAR(64) NULL;
GO

IF COL_LENGTH(N'documents.Slips', N'ContentKey') IS NULL
    ALTER TABLE documents.Slips ADD ContentKey NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'documents.SlipPages', N'FileHash') IS NULL
    ALTER TABLE documents.SlipPages ADD FileHash NVARCHAR(64) NULL;
GO
