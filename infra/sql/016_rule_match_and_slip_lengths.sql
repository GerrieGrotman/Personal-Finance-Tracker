-- Rule match modes and wider slip-reference columns. Idempotent.
GO

IF COL_LENGTH(N'categorisation.Rules', N'MatchMode') IS NULL
    ALTER TABLE categorisation.Rules ADD MatchMode NVARCHAR(20) NOT NULL CONSTRAINT DF_categorisation_Rules_MatchMode DEFAULT N'contains';
GO

IF COL_LENGTH(N'documents.Slips', N'Notes') IS NOT NULL
    ALTER TABLE documents.Slips ALTER COLUMN Notes NVARCHAR(2000) NULL;
GO

IF COL_LENGTH(N'documents.Slips', N'ExternalLink') IS NOT NULL
    ALTER TABLE documents.Slips ALTER COLUMN ExternalLink NVARCHAR(2000) NULL;
GO

IF COL_LENGTH(N'documents.Slips', N'ExternalPath') IS NOT NULL
    ALTER TABLE documents.Slips ALTER COLUMN ExternalPath NVARCHAR(2000) NULL;
GO
