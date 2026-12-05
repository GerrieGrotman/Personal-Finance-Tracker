# ADR-0011: Enforce scope in the query layer

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

A new query, export or total can leak Income, or another person's account, if scope is applied in the UI.

## Decision

Every query handler is IScopedQueryHandler and calls scope.ApplyTo with category and account constraints, or is IUnscopedQueryHandler with a reason listed in spec/security/unscoped-queries.txt (R-60, AT-06, AT-19). Account-shaped queries that skip the account constraint fail AT-19.

## Consequences

Permissions hold in the data layer. A truly global query is an explicit, reviewed exception.

## Revisit when

A bypass is found.
