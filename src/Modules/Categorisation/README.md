# Categorisation

## Purpose

Owns the chart of accounts, areas and versioned rules. A category id is an accounting account. Bank accounts and cards are payment sources, not this chart. Other modules store a category id, never a copy of the catalogue.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `ICategorisationApi` | port | Ledger import classifies new rows |
| `ClassificationDecidedEvent` | integration event | Ledger writes the category id onto the transaction |

## Invariants

A `manual` classification is never overwritten by a rule run. Only `rule` and `me` sources auto-apply. Item rules are tried before supplier rules. Equal priority with different accounts does not classify. A mixed supplier with no item rule goes to triage. Farm property improvements and home improvements do not count in spending and are capital-gains accounts. Farm property improvements stay separate from farm equipment. Allocations for one transaction add up to its amount. A remainder on Unallocated keeps the payment in triage. Reports use allocations when they exist and do not also count the transaction.

## Events in

| Event | From | Consumed by slice | Idempotency key |
|---|---|---|---|
| `TransactionsRecorded` | Ledger | `OnTransactionsRecorded` | Event id plus handler name |

## Events out

| Event | Raised when | Consumers |
|---|---|---|
| `ClassificationDecidedEvent` | An auto rule matches a transaction | Ledger `OnClassificationDecided` |
| `RuleApprovedEvent` | A learned or suggested rule is approved as a new version | None yet. The row is written to the categorisation outbox in the same save. |

## Slices

AddCategory, ListCategories, AddArea, ListAreas, ProposeRule, ImportRules, ApproveRule, RejectRule, ListPendingRules, DryRunRule, ListTriage, ResolveTriage, MarkMixedSupplier, and OnTransactionsRecorded. ImportRules writes auto-apply rules and skips a duplicate pattern on the same accounting account. `matchMode` is contains, prefix, exact or regex. A learned rule does not auto-apply until it is approved. Approval writes version 2 and leaves version 1 in place. DryRunRule lists descriptions the rule would match. It does not approve the rule. A rejected rule leaves the queue and does not auto-apply.
