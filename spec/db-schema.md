# Database schema

One Azure SQL database. One schema per module. No cross-schema foreign keys, views or SQL (R-71, AT-11, ADR-0007).

`infra/sql` is the schema that `tools/ApplySql` applies to Azure SQL. Tests create the same tables in SQLite without a schema name, because SQLite has no schemas (`ARCHITECTURE.md` 0.4).

## ledger.Accounts

| Column | Type | Notes |
|---|---|---|
| Id | uniqueidentifier | Account id |
| DisplayName | nvarchar(80) | Required |
| Institution | nvarchar(80) | Bank or other institution |
| Type | nvarchar(40) | Cheque, Credit card, Savings, Home loan, Vehicle finance, Investment or RA, Cash |
| MaskedNumber | nvarchar(32) | Secondary label. Not a full number |
| OpeningBalance | decimal(18,2) | Optional. Filled from statements when blank |
| OpeningDate | date | Optional |
| OwnerId | uniqueidentifier | The owner. Joint owners are a later table |

## ledger.Outbox

The reference outbox (ADR-0004). Phase 0 enqueues `AccountChangedEvent` in the same `SaveChanges` as the account. No timer drains it. Consumers arrive with the first cross-module reaction.

| Column | Type | Notes |
|---|---|---|
| EventId | uniqueidentifier | Primary key |
| CorrelationId | uniqueidentifier | From the request |
| OccurredUtc | datetimeoffset | |
| Type | nvarchar(200) | CLR type name |
| Payload | nvarchar(max) | JSON |
| Status | tinyint | 0 pending, 1 processed, 2 dead-lettered |
| Attempts | int | |
| NextAttemptUtc | datetimeoffset | |
| LastError | nvarchar(2000) | Null until a failure |
| ProcessedUtc | datetimeoffset | Null until processed |

`ledger` also has `Cards`, `Transactions`, `AccountShares`, and `BalanceSnapshots`. `categorisation` has `Categories`, `Areas`, `Rules`, `Classifications`, `Inbox`, and `Outbox`. `identity` has `AllowList` and `CategoryGrants`. `ledger.Allocations` splits a transaction across accounting accounts. `012_staff_payment_splits.sql` adds nullable `Percentage` and `Note` on allocations, and `StaffPayment` plus `WorkNote` on transactions. `013_optional_opening_balance.sql` makes opening balance and date nullable and adds `ledger.Statements` for statement number, opening balance and closing balance. `014_statement_documents.sql` adds nullable `FileId`, `FileName`, `ContentType`, `ByteSize`, `FileHash`, `StoredUtc` and `Provider` on `ledger.Statements`. File bytes stay in Drive. `documents.Slips` and `documents.SlipLines` hold slip totals and lines; file bytes stay in Drive. `documents.SlipPages` marks each PDF page as purchase or payment. `documents.Slips` stores a file hash and a content key so the same purchase can be recognised when documents arrive in any order. `015_slip_references.sql` adds nullable `ExternalLink`, `ExternalPath`, `Notes` and `Bucket` on `documents.Slips`, and marks Home improvements as capital gains. `016_rule_match_and_slip_lengths.sql` adds `MatchMode` on `categorisation.Rules` and widens slip `Notes`, `ExternalLink` and `ExternalPath`. `reporting` has no tables. Column lists are the statements in `infra/sql`, including `007_chart_and_allocations.sql`.
