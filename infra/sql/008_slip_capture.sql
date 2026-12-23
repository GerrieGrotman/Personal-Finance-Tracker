-- Slip capture fields. Idempotent. File bytes stay in Drive; this stores the file id.
IF COL_LENGTH(N'documents.Slips', N'OwnerId') IS NULL
    ALTER TABLE documents.Slips ADD OwnerId UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_documents_Slips_Owner DEFAULT '00000000-0000-0000-0000-000000000000';
GO

IF COL_LENGTH(N'documents.Slips', N'CapturedOn') IS NULL
    ALTER TABLE documents.Slips ADD CapturedOn DATE NOT NULL CONSTRAINT DF_documents_Slips_Captured DEFAULT '2000-01-01';
GO

IF COL_LENGTH(N'documents.Slips', N'Supplier') IS NULL
    ALTER TABLE documents.Slips ADD Supplier NVARCHAR(80) NOT NULL CONSTRAINT DF_documents_Slips_Supplier DEFAULT N'';
GO

IF COL_LENGTH(N'documents.Slips', N'Kind') IS NULL
    ALTER TABLE documents.Slips ADD Kind NVARCHAR(20) NOT NULL CONSTRAINT DF_documents_Slips_Kind DEFAULT N'slip';
GO
