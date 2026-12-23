-- One purchase PDF can have purchase pages and payment pages. Idempotent.
GO

IF OBJECT_ID(N'documents.SlipPages', N'U') IS NULL
BEGIN
    CREATE TABLE documents.SlipPages (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_documents_SlipPages PRIMARY KEY,
        SlipId UNIQUEIDENTIFIER NOT NULL,
        PageNumber INT NOT NULL,
        Role NVARCHAR(20) NOT NULL
    );
    CREATE INDEX IX_documents_SlipPages_Slip ON documents.SlipPages (SlipId);
END
GO
