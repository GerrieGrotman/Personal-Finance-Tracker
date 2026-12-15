-- Documents has no tables yet. File bytes go to Drive; this schema is the place for later metadata.
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'documents')
    EXEC(N'CREATE SCHEMA documents');
