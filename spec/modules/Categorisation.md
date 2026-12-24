# Categorisation

Owns the chart of accounts, areas and rules. A category id is an accounting account id. Bank accounts and cards stay the payment sources. Other modules store a category id, never a copy of the catalogue rules (R-10).

Each accounting account has a group, a type, and flags for counts-in-spending, farm, capital gains and tax. Groups are Household, Farm running costs, Farm equipment, Farm property improvements, Home improvements, Income, Tax, Employee retirement, Transfers and savings, and Unallocated. Farm property improvements stay separate from farm equipment. Home improvements and farm property improvements are capital-gains accounts and stay out of spending. Tax, employee retirement, transfers, savings and income stay out of spending. Existing category ids are unchanged. `007_chart_and_allocations.sql` adds the flags and backfills one allocation per transaction.

Triage lists expenses with no rule, conflicting rules, a mixed supplier and no item rule, or an item that was previously sent to different accounts. A payment with any Unallocated remainder stays in triage and shows allocated versus remaining percent. Once 100% is on real accounting accounts, it leaves triage. Choosing an account writes one allocation and proposes a learned rule. The rule does not apply until it is approved. Item rules are tried before supplier rules. Percentage splits and work notes can be saved from triage.

Slices: AddCategory, ListCategories, AddArea, ProposeRule, ImportRules, ApproveRule, RejectRule, ListPendingRules, DryRunRule, OnTransactionsRecorded. ImportRules writes source `rule` rows and skips a duplicate pattern on the same accounting account. A rule `matchMode` is `contains`, `prefix`, `exact` or `regex`. The default is `contains`. A learned rule does not auto-apply. Approving it stores a new version with source `rule` and marks the previous row superseded. Rejecting it marks the row superseded without a new version. `DryRunRule` lists matching descriptions the caller can already see and does not change the rule. Import calls `ICategorisationApi`, which uses the same matcher and then raises `ClassificationDecidedEvent`. The event consumer is idempotent by event id. Ledger writes the category id only while the transaction has none, so a later event does not replace it.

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
