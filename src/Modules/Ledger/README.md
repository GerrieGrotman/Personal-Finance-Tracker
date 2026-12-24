# Ledger: accounts, and later transactions, import and cards

## Purpose

Ledger owns accounts and, in later phases, transactions, statement import and cards. The display name is what every screen shows. The masked number is a secondary label. Ledger does not own categories, documents or reports.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `AccountChangedEvent` | integration event | Enqueued when an account is opened. Consumers arrive with later modules. |
| `TransactionsRecordedEvent` | integration event | Enqueued when an import adds transactions. Categorisation classifies them. |
| `AddAccountRequest`, `AddAccountResponse`, `AccountListItemDto` | HTTP DTOs | Host.Web via `FinanceApp.ApiClient` |

`ILedgerQueries` and `IAccountAccessQueries` are specified for phase 1 and are not in this assembly yet.

## Invariants

1. An account has a display name, not blank, at most 80 characters. `Account.Open`.
2. The stored number is masked: at most four digits, or a value containing `*`. A full number is `Ledger.Account.NumberNotMasked`.
3. An account has an owner. `UserId.Empty` is rejected.
4. `ListAccounts` applies account scope. The app Owner does not see an account they do not own and that was not shared with them.
5. Allocation lines add up to the transaction amount. A percentage split over 100% is rejected. A split under 100% stores the remainder on Unallocated.
6. Opening balance and opening date are optional. Current balance uses the latest dated snapshot. Out-of-order statements are accepted and gaps are reported.
7. An imported statement may keep its original file. Bytes go through `IStatementFileStore` (Drive, local disk, or memory). The statement row stores the file id, name, content type, size, SHA-256 hash and stored time. The same hash reuses the stored copy. A statement imported without a file stays downloadable only as metadata.

## Events in

| Event | From | Consumed by slice | Idempotency key |
|---|---|---|---|
| `ClassificationDecided` | Categorisation | `OnClassificationDecided` | The category is written only while the row has none |

## Events out

| Event | Raised when | Consumers |
|---|---|---|
| `AccountChangedEvent` | An account is opened | None in phase 0. The row is written to `ledger.Outbox` in the same save. |
| `TransactionsRecordedEvent` | An import adds one or more transactions | Categorisation `OnTransactionsRecorded` |

## Slices

| Slice | Kind | Right |
|---|---|---|
| AddAccount | command | ManageAccounts |
| ListAccounts | query | View |
| AddCard | command | ManageAccounts |
| RemoveCard | command | ManageAccounts |
| ListCards | query | View |
| ImportStatement | command | Upload. Card last-4 resolves through Cards. Closing balance is one snapshot per account and date. Out-of-order statement numbers are accepted. An optional original file is stored and linked. An existing Drive file can be linked without uploading bytes. `existingFile.sha256` is optional. Rows may be pre-allocated by accounting account id or category name. |
| ListStatementGaps | query | View. Missing statement numbers and continuity gaps. Scoped. |
| ListStatements | query | View. Imported statement headers and whether a file is stored. Scoped to transaction access. |
| DownloadStatement | query | View. Original statement bytes for a visible statement. Scoped. |
| ListTransactions | query | View |
| ShareAccount | command | ManageAccounts |
| RecordBalance | command | ManageAccounts. A manual dated balance for an account with no statement. |
| SplitTransaction | command | ManageAccounts. Amount or percentage split. Lines add up to the transaction amount. Work notes and a staff-payment flag are optional. |
| GetTransaction | query | View. One transaction and its allocation lines. Scoped. |
| OnClassificationDecided | event | — |

<!-- slice-index:start -->
| Slice | Kind | Tests |
|---|---|---|
| AddAccount | command | Adding_an_account_persists_it_for_its_owner_and_enqueues_AccountChanged |
| ListAccounts | query | Listing_accounts_projects_the_display_name_and_owner |
<!-- slice-index:end -->
