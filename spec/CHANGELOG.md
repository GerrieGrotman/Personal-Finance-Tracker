# Changelog

## 2026-12-05

- Accepted ADR-0001 through ADR-0014. The app Owner does not see unshared accounts of other users.
- Added the living spec: product overview, permissions, domain model, phase 0 schema, module notes, report shapes, desktop worker and Android.
- Phase 0 walking skeleton: Shared Kernel, five module projects, Ledger `AddAccount` and `ListAccounts` with EF Core, SQLite tests, Azure SQL as config only, Tier 1 architecture tests with canaries, `dotnet new finance-slice`, and a CI workflow.
- Google sign-in and Azure deployment are not implemented. ADR-0012's file-upload spike is still open.

## 2026-12-05 (continued)

- ADR-0015 Accepted. Original documents go to the owner's Google Drive through `IDocumentFileStore`. Scope `drive.file`. The Gmail watcher stays in phase 4.
- ADR-0012 spike: an 8 MB image and a two-page PDF stream under a 20 MB cap. Multipart is rejected by the API. File bytes go to Drive. Not deployed to Consumption.
- Ledger phase 1 slices: cards, idempotent statement import, scoped transaction list, account sharing.
- Categorisation: categories, areas, rules, the pending-rule queue, and applying approved rules when transactions are recorded.
- Reporting: `ExportTransactions` writes an xlsx for a period. Scoped. Unknown time is blank.
- Identity: allow-list, category grants, sign-in, and Google ID-token validation when a client id is configured. The stub header remains for local use.
- Every request, including the stub user id, loads account shares and category grants. A missing grant hides the categorised row. The app-owner flag does not add rows.
- Approving a rule stores a new version. `DryRunRule` previews matches. `ClassificationDecidedEvent` writes the category id onto the ledger transaction once. Rejecting a rule drops it from the queue.
- Blazor screens: sign-in, accounts with owners and sharing, cards, filtered transactions, categories and the rule queue, and Excel export. `Host.Local` serves the same endpoints for local use.
- Statement import stores card identity, an interest or fee kind, and one dated closing balance per account. A repeated import stays idempotent.
- Reports: spending by card, interest paid, net balance, and Excel presets for CGT proof and the March–February tax year. Scoped. Each can download an xlsx.
- Approving a rule raises `RuleApprovedEvent` in the categorisation outbox. Areas have a list and a screen.
- Desktop worker skeleton: SQLite job queue, idempotent poster, offline retry, and a Python parser/OCR port. The script path is configuration. The tray port is a console stand-in so the project builds on Linux.
- `POST /system/outbox/drain` delivers pending outbox rows. Only the stored Owner role may call it. The desktop worker calls it at the end of each batch.
- Opening an interest cell lists that account-month's rows.
- A balance screen stores a manual dated balance. The import screen sends card last 4, channel, kind, and the closing balance.
- `Host.Desktop.Windows` is the notify-icon adapter. It targets `net8.0-windows` on Windows and builds as an empty library on Linux. `ConsoleTray` remains the Linux tray.
- `docs/RUNNING.md` is the local run, desktop config, and go-live checklist. The scorecard records the slice-independence catch.
- Production auth is Google ID tokens. The API refuses to start in Production when the stub is on or `Auth:Google:ClientId` is missing. `X-User-Id` works only in Development and Host.Local.
- The Blazor app uses Google Identity Services when `AuthMode` is Google and sends the ID token. Sample role buttons stay on the Development stub.
- `infra/sql` holds idempotent Azure SQL scripts for Ledger, Categorisation, Identity, Documents, and Reporting, including both outboxes. `tools/ApplySql` applies them with Azure AD and refuses a password.
- ADR-0016. Static Web Apps Free and a separate Functions Consumption app. `infra/main.bicep` and `docs/DEPLOY.md` are the free-tier path. GitHub deploy uses OIDC and skips Azure until the repository variables exist.
- `Auth:BootstrapOwner` admits a single Owner when the allow-list is empty. The production API still refuses the stub.
- The identity schema is bracketed. `IDENTITY` is a reserved word, so unbracketed `identity.AllowList` failed with error 156. EF already quotes the schema. CI applies `infra/sql` on SQL Server.
- Static Web Apps default region is `eastus2`. New subscriptions are often refused in `westeurope`.
- `global.json` rolls forward to the latest installed major SDK, so a .NET 10 SDK can build the `net8.0` projects.
- `tools/ApplySql --auth devicecode` signs in with a device code when the default Azure account is the wrong one.
- The deploy workflow publishes the API zip to a private blob and sets `WEBSITE_RUN_FROM_PACKAGE`. Linux Consumption retires on 30 September 2028.
- The desktop worker sends a Google ID token. It no longer sends `X-User-Id`.
- An empty or unreadable POST body is 400. `POST /sign-in` with `{}` is still 401.
- `docs/DEPLOY.md` documents both GitHub OIDC subject forms. Add the form that includes the owner id and the repository id.
- Chart of accounts: categories keep their ids and gain a group, a type, and spending, farm, capital-gains and tax flags. `007_chart_and_allocations.sql` backfills one allocation per transaction. Spending reads allocations and does not count the transaction twice. Triage lists expenses the rules cannot place. A triage choice proposes a learned rule, which still waits for approval. Slip and slip-line tables are in the same script.
- Slip capture: `POST /slips` stores a slip and its lines. Lines plus VAT minus discount equal the total. A slip with no lines is one line. A partial read adds a remainder line for triage. Each line can go to a different accounting account. Matching a slip splits the bank transaction. An unmatched cash slip counts in spending. `POST /transactions/split` splits one purchase by hand. `008_slip_capture.sql` adds owner, date, supplier and kind. The desktop worker posts OCR results to `/slips`. Original files stay in Drive.
- Slip match suggestions: `GET /slips/{slipId}/matches` lists candidate bank transactions by amount, date, merchant and card last four. Ambiguous matches stay unconfirmed until the owner picks one. `009_slip_card_last4.sql` stores the slip card last four. The desktop OCR worker emits the `POST /slips` JSON body with line items.
- Slip PDFs: a slip original is one PDF in Drive. Photos become one page each. A card-machine slip is an extra payment page of the same PDF. Payment pages confirm the amount paid and the card last four, and they are not line items. `010_slip_pdf_pages.sql` stores the page roles. The Slips screen links the PDF.
- Slip photos: the desktop worker accepts JPEG, PNG and HEIC and converts PNG and HEIC into pages of the slip PDF. Azure does not convert the photos. CI installs the HEVC decoder plugin so the HEIC test can run on Linux.
- Any-order slips: a card-machine slip, an invoice and a bank statement can arrive separately. The same purchase is reused. A later invoice attaches lines and pages. A unique statement row links the bank transaction. Duplicates do not double-count spending. `011_slip_any_order.sql` stores file hashes and the content key.
- Staff payment splits: a payment can be marked as staff work, with an overall note and a work note on each allocation. Splits can be entered as percentages. Cents add up to the transaction total, a remainder under 100% stays on Unallocated and in triage, and CGT proof includes the work note. `012_staff_payment_splits.sql` stores the new columns.
- Deploy applies `infra/sql` automatically. The workflow finds the SQL server and database in the resource group, opens a temporary firewall rule, runs `tools/ApplySql --auth default`, and deletes the rule afterwards. ApplySql retries a paused database and keeps `dbo.SchemaVersions` idempotent.
- Deploy runs those SQL steps only when a file under `infra/sql` changed, or when the workflow is started by hand, so a UI-only or API-only deploy does not wake the serverless database.
- Opening balance and date are optional on Add account. Statements may be imported out of order. The current balance is the latest dated snapshot. Missing statement numbers are reported and clear when those statements are imported. `013_optional_opening_balance.sql` makes the opening columns nullable and stores statement headers.
- Original statement files are stored through `IStatementFileStore` (Drive, local disk, or memory) and downloaded from `GET /statements/{statementId}/file`. Duplicate uploads reuse the SHA-256 copy. `014_statement_documents.sql` adds nullable file metadata on `ledger.Statements`.
- `POST /api/mcp` is a Streamable HTTP MCP adapter. It requires `Mcp:ApiToken`, runs as the household owner, and exposes ledger read and write tools over the existing CQRS endpoints.
- MCP `list_triage` and `get_monthly_summary` return JSON errors instead of an HTTP 500 when a query fails. Empty ledgers skip the allocations scan. Home improvements are capital-gains accounts. `get_cgt_proof` returns structured items. Import tools `import_statement`, `import_rules` and `import_slip_reference` load history. `015_slip_references.sql` stores external slip links.
- MCP `tools/list` keeps write tools. `annotations` is always an object with `readOnlyHint` true or false. Documents uses `ConnectionStrings:Ledger` when `ConnectionStrings:Documents` is empty. MCP tool failures return `isError` with a redacted exception type and message.
- Monthly interest includes rows allocated to the Interest accounting account. CGT proof uses the February ending tax year, positive costs, and slip links. Slip references accept a zero amount and an omitted date. `016_rule_match_and_slip_lengths.sql` widens slip notes and links and stores rule `matchMode`. `import_statement` `allocatedCount` counts rule and explicit allocations.
- Slip insert stores `MatchedTransactionId`. Re-importing a slip reference updates `Bucket` and `MatchedTransactionId` in place when they changed.
- Unhandled exceptions return a JSON 500 with CORS headers, naming the exception type and a short masked message.
- SQL connections retry while the free database resumes from pause.
- Sign-in hides the Google button once signed in, offers sign out, keeps the session across reloads, and shows the Google email.
- Add account and Add card accept full numbers, stored encrypted with a plain last-four column for matching. See `docs/ACCOUNT-NUMBERS.md`.
