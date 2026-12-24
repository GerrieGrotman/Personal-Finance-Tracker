# Net balance

A sub-area of Reporting, not a new module (ADR-0014).

Net balance is the sum of the latest balances of the accounts the viewer may see. Example, using round figures that are not a statement: a cheque of +R2,000 and a card of −R6,000 is a net balance of −R4,000.

A loan or an investment counts only if it has been added as an account with a balance. There is no separate asset list and no stale-value flag.

Views:

- Net balance per owner.
- Household net balance for the combined household, still only what that viewer owns, shares, or jointly owns.
- A monthly trend from dated statement closing balances filed in that month. A month with no statement is shown as unfiled and is not filled by carrying an older balance forward.
- A breakdown per account, each with its as-of date.
- Excel export of that breakdown.

Slices, later: `GetNetBalance`, `GetNetBalanceTrend`. They read snapshots through `ILedgerQueries`.

Totals-only shares contribute their balance and do not open a transaction list.
