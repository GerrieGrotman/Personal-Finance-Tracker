# Documents

Owns documents, pages, file references and matching. Email intake is a driving adapter inside this module in phase 4, not a sixth module.

Phase 0 is a shell. The project exists so the solution matches the five-module map (section 0.4 of `ARCHITECTURE.md`). No slices and no tables.

A document has 1..n pages, typed invoice, payment slip or other. Link status is linked, suggested or not linked. Uploads dedupe by file hash. The desktop worker posts OCR results through ordinary slices. OCR does not run in Azure.

Matching signals, when built: amount to the cent (or a supplier tolerance), a date window, a closer time when a slip has one, merchant, and card last four when both sides have it. Auto-link only when one candidate is above the line.
