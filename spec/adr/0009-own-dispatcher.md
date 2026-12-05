# ADR-0009: Own tiny dispatcher instead of a mediator package

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

A mediator package adds a dependency and a licence question, and it is easy to let it leak into the domain.

## Decision

BuildingBlocks.Application defines ISender, commands, queries and the handler interfaces. BuildingBlocks.Infrastructure implements the pipeline: validation, the required right, then the handler. No MediatR.

## Consequences

About a small amount of code, no extra dependency, and the domain stays free of it.

## Revisit when

The pipeline needs outgrow this dispatcher.
