# ADR-0012: Spike Azure Functions endpoint hosting before relying on it

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The API host is isolated Azure Functions. A framework-neutral IEndpoint keeps slices free of the Functions SDK, but a catch-all route plus file upload on the Consumption plan is unverified (cold start, multipart).

## Decision

Accepted as a spike-first decision, dated 2026-12-05. The spike has not been run and is not part of phase 0. Until it is, Host.Api uses explicit HTTP triggers for the routes that exist and dispatches to IEndpoint. If the spike fails, Host.Api moves to ASP.NET Core minimal APIs on another free host, and only the host changes.

## Consequences

Slices stay free of Azure types. File upload and catch-all routing remain an open risk.

## Revisit when

The spike result, before phase 1 depends on file upload through Functions.
