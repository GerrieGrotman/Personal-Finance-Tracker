# ADR-0003: Every feature is a uniform slice

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

An earlier draft allowed a light path for trivial CRUD. Agents then have to judge when to skip the structure, which is where freeform code starts.

## Decision

Every feature is a vertical slice with the same command or query shape, including trivial CRUD. A command goes through an aggregate, thin if need be. A query is a read-model projection in a query handler. There is no CRUD shortcut (R-45, R-50, R-51). The scaffold writes the files.

## Consequences

More files per feature. Reviews compare like with like, and AT-14 and AT-15 can check the shape.

## Revisit when

The scorecard (section 16.8) shows the ceremony costs more than it saves.
