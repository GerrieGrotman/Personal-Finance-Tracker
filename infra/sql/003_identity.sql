-- Identity allow-list. The subject is an opaque Google subject, not an address. Idempotent.
-- IDENTITY is a reserved word, so the schema name is bracketed wherever it is an identifier.
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'identity')
    EXEC(N'CREATE SCHEMA [identity]');
GO

IF OBJECT_ID(N'[identity].AllowList', N'U') IS NULL
BEGIN
    CREATE TABLE [identity].AllowList (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_identity_AllowList PRIMARY KEY,
        Subject NVARCHAR(120) NOT NULL,
        Role NVARCHAR(40) NOT NULL
    );
    CREATE UNIQUE INDEX IX_identity_AllowList_Subject ON [identity].AllowList (Subject);
END

IF OBJECT_ID(N'[identity].CategoryGrants', N'U') IS NULL
BEGIN
    CREATE TABLE [identity].CategoryGrants (
        EntryId UNIQUEIDENTIFIER NOT NULL,
        CategoryId UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_identity_CategoryGrants PRIMARY KEY (EntryId, CategoryId)
    );
END
