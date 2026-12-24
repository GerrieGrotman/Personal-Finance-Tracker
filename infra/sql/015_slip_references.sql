-- External slip references and home-improvement CGT flags. Idempotent.
GO

IF COL_LENGTH(N'documents.Slips', N'ExternalLink') IS NULL
    ALTER TABLE documents.Slips ADD ExternalLink NVARCHAR(500) NULL;
GO

IF COL_LENGTH(N'documents.Slips', N'ExternalPath') IS NULL
    ALTER TABLE documents.Slips ADD ExternalPath NVARCHAR(400) NULL;
GO

IF COL_LENGTH(N'documents.Slips', N'Notes') IS NULL
    ALTER TABLE documents.Slips ADD Notes NVARCHAR(400) NULL;
GO

IF COL_LENGTH(N'documents.Slips', N'Bucket') IS NULL
    ALTER TABLE documents.Slips ADD Bucket NVARCHAR(40) NULL;
GO

UPDATE categorisation.Categories
SET CapitalGains = 1,
    CountsInSpending = 0,
    Bucket = CASE WHEN Bucket = N'' THEN N'capital-gain' ELSE Bucket END
WHERE AccountGroup = N'Home improvements';
GO
