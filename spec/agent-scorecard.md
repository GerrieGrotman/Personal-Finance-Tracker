# Agent scorecard

One line per change (R-108). Files read outside the slice, files changed, architecture-test failures before green, and whether a bug fix had to search past the slice.

| Date | Change | Files read outside the slice | Files changed | Arch-test failures before green | Notes |
|---|---|---|---|---|---|
| 2026-12-05 | Phase 0 walking skeleton | n/a, greenfield | solution, Ledger slices, hosts, spec | 0 at hand-in | First scaffold. Later rows should stay near one slice. |
| 2026-12-05 | Excel presets | Reporting `ExportTransactions` (sibling slice) | `ExportPreset` and the report docs | AT-03, once, on CI | `ExportPresetQuery` used `ExportFile` from the transaction-export slice. A filtered local architecture run had skipped AT-03, so three pushes went red. A preset-local `PresetFile` fixed it. Later pushes run the full architecture suite before the push. |
| 2026-12-05 | Outbox drain, interest cell, manual balance, import fields, Windows tray | outbox rows, desktop worker, interest report, account open | those slices, `Host.Desktop.Windows`, `docs/RUNNING.md` | 0 before each push (full suite, 91) | Drain allows only the stored Owner role. The notify-icon project is `net8.0-windows` on Windows and a library on Linux. |
| 2026-12-15 | Free-tier deploy: Google auth, SQL scripts, Bicep, OIDC workflow | hosts, identity sign-in, EF models, ADR copies | `infra/`, hosts, identity bootstrap, `docs/DEPLOY.md` | 0 before each push (full suite) | Production refuses the stub. Free Static Web Apps does not link the function app (ADR-0016). |
| 2026-12-16 | Bracket the identity schema, device-code SQL, blob deploy, desktop Google token | SQL scripts, EF model, desktop host, deploy workflow | `infra/sql/003_identity.sql`, ApplySql, Host.Desktop, `deploy.yml`, `ci.yml` | 0 before the push (full suite) | `IDENTITY` is reserved. Linux Consumption retires on 30 September 2028. |
| 2026-12-23 | Chart of accounts, allocations, triage | categories, rules, spending report, ledger allocations | chart flags, `007_chart_and_allocations.sql`, triage slices, spending query | 0 before the push (full suite, 91) | Category ids stay. Spending reads allocations and does not also add the transaction. Slip capture is not in this pass. |
| 2026-12-23 | Slip capture and manual splits | documents shell, allocations, spending, desktop worker | slip slices, `SplitTransaction`, `008_slip_capture.sql`, slips screen | 2 before green (AT-06, AT-19), then 0 (full suite, 91) | Lines can go to different accounts. Item rules stay proposed. |
