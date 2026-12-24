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

`GetSpendingByCardMonth` is a card-by-month matrix with Cash, EFT/debit order and Unknown rows. A totals-only share is in the total and absent from the cell list. Farm, tax and employee-ra buckets can be left out. `GetInterestByAccountMonth` is net of rebates, with a headline, insight lines, and charged, rebate and received when expanded. Rows allocated to the Interest accounting account count even when the statement kind is Other. A month with no statement is not filed. `GetNetBalance` sums the latest snapshot, or the opening balance, per owner and for the household, plus a monthly trend. `ExportPreset` writes CGT proof (capital-gain bucket) or a March–February tax year. CGT proof includes the allocation work note. Each of these can return an xlsx. `GetCgtProof` returns the same CGT rows as structured JSON, with positive costs and slip links. The workbook is included only when asked.
