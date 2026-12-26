# Documents

## Purpose

Owns documents, pages and matching. File bytes go to the owner's Google Drive through `IDocumentFileStore` (ADR-0015). The document record stores the file id. Email intake stays in phase 4. The desktop worker posts OCR results; OCR does not run in the API. If `ConnectionStrings:Documents` is empty, Documents uses `ConnectionStrings:Ledger` before the local SQLite file.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `IDocumentsQueries` | query port | Reporting cash-slip spending, Categorisation triage remainders |
| `IStatementFileStore` | file port | Ledger statement import and download |

## Invariants

1. Lines plus separately shown VAT minus discounts equal the slip total. `Slip.Capture`.
2. A slip with no lines is one line for the total.
3. A partial read keeps the lines that were read and adds a remainder line. That remainder appears in triage until it is allocated.
4. An unmatched slip can still have its lines allocated. Allocating a line proposes a learned item rule, which waits for approval.
5. Matching a slip to a bank transaction replaces that transaction's allocations with the slip lines. VAT goes to a tax account when one exists. A discount is a balancing line.
6. A cash slip with no bank transaction counts in spending from the slip itself.
7. Original files stay in Drive. The API stores the file id. A local disk adapter and a memory adapter keep tests and local runs working without Drive. If Drive is selected and not configured, save and open fail with a clear message.
8. An unmatched slip gets bank suggestions from amount, date, merchant and card last four. More than one candidate is ambiguous. Suggestions never confirm a match. The owner confirms one.
9. A slip original is one PDF in Drive. JPEG, PNG and HEIC photos become one image per page, in page order. The desktop worker converts PNG and HEIC. An existing PDF stays a PDF. A card-machine slip is an extra payment page of the same PDF. Payment pages confirm the amount paid and the card last four. They are not line items.
10. A card-machine slip, an itemised invoice and a bank statement can arrive in any order. The same purchase is recognised by merchant, date, total and card last four. A later invoice attaches lines and pages to that purchase. A later unique statement row links the bank transaction. A duplicate scan, including a different photo of the same slip, does not create another purchase, another payment page, or a second spending row.

## Events in

| Event | From | Consumed by slice | Idempotency key |
|---|---|---|---|
| `TransactionsRecorded` | Ledger | `OnTransactionsRecorded` | A slip already linked to that transaction is left unchanged. Ambiguous matches are not linked. |

## Events out

None yet.

## Slices

| Slice | Kind | Right |
|---|---|---|
| CaptureSlip | command | Upload |
| ImportSlipReference | command | Upload. Stores an external link or path and an optional transaction id. Amount may be 0. Date may be omitted. A repeat updates bucket or transaction id when those changed, otherwise it skips. |
| ListSlips | query | View |
| AllocateSlipLine | command | EditCategory |
| MatchSlip | command | ManageAccounts |
| SuggestSlipMatches | query | View |
| StoreSlipPdf | command | Upload |
| AttachSlipPages | command | Upload |
| OnTransactionsRecorded | event | — |
