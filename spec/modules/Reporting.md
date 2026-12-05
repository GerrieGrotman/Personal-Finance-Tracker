# Reporting

Read-only. It calls other modules' query APIs. It does not read their tables (R-12).

Sub-areas, not extra modules: Excel export, Spending by card, Interest paid, Net balance.

Phase 0 is a shell. The report shapes are specified in `../reports/`.

Excel export, when built, uses ClosedXML. A file contains only rows inside the caller's category and account scope, and its totals match that subset. Time is a blank cell when the source had no time.
