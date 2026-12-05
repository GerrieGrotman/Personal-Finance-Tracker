# Categorisation

## Purpose

Owns categories, areas and versioned rules. It does not own transactions or accounts. Other modules store a category id, never a copy of the catalogue.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `ICategorisationApi` | port | Ledger import classifies new rows |
| `ClassificationDecidedEvent` | integration event | Ledger writes the category id onto the transaction |

## Invariants

No invariants are implemented in this shell. When rules exist, a `manual` classification is never overwritten by a rule run, and only `rule` and `me` sources auto-apply.

## Events in

| Event | From | Consumed by slice | Idempotency key |
|---|---|---|---|
| `TransactionsRecorded` | Ledger | `OnTransactionsRecorded` | Event id plus handler name |

## Events out

| Event | Raised when | Consumers |
|---|---|---|
| `ClassificationDecidedEvent` | An auto rule matches a transaction | Ledger `OnClassificationDecided` |

`RuleApprovedEvent` is not raised yet. Approving a learned or ai-suggested rule stores a new version and marks the previous row superseded.

## Slices

AddCategory, ListCategories, AddArea, ProposeRule, ApproveRule, RejectRule, ListPendingRules, DryRunRule, and OnTransactionsRecorded. A learned rule does not auto-apply until it is approved. Approval writes version 2 and leaves version 1 in place. DryRunRule lists descriptions the rule would match. It does not approve the rule. A rejected rule leaves the queue and does not auto-apply.
