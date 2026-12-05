# Golden examples

Phase 0 registers the walking-skeleton slices. Other patterns are planned until their phase builds them (R-102, `ARCHITECTURE.md` section 0.4). A line that says `planned` is not required to have a folder. A line that does not say `planned` must.

- `Ledger/AddAccount` (command, thin aggregate, outbox event, slice test)
- `Ledger/ListAccounts` (scoped list query, account privacy, leak test)

## Planned

- `Ledger/AddCard` (command creating an aggregate) — planned
- `Documents/ConfirmMatch` (command with invariants and events) — planned
- `Ledger/ListTransactions` (scoped list query with paging) — planned
- `Documents/GetDocument` (scoped get-by-id) — planned
- `Categorisation/OnTransactionsRecorded` (event consumer, inbox) — planned
- `Ledger/ImportStatement` (idempotent import) — planned
- `Documents/UploadDocument` (port with an adapter) — planned
