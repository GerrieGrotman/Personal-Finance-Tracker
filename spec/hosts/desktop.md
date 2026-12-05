# Desktop worker

A .NET tray app on the owner's Windows PC. It is not named after the machine. It is a client of the public HTTP API and never opens the database (R-80).

It hosts the heavy work, so the Azure Functions app stays inside the free grant:

- OCR, calling the existing Python OCR process.
- Statement parsing. `IStatementParser` is a port. One adapter per bank format. The first adapter is the existing PDF parser. A generic CSV/OFX mapper stores a column mapping per account, so another bank usually needs no new code.
- Bulk import. Jobs wait in a local queue and retry when the API or SQL is paused.

Sign-in uses the Google installed-app or loopback flow, the same allow-list as the web app. Tokens stay in the Windows credential store, not in source.

At the end of a batch it calls `POST /system/outbox/drain` (R-59), once that endpoint exists.

`Host.Desktop` is the skeleton: a SQLite job queue, a tray port (`ConsoleTray` in this build), and an HTTP poster that sends `X-Idempotency-Key`. A failed post stays queued and is tried again. The same key is not posted twice. At the end of each batch it calls `POST /system/outbox/drain`. `PythonTool` runs `Desktop:PythonScript` (environment `DESKTOP_PYTHON`) for parsing and OCR. That script is not in the repo. `Host.Desktop` uses `ConsoleTray`. On Windows, `Host.Desktop.Windows` is a `net8.0-windows` notify-icon adapter (`WindowsNotifyTray`) and is the tray process. On Linux that project builds as an empty `net8.0` library so CI still passes.
