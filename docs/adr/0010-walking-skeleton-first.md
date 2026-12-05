# ADR-0010: Walking skeleton before features

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

Building features before the architecture is enforced produces a structure the tests cannot retrofit.

## Decision

Phase 0 is a walking skeleton: the solution, the Shared Kernel, Tier 1 architecture tests, CI, and one end-to-end scoped slice. The slice that was built is Ledger AddAccount and ListAccounts (display name and owner), because the Owner asked for accounts first. Statement import waits for phase 1 (section 0.4).

## Consequences

Agents have a real slice to copy, and CI fails when the shape is broken.

## Revisit when

Already met once those two slices are green in CI. Revisit only if the skeleton did not prove the hosting or the tests.
