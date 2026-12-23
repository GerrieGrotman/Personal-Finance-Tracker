# Documents

Owns documents, pages, file references and matching. Email intake is a driving adapter inside this module in phase 4, not a sixth module.

Phase 0 created the project shell. ADR-0015 (2026-12-05) places the bytes in the owner's Google Drive, behind `IDocumentFileStore`. The document record stores the provider and the file id, not the bytes. The Drive adapter is `DriveDocumentFileStore`. It refuses to run until Drive is configured, and the repo holds no OAuth token. A memory adapter exists for tests. There is still no upload slice; that arrives with documents in phase 2. The Gmail watcher stays in phase 4.

A document has 1..n pages, typed invoice, payment slip or other. Link status is linked, suggested or not linked. Uploads dedupe by file hash. The desktop worker posts OCR results through ordinary slices. OCR does not run in Azure.

`documents.Slips` and `documents.SlipLines` are the slip-line model. A slip stores the file id, total, VAT and discount. Lines plus VAT minus discount must equal the total when capture is built. A slip with no lines is one line for the total. A partial read keeps the lines that were read and adds a remainder line. Capture, matching a slip to a bank transaction, and counting a cash slip in spending are not built yet. Original files stay in Drive. OCR stays on the desktop and will post through the API.

Matching signals, when built: amount to the cent (or a supplier tolerance), a date window, a closer time when a slip has one, merchant, and card last four when both sides have it. Auto-link only when one candidate is above the line.
