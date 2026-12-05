# Categorisation

Owns the category catalogue, areas and rules. Other modules store a category id, never a copy of the catalogue rules (R-10).

Phase 0 is a shell: projects, README and this spec. No slices and no tables.

## Rules, when the slices exist

- Match on exact merchant tokens after cleaning. No fuzzy auto-classification.
- Equal priority with different answers means no auto-classify, and a flag.
- A change is a new version. Dry run shows the hit list first.
- Sources `learned` and `ai-suggested` wait in the review queue. `manual` on a row is never overwritten.
- Area comes from a town table. No town means review, not a guess. Known online merchants can be Area = Online by rule.

The review queue is a screen the host composes. It is not a module (R-11).

## Events

Out, later: `ClassificationDecidedEvent`, `RuleApprovedEvent`.
In, later: `TransactionsRecordedEvent`.
