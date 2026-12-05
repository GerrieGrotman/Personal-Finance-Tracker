# ADR-0007: Schema per module in one Azure SQL database

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The app needs isolation between modules and must stay on the Azure SQL free offer, which allows one database.

## Decision

One Azure SQL database, one schema per module, no cross-schema SQL (AT-11, R-71). Per-module database users and row-level security are phase-2 hardening. This closes the earlier database question: not Cosmos DB and not Table Storage.

## Consequences

Modules can be extracted later by moving a schema. Tests in phase 0 use SQLite because CI is Linux (section 0.4). Azure SQL is still the deploy target.

## Revisit when

A module is extracted, or a leak is found.
