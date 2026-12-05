# ADR-0012: Spike Azure Functions endpoint hosting before relying on it

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The API host is isolated Azure Functions. A framework-neutral `IEndpoint` keeps slices free of the Functions SDK. Phase 0 left open whether a catch-all route plus file upload works on the isolated worker under the Consumption plan.

## Decision

File bytes do not go through the Functions API. The client uploads the original to the owner's Google Drive (ADR-0015) and the API stores the file id. The host rejects `multipart/*` with 415.

A direct upload, if it is ever required, uses the ASP.NET Core integration model (`HttpRequest`), not `HttpRequestData`, and a cap of 20 MB (`DirectUploadPolicy.MaxBytes`). That covers a phone photo (5–15 MB) and a multi-page statement PDF. `HttpRequestData` is not a stream: a chunked body with no content length arrives as a null stream (isolated worker guide).

## Spike result (2026-12-05)

Proved locally, in `tests/FinanceApp.UploadSpike`:

- An 8 MB JPEG-shaped part and a two-page PDF stream through `MultipartReader` in 8 KB chunks, under the 20 MB cap.
- A body over 20 MB is rejected.
- The API treats multipart as not accepted.

Not proved on a deployed Consumption app. This run has no Azure subscription, so nothing was published. Microsoft's service limits table (functions-limits, reviewed 2026-12-05) lists a 210 MB maximum request size on Consumption, and `FUNCTIONS_REQUEST_BODY_SIZE_LIMIT` can only lower that (default about 220200960 bytes). Consumption HTTP is also bounded by the platform timeout and by cold start plus SQL resume. Those are reasons not to put file bytes on the request, not reasons the 8 MB stream cannot be parsed.

## Consequences

JSON routes stay on explicit or wildcard Functions triggers and dispatch to `IEndpoint`. Document bytes go to Drive. A catch-all file upload is not the design.

## Revisit when

Drive upload is blocked, or a direct upload under 20 MB is required and someone deploys the ASP.NET Core integration model to Consumption.
