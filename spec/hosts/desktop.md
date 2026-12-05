# Desktop worker

A .NET tray app on the owner's Windows PC. It is not named after the machine. It is a client of the public HTTP API and never opens the database (R-80).

It hosts the heavy work, so the Azure Functions app stays inside the free grant:

- OCR, calling the existing Python OCR process.
- Statement parsing. `IStatementParser` is a port. One adapter per bank format. The first adapter is the existing PDF parser. A generic CSV/OFX mapper stores a column mapping per account, so another bank usually needs no new code.
- Bulk import. Jobs wait in a local queue and retry when the API or SQL is paused.

Sign-in uses the Google installed-app or loopback flow, the same allow-list as the web app. Tokens stay in the Windows credential store, not in source.

At the end of a batch it calls `POST /system/outbox/drain` (R-59), once that endpoint exists. Phase 0 does not include the worker project.
