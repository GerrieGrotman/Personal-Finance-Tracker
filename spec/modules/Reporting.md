# Reporting

Read-only. It calls other modules' query APIs. It does not read their tables (R-12).

Sub-areas, not extra modules: Excel export, Spending by card, Interest paid, Net balance.

`ExportTransactions` is the phase 1 Excel slice (ClosedXML). It reads Ledger through `ILedgerQueries`, then applies account scope again. Unknown time is a blank cell. Presets, spending by card, interest and net balance are still later slices.

Excel export, when built, uses ClosedXML. A file contains only rows inside the caller's category and account scope, and its totals match that subset. Time is a blank cell when the source had no time.
