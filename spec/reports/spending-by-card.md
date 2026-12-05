# Spending by card

A query slice `GetSpendingByCardMonth` in Reporting. It reads Ledger and the cards list through a port, never Ledger tables.

The matrix has one row per card (last four digits, label, and the linked account's display name) and one column per month, with row and column totals. Extra rows: Cash, EFT/debit order, Unknown card. The same figures can roll up to the account display name.

Spending only. Transfers, the cheque-to-card settlement, Tax and Employee RA are excluded.

Scope is category and account. A totals-only share counts in the total and is absent from the drill-down. Filters: period, include or exclude farm, and an optional owner.

Clicking a cell lists that card-month's transactions. The matrix exports to Excel.

This is possible because a card statement can print a card number on each row, and the cards list matches the last four digits or a mask. No real card numbers are seeded in this repo. The Owner labels cards in the app.
