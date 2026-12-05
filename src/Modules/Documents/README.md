# Documents

## Purpose

Owns documents, pages and matching. File bytes go to the owner's Google Drive through `IDocumentFileStore` (ADR-0015). The document record stores the file id. Email intake stays in phase 4. The desktop worker posts OCR results; OCR does not run in the API.

## Public contracts

None in phase 0. Later: `IDocumentsApi` and document events.

## Invariants

No invariants are implemented in this shell. When documents exist, a page is idempotent by file hash, and a match auto-links only when one candidate is above the line.

## Events in

None yet.

## Events out

None yet. Later: `DocumentSubmittedEvent`, `DocumentOcrCompletedEvent`, and the match events.

## Slices

No slices in phase 0. Documents is a shell until phase 2 (ARCHITECTURE.md section 0.4). The project exists so the solution matches the five-module map.
