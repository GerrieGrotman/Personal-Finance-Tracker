# Categorisation

## Purpose

Owns categories, areas and versioned rules. It does not own transactions or accounts. Other modules store a category id, never a copy of the catalogue.

## Public contracts

None in phase 0. Later: `ICategorisationQueries` and `ClassificationDecidedEvent`.

## Invariants

No invariants are implemented in this shell. When rules exist, a `manual` classification is never overwritten by a rule run, and only `rule` and `me` sources auto-apply.

## Events in

None yet. Later this module consumes `TransactionsRecordedEvent`.

## Events out

None yet. Later: `ClassificationDecidedEvent`, `RuleApprovedEvent`.

## Slices

No slices in phase 0. This module is a shell until phase 1 (ARCHITECTURE.md section 0.4).
