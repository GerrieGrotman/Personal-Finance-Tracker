# ADR-0002: Keep the module count small

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The target map has ten bounded contexts. Each deployable module adds a contract, a schema, a README and events an agent must hold.

## Decision

Start with five deployable modules (six when Tax arrives): Ledger, Categorisation, Identity, Reporting and Documents. Contexts that are not yet modules are sub-areas with their own folders and aggregates (R-14). Net balance is a Reporting sub-area, not a seventh module (ADR-0014). Split only when R-15 triggers.

## Consequences

Fewer contracts and a change that usually stays in one slice. A module can get large; R-15 is the trigger to split.

## Revisit when

R-15 triggers, or a module README no longer fits in about two screens.
