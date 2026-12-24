# Personal finance tracker

Status: living spec. Phase 0 walking skeleton is on `main` (2026-12-05).
Normative rules: `AGENTS.md` and `ARCHITECTURE.md`. This folder is the product spec.

The app replaces a spreadsheet of statements, slips and invoices with one place where a transaction shows its category, area, card, time when a source has one, and a linked document. Rules classify what is known exactly. A person only reviews the leftovers, and each decision can become a rule.

People are described by role: owner, partner, family member. Examples use fake display names and masked numbers such as `****1001`. Nothing in this repo is taken from a real statement.

## What phase 0 does

- Add an account and list accounts, in the Ledger module.
- An account has a required display name, an institution, a type, a masked number, an opening balance and date (ZAR), and an owner.
- The list is scoped. A caller sees accounts they own and accounts shared with them. The app Owner does not see another user's unshared accounts.
- Blazor WASM talks to an isolated Azure Functions API. Production sign-in is a Google ID token. Development still has the stub header. Azure resources are described in `docs/DEPLOY.md` and are created only when the owner runs that guide.

## Features

| Feature | Where it lives | When |
|---|---|---|
| Accounts list (display name, owner, joint later) | Ledger | Phase 0 starts it; joint owners and sharing UI later |
| Cards list, each card linked to an account | Ledger, Cards sub-area | Phase 1 |
| Statement import, parser per account, CSV/OFX mapping | Ledger, Statement Import sub-area | Phase 1 |
| Categories, areas, versioned rules, review queue | Categorisation | Phase 1 |
| Google sign-in, allow-list, category and account scope | Identity | Phase 1 |
| Excel export (ClosedXML), presets | Reporting | Phase 1 |
| Spending by card, Interest paid, Net balance | Reporting sub-areas | Specified now; slices with the report work |
| Documents, multi-page slips, matching | Documents | Phase 2 |
| Phone photo upload (PWA) | Host.Web | Phase 2 |
| Desktop worker (OCR, parse, bulk import) | Host.Desktop | Phase 1 host, heavier in phase 2 |
| Android capture app | Host.Android | Phase 3 |
| Gmail intake, tax year set-aside, CGT register | Documents intake, Tax | Phase 4 |

## Modules

Five deployable modules, six when Tax arrives (ADR-0002).

| Module | Schema | Owns |
|---|---|---|
| Ledger | `ledger` | Accounts, transactions, statement import, cards, dated balance snapshots |
| Categorisation | `categorisation` | Categories, areas, rules, the rules review queue |
| Identity | `identity` | Sign-in, allow-list, rights, category scope, assembling `AccessScope` |
| Reporting | `reporting` | Reports and Excel export. Net balance, spending by card and interest paid are sub-areas, not extra modules |
| Documents | `documents` | Documents, matching, and later email intake |

Phase 0 creates all five projects. Only Ledger has a slice. See `ARCHITECTURE.md` section 0.4.

## Phases

Durations are not planned here. The order is the architecture build order.

| Phase | Delivers |
|---|---|
| 0 Walking skeleton | Solution, Shared Kernel, Tier 1 architecture tests, CI, `AddAccount` and `ListAccounts` |
| 1 Core | Identity, Ledger accounts and cards and statement import, Categorisation, Reporting including Excel export and the net-balance sub-area |
| 2 Documents | Documents and matching, PWA photo upload, desktop OCR and parsing posting through the API |
| 3 Android | MAUI capture app. No new module |
| 4 Email and Tax | Intake inside Documents, Tax module, tax views in Reporting |

The product also calls out report screens (monthly position, spending by card, interest paid, net balance). Those are slices inside Reporting, not new modules. The module is created in phase 1. The report slices land with the report work, after accounts and transactions exist.

## Permissions

See `permissions.md`. Short version: category scope and account scope are applied in the query, not only in the UI. Accounts are private to their owners unless shared. The app Owner does not see unshared accounts of other users.

## Money, time, tax year

- `Money` is ZAR, `decimal`, 2 decimal places, midpoint away from zero. Credit is positive, debit is negative.
- `TransactionMoment` is a date, an optional time, and a source (statement, slip OCR, email, manual, unknown). Unknown time is blank, never `00:00`. Display in `Africa/Johannesburg`.
- `TaxYear` runs from 1 March to the end of February and is labelled by the ending year. 1 March 2026 through 28 February 2027 is tax year 2027.

## Hosts

- **API.** Isolated Azure Functions on the consumption plan, its own host name. It validates and saves. It does not run OCR or parse PDFs.
- **Web.** Blazor WebAssembly on Static Web Apps Free. The Free plan does not link this function app (ADR-0016). Review, cards, reports, Excel export, and a phone photo in the browser.
- **Desktop.** A tray app on the owner's Windows PC. OCR and statement parsing stay there so Azure compute stays inside the free grant. It is a client of the HTTP API.
- **Android.** Later. Capture only. Sync on unmetered Wi-Fi, while charging, when the API is healthy, plus Sync now.

Sign-in is Google, checked in the API, with an allow-list of invited subjects. No address is stored in this repo. The API validates the Google ID token and does not issue a token of its own. The browser sends that ID token on later calls. The stub header exists only in Development and Host.Local. Production refuses to start when the stub is on or the Google client id is missing.

## Stack

.NET. Azure SQL is the database (ADR-0007). EF Core for writes and projections (ADR-0008). Phase 0 tests use SQLite. Excel export uses ClosedXML. The desktop worker can keep calling the existing Python OCR and the first bank parser instead of rewriting them.

## Decisions since phase 0

- Original documents (slip and invoice PDFs, statements) are stored in the owner's Google Drive (ADR-0015). A slip is one PDF. JPEG, PNG and HEIC photos are combined into that PDF, one image per page. The desktop worker converts PNG and HEIC. A card-machine slip is a payment page of the same PDF. The Documents module keeps a provider-neutral `IDocumentFileStore`. The Drive adapter uses an app folder and stores the file id on the document. OAuth scope is `drive.file`. Blob or OneDrive would be a different adapter.
- The Gmail invoice watcher stays in phase 4.
- `POST /api/mcp` lets Grok Bot read and update the ledger as the household owner. Auth is `Mcp:ApiToken`. See `docs/MCP.md`.

## Open points

None that block phase 1. ADR-0012's result is: file bytes go to Drive, and the API stores the file id. A direct Functions upload was not deployed to Consumption.
