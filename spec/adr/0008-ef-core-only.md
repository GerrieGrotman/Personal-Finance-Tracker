# ADR-0008: EF Core for writes and projections

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

Two data libraries per module would double the adapter surface. The data volume is small.

## Decision

EF Core is the persistence stack for writes and for read projections. Dapper is allowed only for a query where EF SQL is measurably poor, still inside a query handler.

## Consequences

One style of data access. A slow query can still opt into Dapper with a measurement.

## Revisit when

A measured slow query.
