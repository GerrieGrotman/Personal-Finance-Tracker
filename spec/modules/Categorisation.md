# Categorisation

Owns the category catalogue, areas and rules. Other modules store a category id, never a copy of the catalogue rules (R-10).

Slices: AddCategory, ListCategories, AddArea, ProposeRule, ApproveRule, RejectRule, ListPendingRules, DryRunRule, OnTransactionsRecorded. A learned rule does not auto-apply. Approving it stores a new version with source `rule` and marks the previous row superseded. Rejecting it marks the row superseded without a new version. `DryRunRule` lists matching descriptions the caller can already see and does not change the rule. Import calls `ICategorisationApi`, which uses the same matcher and then raises `ClassificationDecidedEvent`. The event consumer is idempotent by event id. Ledger writes the category id only while the transaction has none, so a later event does not replace it.

## Rules, when the slices exist

- Match on exact merchant tokens after cleaning. No fuzzy auto-classification.
- Equal priority with different answers means no auto-classify, and a flag.
- A change is a new version. Dry run shows the hit list first.
- Sources `learned` and `ai-suggested` wait in the review queue. `manual` on a row is never overwritten.
- Area comes from a town table. No town means review, not a guess. Known online merchants can be Area = Online by rule.

The review queue is a screen the host composes. It is not a module (R-11).

## Events

In: `TransactionsRecordedEvent`, consumed by `OnTransactionsRecorded`.
Out: `ClassificationDecidedEvent`, consumed by Ledger `OnClassificationDecided`. `RuleApprovedEvent` is written to the categorisation outbox when a rule is approved.
