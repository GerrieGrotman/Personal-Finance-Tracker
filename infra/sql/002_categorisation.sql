-- Categorisation, including its outbox and inbox. Idempotent.
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'categorisation')
    EXEC(N'CREATE SCHEMA categorisation');
GO

IF OBJECT_ID(N'categorisation.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.Categories (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_categorisation_Categories PRIMARY KEY,
        Name NVARCHAR(80) NOT NULL,
        Bucket NVARCHAR(40) NOT NULL CONSTRAINT DF_categorisation_Categories_Bucket DEFAULT N''
    );
END

IF OBJECT_ID(N'categorisation.Areas', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.Areas (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_categorisation_Areas PRIMARY KEY,
        Name NVARCHAR(80) NOT NULL
    );
END

IF OBJECT_ID(N'categorisation.Rules', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.Rules (
        Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_categorisation_Rules PRIMARY KEY,
        Token NVARCHAR(80) NOT NULL,
        CategoryId UNIQUEIDENTIFIER NOT NULL,
        Priority INT NOT NULL,
        Source INT NOT NULL,
        Version INT NOT NULL CONSTRAINT DF_categorisation_Rules_Version DEFAULT 1,
        Superseded BIT NOT NULL CONSTRAINT DF_categorisation_Rules_Superseded DEFAULT 0
    );
END

IF OBJECT_ID(N'categorisation.Classifications', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.Classifications (
        TransactionId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_categorisation_Classifications PRIMARY KEY,
        CategoryId UNIQUEIDENTIFIER NOT NULL,
        Source INT NOT NULL
    );
END

IF OBJECT_ID(N'categorisation.Inbox', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.Inbox (
        EventId UNIQUEIDENTIFIER NOT NULL,
        Handler NVARCHAR(200) NOT NULL,
        CONSTRAINT PK_categorisation_Inbox PRIMARY KEY (EventId, Handler)
    );
END

IF OBJECT_ID(N'categorisation.Outbox', N'U') IS NULL
BEGIN
    CREATE TABLE categorisation.Outbox (
        EventId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_categorisation_Outbox PRIMARY KEY,
        CorrelationId UNIQUEIDENTIFIER NOT NULL,
        OccurredUtc DATETIMEOFFSET NOT NULL,
        Type NVARCHAR(200) NOT NULL,
        Payload NVARCHAR(MAX) NOT NULL,
        Status TINYINT NOT NULL CONSTRAINT DF_categorisation_Outbox_Status DEFAULT 0,
        Attempts INT NOT NULL CONSTRAINT DF_categorisation_Outbox_Attempts DEFAULT 0,
        LastError NVARCHAR(2000) NULL
    );
END
