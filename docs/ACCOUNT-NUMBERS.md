# Full account and card numbers

## What changed

- **Add account** and **Add card** accept the **full** number (digits, spaces or dashes). The older masked forms (`****1001`, or just the last four digits) are still accepted, so existing callers keep working.
- The full number is stored **encrypted** in `EncryptedNumber`. A separate plain **`Last4`** column is kept for matching. `MaskedNumber` (accounts) and the card mask now hold only `****` plus the last four digits.
- Lists always show the masked form. The full number is returned only by an explicit reveal:
  - `GET /api/accounts/{accountId}/number`
  - `GET /api/cards/{cardId}/number`

  Only the owner of the account or card can reveal it. The Accounts and Cards pages have a **Reveal** button.

## Encryption

- App-level **AES-256-GCM** with a random nonce per value. The stored format is `v1.` plus base64 of nonce, tag and ciphertext.
- The key is the app setting **`Numbers__EncryptionKey`**: base64 of 32 random bytes. It costs nothing; no Key Vault is needed.
- Make a key with `openssl rand -base64 32` and store it somewhere safe. If the key is lost, the encrypted numbers cannot be recovered; the masked forms and last four digits remain.
- If the key is not set, adding a full number is refused with `Ledger.Account.EncryptionNotConfigured` or `Ledger.Card.EncryptionNotConfigured`. Masked entries still work.
- Numbers are never logged. Unhandled-error responses never include request bodies.

## Matching masked numbers

`POST /api/numbers/match` with `{ "number": "****9114", "kind": "card" | "account" (optional), "institution": "bank hint" (optional) }`.

- It compares the **last four digits** of the given number with the stored `Last4` of the caller's own accounts and cards.
- If more than one candidate matches and an institution hint is given, the hint narrows the list.
- The answer has `status` of `matched`, `ambiguous` or `none`, and `needsReview` is true unless the status is `matched`.

## Database migration

`infra/sql/006_full_numbers.sql` adds `ledger.Accounts.Last4`, `ledger.Accounts.EncryptedNumber` and `ledger.Cards.EncryptedNumber`, and fills `Last4` for existing accounts from their masked number. It is idempotent and is applied by `tools/ApplySql` like the earlier scripts.

**It must be applied to the live database before the new API version serves account or card requests**, because the API reads and writes the new columns. Apply it from a machine that can reach Azure SQL (the box cannot), as the Entra admin:

```bash
az sql server firewall-rule create -g <rg> -s <sqlServerName> -n MyPc --start-ip-address <your-ip> --end-ip-address <your-ip>
export SQL_CONNECTION="Server=tcp:<sqlServerHost>,1433;Database=<sqlDatabaseName>;Encrypt=True;"
dotnet run --project tools/ApplySql -- --auth devicecode
az sql server firewall-rule delete -g <rg> -s <sqlServerName> -n MyPc
```

Apply the migration **before** the deploy that contains this change, or right after it and before anyone uses Accounts or Cards.
