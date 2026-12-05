# ADR-0015: Original documents live in Google Drive

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

Slip photos, invoice images, PDFs and statements need a store the phone and the desktop worker can both use. Blob, OneDrive and the owner's Google Drive were open. The API must not become the system of record for the bytes.

## Decision

Original documents are stored in the owner's Google Drive. The Documents module defines a provider-neutral port, `IDocumentFileStore`. The Drive adapter is the implementation: one app folder in that Drive, and the Drive file id stored on the document record. Blob or OneDrive can replace the adapter without a change to the use cases. The OAuth scope is `drive.file` (files the app creates or that the user opens with the app), not full Drive access. No token or client secret is stored in the repo.

The Gmail invoice watcher stays in phase 4. It is not part of phase 1.

## Consequences

Uploads are Drive uploads. The API records metadata and the file id. A different provider is a new adapter behind the same port. `drive.file` cannot see arbitrary files already in the Drive until the user picks them.

## Revisit when

Drive quota, sharing, or the `drive.file` scope blocks a real upload, or the Owner chooses Blob or OneDrive instead.
