# Reporting

Read-only. It calls other modules' query APIs. It does not read their tables (R-12).

Sub-areas, not extra modules: Excel export, Spending by card, Interest paid, Net balance.

`ExportTransactions` is the phase 1 Excel slice (ClosedXML). It reads Ledger through `ILedgerQueries`, then applies account scope again. Unknown time is a blank cell.

`GetSpendingByCardMonth`, `GetInterestByAccountMonth`, `GetNetBalance` and `ExportPreset` (CGT proof, tax year March–February) read the same port. A totals-only share counts in spending and net balance and does not open a transaction list. Interest is net of rebates. A missing statement is not filed. Net balance uses the latest dated closing balance, or the opening balance when no statement has been filed. CGT proof reads allocation rows and writes the work note beside the allocated amount. Interest totals include rows allocated to the Interest accounting account: an outflow is charged and an inflow is received or a rebate. `GET /reports/cgt-proof` uses the February ending tax year, returns positive improvement costs, and includes linked and standalone capital-gain slip links. The xlsx is included only when `includeWorkbookBase64` is true.

Excel export, when built, uses ClosedXML. A file contains only rows inside the caller's category and account scope, and its totals match that subset. Time is a blank cell when the source had no time.
