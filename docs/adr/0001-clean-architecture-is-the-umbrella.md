# ADR-0001: Clean Architecture is the umbrella

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The app has to stay changeable by agents. Several patterns were candidates, and they can conflict.

## Decision

Clean Architecture is the umbrella. DDD, a modular monolith, hexagonal ports and adapters, vertical slices and uniform CQRS are the means. When two readings conflict, keep the Dependency Rule (R-01).

## Consequences

One principle resolves conflicts. The cost is more projects and mapping than a single layered app.

## Revisit when

Never. This is foundational.
