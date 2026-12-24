# Ledger

Owns accounts, transactions, statement import, cards and manual allocation splits. Does not own categories, documents or reports. `POST /transactions/split` replaces a transaction's allocations. Lines may be amounts or percentages. Percentages convert to cents that add up to the transaction amount. A split under 100% stores the remainder on Unallocated. Each line may carry a work note. `GET /transactions/{transactionId}` returns the saved split.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `AccountChangedEvent` | integration event | Later: Categorisation, Reporting, Identity's account-access cache |
| `AddAccountRequest`, `AddAccountResponse`, `AccountListItemDto` | HTTP DTOs | Host.Web through `FinanceApp.ApiClient` |

`ILedgerQueries` and `IAccountAccessQueries` are specified for phase 1. They are not in the phase 0 assembly.

## Invariants

1. An account has a non-blank display name of at most 80 characters. `Account.Open`, `Opening_an_account_requires_a_display_name`.
2. The stored number is masked: at most four digits, or a value that contains `*`. `Account.Open`, `Opening_an_account_rejects_an_unmasked_number`.
3. An account has an owner. `Account.Open`, `Opening_an_account_requires_an_owner`.
4. Listing accounts applies account scope. The app Owner does not see an unshared account they do not own. `ListAccountsQueryHandler`, `The_app_owner_does_not_see_an_unshared_account`.
5. Allocation lines add up to the transaction amount. Percentages over 100% are rejected. A remainder under 100% is Unallocated.
6. Opening balance and opening date are optional. The current balance is the latest dated snapshot, then a manual opening balance, otherwise unknown. Statement-printed transaction balances are never recomputed from an opening balance.
7. An imported statement may store its original file. Bytes go to Drive through `IStatementFileStore`. The row keeps the file id, filename, content type, size, SHA-256 hash and stored time. The same hash is stored once. `GET /statements/{statementId}/file` returns the bytes to a caller with transaction access. A statement with no stored file returns that none is stored.

## Slices

| Slice | Kind | Right | Behaviour |
|---|---|---|---|
| `AddAccount` | command | ManageAccounts | Opens an `Account`, saves it, enqueues `AccountChangedEvent` |
| `ListAccounts` | query | View | Projects display name and owner. Scoped. A totals-only share is visible. |
| `AddCard` | command | ManageAccounts | Card belongs to an owned account. Last 4 digits and a label. |
| `RemoveCard` | command | ManageAccounts | Marks the card inactive. |
| `ListCards` | query | View | Active cards the caller may see. Masked number. |
| `ImportStatement` | command | Upload | Inserts parsed rows. Idempotent by fingerprint. Unknown time stays blank. A card last-4 is resolved through the account's cards; otherwise the row is Cash, EFT or Unknown. Kind distinguishes interest charged, rebate, received, and fees. The statement closing balance is stored once per account and date. Out-of-order statement numbers are accepted. An optional original file is stored under `statements/{account}/{year}` and linked. `existingFile` links a Drive file already stored. A row may name `accountingAccountId` or `categoryName` to allocate during import. |
| `ListStatementGaps` | query | View | Missing statement numbers and continuity gaps. Scoped. |
| `ListStatements` | query | View | Imported statement headers. Marks whether a file is stored. Scoped. |
| `DownloadStatement` | query | View | Original statement file. Scoped. Missing file is reported. |
| `ListTransactions` | query | View | Filters by text and dates. Transaction-level access only. A totals-only share is hidden. |
| `ShareAccount` | command | ManageAccounts | Owner shares as totals or transactions. |
| `SplitTransaction` | command | ManageAccounts | Amount or percentage split, work notes, staff-payment flag. |
| `GetTransaction` | query | View | One transaction and its allocation lines. Scoped. |

## Events out

`AccountChangedEvent` when an account is opened. Payload: event id, occurred time, correlation id, account id, owner id, display name. No full number and no balance, so a log of the payload is not a statement.

## Events in

None yet.
