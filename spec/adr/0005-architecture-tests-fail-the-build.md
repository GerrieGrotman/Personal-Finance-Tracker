# ADR-0005: Architecture tests fail the build

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

Freeform code degrades as an agent-maintained codebase grows. Review is too late.

## Decision

Tier 1 architecture tests run from phase 0 and fail the build. They cover the dependency rule, module isolation, slice independence, scope (categories and accounts), no cross-schema SQL, slice shape, an aggregate per command, module docs, outbox discipline, no frequent timers, and canaries. Every failure states the rule id, why, and how to fix (R-95). Tier 2 is adopted when a repeated mistake shows it is needed.

## Consequences

Mistakes surface in the agent's loop. The tests need upkeep, which is why each rule has a canary.

## Revisit when

A rule produces repeated false positives, or is routinely bypassed.
