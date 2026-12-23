-- Card last four on a slip, used only as a match signal. Idempotent.
IF COL_LENGTH(N'documents.Slips', N'CardLast4') IS NULL
    ALTER TABLE documents.Slips ADD CardLast4 NVARCHAR(4) NULL;
GO
