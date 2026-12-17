-- Full account and card numbers, stored encrypted, with a plain last-four column for matching.
-- Idempotent. Existing rows keep their masked number; their Last4 is filled from it.
IF COL_LENGTH(N'ledger.Accounts', N'Last4') IS NULL
    ALTER TABLE ledger.Accounts ADD Last4 NVARCHAR(4) NULL;
GO

IF COL_LENGTH(N'ledger.Accounts', N'EncryptedNumber') IS NULL
    ALTER TABLE ledger.Accounts ADD EncryptedNumber NVARCHAR(400) NULL;
GO

IF COL_LENGTH(N'ledger.Cards', N'EncryptedNumber') IS NULL
    ALTER TABLE ledger.Cards ADD EncryptedNumber NVARCHAR(400) NULL;
GO

-- Fill Last4 for accounts saved before this script, from the digits of the masked number.
UPDATE ledger.Accounts
SET Last4 = RIGHT(
    REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(MaskedNumber, N'*', N''), N' ', N''), N'-', N''), N'x', N''), N'X', N''),
    4)
WHERE Last4 IS NULL
  AND LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(MaskedNumber, N'*', N''), N' ', N''), N'-', N''), N'x', N''), N'X', N'')) > 0;
