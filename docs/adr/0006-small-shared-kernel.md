# ADR-0006: Small Shared Kernel

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

Money, transaction time, the tax year and permission scope would otherwise be redefined in each module.

## Decision

BuildingBlocks.Domain holds Money (ZAR, decimal, 2 dp, midpoint away from zero), TransactionMoment (date, optional time, source; unknown time is null, never 00:00), TaxYear (1 March to the end of February, labelled by the ending year), and the ids UserId, CategoryId and AccountId. AccessScope lives in BuildingBlocks.Application. The kernel has no module business rules and no I/O (R-16..R-18).

## Consequences

One meaning for the words every module shares. A kernel change ripples, so it needs an ADR.

## Revisit when

A kernel type needs a business rule. Move that type to its owning module.
