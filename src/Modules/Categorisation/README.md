# Categorisation

## Purpose

Owns categories, areas and versioned rules. It does not own transactions or accounts. Other modules store a category id, never a copy of the catalogue.

## Public contracts

None in phase 0. Later: `ICategorisationQueries` and `ClassificationDecidedEvent`.

## Invariants

No invariants are implemented in this shell. When rules exist, a `manual` classification is never overwritten by a rule run, and only `rule` and `me` sources auto-apply.

## Events in

| Event | From | Consumed by slice | Idempotency key |
|---|---|---|---|
| `TransactionsRecorded` | Ledger | `OnTransactionsRecorded` | Event id plus handler name |

## Events out

None yet. Later: `ClassificationDecidedEvent`, `RuleApprovedEvent`.

## Slices

AddCategory, AddArea, ProposeRule, ApproveRule, ListPendingRules, and OnTransactionsRecorded. A learned rule does not auto-apply until it is approved.
