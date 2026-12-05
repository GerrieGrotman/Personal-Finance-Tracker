# Reporting

## Purpose

Read-only reports and Excel export. Net balance, spending by card and interest paid are sub-areas here, not extra modules. Reporting calls other modules' query APIs and does not read their tables.

## Public contracts

None. Reporting does not publish a contract. It consumes other modules' query APIs.

## Invariants

No invariants are implemented in this shell. When reports exist, every total is computed from scoped rows, and a totals-only account share does not open a transaction list.

## Events in

None yet. Reports call query APIs; they do not consume events in phase 0.

## Events out

None. Reporting does not publish integration events.

## Slices

`ExportTransactions` builds an xlsx with ClosedXML from Ledger's query API. Unknown times are blank cells. Totals-only shares are excluded.
