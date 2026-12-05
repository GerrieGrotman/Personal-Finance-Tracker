# ADR-0014: Accounts, sharing and net balance

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The app needs more than one bank account, a display name people recognise, cards tied to an account, and a household view that does not leak private accounts.

## Decision

Accounts are first-class in Ledger: required display name, masked number as a secondary label, one or more owners, joint allowed, currency ZAR. Cards must link to an account. Statement parsers are adapters, with a generic CSV/OFX mapping so a new bank usually needs no code. Dated balance snapshots live in Ledger. Net balance is the sum of the balances the viewer may see, and it is a sub-area of Reporting, not a new module. Sharing is private by default, then totals-only or full transactions. Decided 2026-12-05: the app Owner does not see unshared accounts of other users. There are no separate manual assets or liabilities and no stale-value flag.

## Consequences

One report over account balances, no seventh module, and a query-layer rule the leak tests can pin.

## Revisit when

R-15 triggers on Reporting or Ledger, or the Owner reverses the decision that the app Owner does not see unshared accounts.
