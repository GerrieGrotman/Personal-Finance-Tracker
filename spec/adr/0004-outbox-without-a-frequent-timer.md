# ADR-0004: Outbox and inbox without a frequent timer

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

Modules need reliable integration events, and Azure SQL free tier pauses after 15 idle minutes. A poller would keep it awake.

## Decision

Every module implements the outbox and inbox properly: atomic enqueue, at-least-once delivery, idempotent consumers, backoff and dead letter. Nothing polls more often than daily (R-59). Drain after commit, at the start of the next request, at the end of a desktop-worker batch, plus one daily safety-net timer and a manual drain.

## Consequences

Event delivery is debuggable and safe to copy in client systems. A message can wait until the next request. That is acceptable for this app.

## Revisit when

A message cannot wait until the next request, or the free tier is left for a paid tier.
