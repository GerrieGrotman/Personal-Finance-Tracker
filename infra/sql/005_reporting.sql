-- Reporting reads other modules through query ports and has no tables of its own.
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'reporting')
    EXEC(N'CREATE SCHEMA reporting');
