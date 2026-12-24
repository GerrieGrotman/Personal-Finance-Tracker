# Finance app — ARCHITECTURE.md

Status: normative. Part of the living `/spec`. Last reviewed: 2026-12-05 (Africa/Johannesburg). Revised 5 Dec 2026 for the agent-first goal (section 0): uniform slices, outbox as a reference pattern, agent-first practices (section 16).
Audience: coding agents and humans. Read this file before changing anything under `src/` or `tests/`.

Key words **MUST**, **MUST NOT**, **SHOULD**, **MAY** are used as in RFC 2119.
Rules have IDs (`R-nn`). Architecture tests have IDs (`AT-nn`). A rule without a test is a smell: add the test or an ADR explaining why not.

---

## 0. Why this architecture: built for AI agents to maintain

**Goal (Owner, 5 Dec 2026).** This is a *deliberately a bit overkill* architecture. It serves two purposes at once: (1) a real personal finance app, and (2) a **learning reference for building client-scale systems** in a world where AI agents write and maintain most of the code. The question it explores: *what structure keeps changes quick and code quality high as a project matures, when the main author is an agent?* It must still not be pointlessly big.

Hypothesis, to be tested on this app (see 16.8): freeform code degrades as the project grows because each change needs more of the app in the agent's head. A strict, uniform structure shrinks what an agent must know per change.

### 0.1 Why it works for agents

| Property | How the structure delivers it | Effect for an agent |
|---|---|---|
| **Bounded context per change** | A slice (one folder pair) holds the whole use case. The module's `README.md`/`AGENTS.md` hold its contract and invariants. The Shared Kernel is small and fixed. `Contracts` are the only thing other modules expose | To change `ConfirmMatch` it reads one slice, one module README, the Shared Kernel and one golden example. It does not need Ledger, Tax or the hosts. Fewer tokens in, fewer wrong assumptions |
| **Uniform shapes** | Every feature is a slice with the same files and the same command/query shape (R-45), scaffolded by a template. One naming scheme. One golden example per pattern | The agent copies a known shape instead of inventing one. Less bad code to rewrite, and reviews compare like with like |
| **Fast mechanical feedback** | Compiler (references, `internal`), analyzers, architecture tests with failure messages that give the rule, the reason and the fix, SpecCheck, slice tests | Mistakes surface in seconds with an instruction, not in review a week later. The agent self-corrects in the loop |
| **Debuggable by construction** | One entry point per use case, a correlation id from request through outbox to consumers, stable error codes, structured logs naming module and slice (section 17) | A bug report maps to one slice and one log trail. The agent does not search the whole codebase |
| **Spec stays true** | Slice tests are the executable spec. Module READMEs and the slice index are checked or generated (AT-16, SpecCheck) | Documentation an agent reads is never far from the code |

### 0.2 Honest costs

- **More files per feature.** A trivial CRUD operation becomes about 7 files (command, validator, handler, endpoint, test, plus aggregate and port when new). The scaffold generates them; the cost is reading and reviewing, not typing.
- **Ceremony on trivial things.** Uniformity is chosen over minimalism (ADR-0003). A flat CRUD app would be less code today. The payoff is expected later, in a bigger or longer-lived system.
- **Architecture tests need upkeep** and can annoy. Every rule has a canary and an actionable message to keep it useful, not a nuisance.
- **Not proven.** The agent benefits (tokens, rework, debugging) are a hypothesis on this app. Section 16.8 proposes a small scorecard to measure them, so the learning can be taken to client systems with evidence.
- **Right-sizing.** Module count stays small (5, 6 with Tax) so the number of contracts, schemas and READMEs an agent must hold stays low (ADR-0002).

### 0.3 Where to start (for agents)

Read `AGENTS.md`, then section 16.4 (context-loading guide) to find the few files your change needs. Do not read this whole file.

### 0.4 Phase 0 as built (2026-12-05)

The walking skeleton is on `main`. Where the code differs from the target in this file, this is why:

- **Slice.** Phase 0 ships `Ledger/AddAccount` and `Ledger/ListAccounts` (display name and owner), not `ImportStatement` → `ListTransactions`. The Owner asked for accounts first. Statement import needs parsers and is phase 1. ADR-0010 is satisfied by this slice being green in CI.
- **App Owner and unshared accounts.** Decided 2026-12-05: each user's accounts are private to their owner unless shared, and the app Owner does **not** see unshared accounts of other users. `IsAppOwner` does not bypass `AccessScope` (R-61, ADR-0014).
- **Five module projects exist before their features.** R-13 still forbids empty modules in later phases. Phase 0 creates Ledger, Categorisation, Identity, Reporting and Documents so the solution layout and the Tier 1 tests cover the approved map. Only Ledger has a slice, a schema and a table. The other four are shells: no use cases, no tables.
- **Tests use SQLite.** CI is Linux, so there is no LocalDB, and Testcontainers is not required for this skeleton. Azure SQL remains the deploy target (connection string only; nothing is deployed). The EF model uses schema `ledger` on SQL Server and drops the schema name on SQLite, which has none.
- **Golden examples may be `planned`.** R-102 already says a missing slice is marked `planned`. The sample test in 10.8 required five existing directories. The implemented AT-16 ignores a line that says `planned` and fails if a line that does not say `planned` has no slice folder.
- **Hosts.** `Host.Api` (isolated Azure Functions) and `Host.Web` (Blazor WASM) exist. `Host.Desktop` and `Host.Android` do not; they arrive with those phases. Google sign-in is a stub (`Auth:Mode=Stub`, `X-User-Id`). No secrets are stored.
- **ADR-0012 result (2026-12-05).** File bytes do not go through Functions. An 8 MB image and a two-page PDF stream locally under a 20 MB cap; `HttpRequestData` is not a stream. The host rejects multipart. Originals go to Drive (ADR-0015). `ISender` is injected into the endpoint so the host does not reference `BuildingBlocks.Application`. The spike was not deployed to Consumption (no Azure subscription in that run).
- **ADRs** are files in `spec/adr/` and the same files in `docs/adr/`. SpecCheck fails if the two copies differ.
- **SDK analysers.** `Directory.Build.props` sets `AnalysisMode` to `None`. The latest CA rules (for example CA1822) fail the build on the shapes in this file. Nullable, the banned-API analyser and the Tier 1 tests are the gates. Turn CA rules back on when they are tuned, not before.
- **AT-19** matches `Account` inside names such as `ListAccounts` and `accountColumn`. A trailing word boundary would miss those.
- **Slice template post-action.** `dotnet new finance-slice` does not run SpecCheck itself. A script post-action asks for confirmation and then runs in the output folder, which blocks CI. After scaffolding, run `dotnet run --project tools/SpecCheck -- --fix-index` from the repo root.
- **Document bytes (ADR-0015, 2026-12-05).** Original files go to the owner's Google Drive through `IDocumentFileStore`. The API stores the file id. The Gmail watcher stays in phase 4.
- **Not in this run:** the `finance-module` template, `tools/OutboxAdmin`, PublicAPI analyser files, a generated OpenAPI pipeline (the checked-in `spec/api/openapi.json` is hand-written for the two account routes), and Azure deployment.

### 0.5 Phase 1 so far (2026-12-05)

The four shells in 0.4 now have slices. This is the part that is true in the code:

- **Request scope.** `ComposedAccessScopeProvider` runs for every request, including `X-User-Id`. It loads `IAccountAccessQueries` and the allow-list category grants. `SeesAllCategories` is true only when the stored role is Owner. `IsAppOwner` does not add accounts or categories. Transaction queries call `ApplyCategories`. An unscoped transaction query fails AT-06.
- **Category write-back.** A matching auto rule raises `ClassificationDecidedEvent`. Ledger `OnClassificationDecided` sets `CategoryId` only while the row has none.
- **Rule versions.** Approve stores a new version and marks the previous row superseded. Reject marks it superseded and leaves the queue. `DryRunRule` returns descriptions the caller can already see. It does not approve the rule.
- **Web UI.** `Host.Web` is Blazor WebAssembly: sign-in, sample roles, accounts (owners and sharing), cards, filtered transactions, categories and the rule queue (dry run, approve, reject), and Excel export. `Host.Local` dispatches the same `IEndpoint` list over HTTP so the UI can run without the Functions CLI. The Functions host remains `Host.Api`. Sample users `owner-subject`, `partner-subject` and `family-subject` are seeded only when `Identity:SeedSampleUsers` is true.
- **Statement facts.** An imported row stores a card channel. A last-4 matches an active card on that account; otherwise the row is Cash, EFT/debit order, or Unknown. `TransactionKind` separates interest charged, interest rebate, interest received and fees from ordinary spend. Each import writes one dated closing balance per account (`BalanceSnapshots`). Posting the same statement again does not add a second row or a second snapshot.
- **Reports.** Spending by card, interest paid (headline, account × month net of rebates, insight lines, detail when a cell is opened), net balance (household, per owner, monthly trend) and Excel presets for CGT proof and the March–February tax year. Each applies account scope again. Category buckets are `farm`, `tax`, `employee-ra` and `capital-gain`. A manual dated balance is `RecordBalance`. The import screen sends card last 4, channel, kind, and the closing balance.
- **Rule approval and areas.** `RuleApprovedEvent` is stored in the categorisation outbox in the same save as the new rule version. `ListAreas` and the Areas screen list place names.
- **Desktop worker.** `Host.Desktop` keeps a SQLite job queue, retries a failed post, and will not post the same idempotency key twice. Parsing and OCR call an external Python script named by `DESKTOP_PYTHON`. The script is not in the repo. `ConsoleTray` is the Linux tray. `Host.Desktop.Windows` is the notify-icon adapter and is built as `net8.0-windows` only on Windows; on Linux the project is an empty library so CI still passes. Each batch ends with `POST /system/outbox/drain`, which only the stored Owner role may call. `docs/RUNNING.md` is the local run and the go-live checklist.

### 0.6 Free-tier deploy (2026-12-15)

- **Auth.** Production validates Google ID tokens (`GoogleIdTokenValidator`, `Auth:Google:ClientId`). The API refuses to start in Production when `Auth:Mode` is Stub or the client id is missing. `X-User-Id` is accepted only when the host environment is not Production. The Blazor app loads Google Identity Services and sends `Authorization: Bearer`. The desktop worker sends the same bearer token, from `DESKTOP_ID_TOKEN` or a loopback Google sign-in. It does not send `X-User-Id`. `Auth:BootstrapOwner=true` stores the first successful subject as Owner only while `[identity].AllowList` is empty.
- **SQL.** `infra/sql` is the idempotent schema for Ledger, Categorisation, Identity, Documents, Reporting, and both outboxes. `tools/ApplySql` applies it with `Authentication=Active Directory Default` and refuses `Password=`.
- **Estate.** `infra/main.bicep` creates Static Web Apps Free, a separate Linux Functions Consumption app with a system-assigned managed identity, storage used through that identity, and one serverless SQL database with `useFreeLimit` and `freeLimitExhaustionBehavior` = `AutoPause`. Application Insights is off unless the parameter says otherwise. ADR-0016: the Free static site cannot link this function app, so the browser calls the function host and CORS allows the static site origin.
- **Deploy workflow.** `.github/workflows/deploy.yml` builds, runs the architecture tests and the rest of the suite, then signs in with GitHub OIDC (`azure/login`). The deploy job does not run until the repository variables in `docs/DEPLOY.md` are set, so `main` stays green before Azure exists. `ci.yml` is unchanged.

### 0.7 Chart of accounts and allocations (2026-12-23)

- **Chart.** `categorisation.Categories` is the chart of accounts. Ids are unchanged. Each row has a group, a type, and flags for counts-in-spending, farm, capital gains and tax. Bank accounts and cards stay in Ledger.
- **Allocations.** `ledger.Allocations` holds the split of one transaction. The lines add up to the transaction amount. A purchase with no split has one line. `007_chart_and_allocations.sql` backfills one line per existing transaction. Spending reads those lines and does not also add the transaction amount.
- **Triage.** `GET /triage` lists expenses with no rule, a conflict, a mixed supplier, or disagreeing past choices. `POST /triage` assigns the account and proposes a learned rule. The rule waits for approval. Item rules match before supplier rules.
- **Slips.** Capture, line allocation, matching a slip to a bank row, manual splits, and counting an unmatched cash slip in spending are built. Unmatched slips get bank suggestions from amount, date, merchant and card last four. Ambiguous suggestions are not confirmed automatically. A slip original is one PDF in Drive, including a card-machine payment page when there is one. The desktop worker accepts JPEG, PNG and HEIC photos and converts PNG and HEIC into PDF pages. Payment pages confirm the amount and card last four and do not become line items. A card-machine slip, an invoice and a bank statement can arrive in any order. Duplicates, including a different photo of the same slip, stay one purchase. OCR stays on the desktop, and the worker posts the `POST /slips` JSON body.

---

## 1. Principle: Clean Architecture is the umbrella

The app is built as **Clean Architecture**. Everything else in this document is a *means* to it:

- **DDD**, **Modular Monolith**, **Hexagonal (ports and adapters)**, **Vertical Slices** and **uniform command/query slices (CQRS)** are the chosen ways to apply Clean Architecture to *this* app.
- When two readings of a rule conflict, the reading that best preserves the Dependency Rule wins.

### 1.1 The Dependency Rule (R-01, enforced first by AT-01)

> Source-code dependencies MUST point inward only: Frameworks & Drivers → Interface Adapters → Use Cases → Entities.
> Nothing in an inner ring may know the name of anything in an outer ring.
> Use cases MUST be independent of the UI, the database and external services (Google, Azure Blob, OCR, Gmail).

Consequences, all testable:

- `Domain` references no framework, no package, no I/O. Only `BuildingBlocks.Domain` and the BCL.
- `Application` (use cases) defines **ports** (interfaces). It never references EF Core, Dapper, Azure SDKs, ASP.NET, Google SDKs, `HttpClient` or the file system.
- `Adapters` implement ports and talk to the outside world. They reference `Application`, never the reverse.
- Hosts (Azure Functions, Blazor, WPF, MAUI) are the outermost ring: they compose, they do not contain business logic.

### 1.2 Rings mapped to this solution

| Clean Architecture ring | In this app | Project / folder |
|---|---|---|
| 1. Entities (enterprise + domain rules) | Aggregates, value objects, domain events, domain services per bounded context | `FinanceApp.<Module>.Domain`, `FinanceApp.BuildingBlocks.Domain` |
| 2. Use Cases (application rules) | Command and event-consumer handlers, validators, **ports**; the query and result *contracts* | `FinanceApp.<Module>.Application` (`Slices/<UseCase>/`, `Ports/`) |
| 3. Interface Adapters | HTTP endpoints (controllers/presenters), SQL repositories, **query handlers** (read projections), Google/Blob/Gmail/OCR gateways, mappers | `FinanceApp.<Module>.Adapters` (`Slices/<UseCase>/`, `Persistence/`, `Google/`, `Blob/`, ...) |
| 4. Frameworks & Drivers | Azure Functions host, Blazor WASM, WPF tray app, MAUI app, EF Core, Dapper, Azure SQL, Blob SDK, Google SDK, the Python OCR process, DI composition | `FinanceApp.Host.*`, NuGet packages, `infra/` |
| Published language (edge of ring 2) | Integration events and the small public API of each module | `FinanceApp.<Module>.Contracts` (depends on nothing) |

### 1.3 How each pattern serves the Dependency Rule

| Pattern | Role in Clean Architecture | Rule it creates |
|---|---|---|
| DDD | Fills ring 1 with a model per bounded context, so entities stay small and owned | R-10 |
| Modular Monolith | Applies the Dependency Rule *between* modules: a module is a plug-in to others only through `Contracts` | R-20..R-24 |
| Hexagonal (ports and adapters) | The mechanism that inverts dependencies at the edges: ring 2 owns the interface, ring 3 implements it | R-30..R-33 |
| Vertical Slices | Organises ring 2 (and its ring 3 mirror) by use case, so each use case is independent of UI, DB and sibling use cases, and every feature has the same shape | R-40..R-46 |
| Uniform CQRS | Every feature is a command (through an entity, ring 1) or a query (thin read adapter), without a second database | R-50..R-54 |
| Outbox (reference pattern) | Inverts the dependency on messaging: modules enqueue to an abstraction in the same transaction, delivery is an adapter, drained without a frequent timer | R-55..R-59 |

### 1.4 Diagram

```mermaid
flowchart TB
  subgraph R4["Ring 4: Frameworks and Drivers"]
    HostApi["Host.Api (Azure Functions)"]
    HostWeb["Host.Web (Blazor WASM)"]
    HostDesktop["Host.Desktop (WPF tray)"]
    HostAndroid["Host.Android (MAUI)"]
  end
  subgraph R3["Ring 3: Interface Adapters (per module)"]
    Http["Slices/*: Endpoints and query handlers"]
    Sql["Persistence: EF Core (Dapper only if needed)"]
    Ext["Google, Blob, Gmail, OCR-worker API"]
  end
  subgraph R2["Ring 2: Use Cases (per module)"]
    Slices["Slices/*: command, handler, validator"]
    Ports["Ports: repositories, file store, clock"]
  end
  subgraph R1["Ring 1: Entities (per module)"]
    Domain["Aggregates, value objects, domain events"]
  end
  HostApi --> Http
  HostApi --> Sql
  Http --> Slices
  Sql --> Ports
  Ext --> Ports
  Slices --> Domain
  Ports --> Domain
```

---

## 2. Bounded contexts (modules)

This section has two views. The **target map** is the DDD view: ten bounded contexts. The **deployable modules** are what we actually build first: **start with 5 (6 with Tax), and split later when a boundary proves itself** (ADR-0002). A bounded context that is not yet its own module lives as a **sub-area** of a deployable module: its own folders, its own aggregates, no shared aggregates, talking to its neighbours through ports and domain events as if the split had already happened.

Classification follows DDD strategic design: **core** = where this app is different from any other finance app, **supporting** = needed, bespoke but not differentiating, **generic** = buy or keep boring.

### 2.0 Deployable modules (what the solution contains)

| Module (project prefix) | Schema | Hosts these bounded contexts as sub-areas | Created in |
|---|---|---|---|
| **Ledger** (`FinanceApp.Ledger`) | `ledger` | Ledger/Transactions, Accounts, Statement Import, Cards | Phase 1 |
| **Categorisation** (`FinanceApp.Categorisation`) | `categorisation` | Categories, areas, rules, review queue for rules | Phase 1 |
| **Identity** (`FinanceApp.Identity`) | `identity` | Google sign-in, allow-list, rights, category scopes, account-share lookup for `AccessScope` | Phase 1 |
| **Reporting** (`FinanceApp.Reporting`) | `reporting` | Reports, Excel export, presets, Spending by card, Interest paid, **Net balance** (a sub-area, not a seventh module) | Phase 1 |
| **Documents** (`FinanceApp.Documents`) | `documents` | Documents, Matching, Email intake (as a driving adapter) | Phase 2 |
| **Tax** (`FinanceApp.Tax`) | `tax` | SARS year, set-aside, CGT improvements register | Phase 4 |

Display names in the pitch: *Ledger & Import*, *Rules & Categorisation*, *Identity & Access*, *Reporting & Export*, *Documents & Matching*, *Tax*.

- **R-14** A sub-area MUST have its own folder under `Domain/`, `Application/Slices/` and `Adapters/` (for example `Domain/Matching/`, `Slices/Matching…`), MUST NOT share an aggregate with another sub-area, and MUST NOT query another sub-area's tables. Cross-sub-area reads go through an `Application` port; cross-sub-area reactions go through domain events. That keeps the split cheap.
- **R-15a** **Why few modules (agent terms).** Each module adds a contract to keep stable, a schema, a README/AGENTS pair, events to trace and tests to keep honest, and each module boundary an agent must reason across costs context. Too many modules push every change across boundaries and into more files; too few make a module too big to summarise in one README. The target is a module whose README (purpose, contracts, invariants, events) fits in about two screens, and a typical change that touches one slice in one module. That is 5 modules (6 with Tax) for this app (ADR-0002). Net balance stays a Reporting sub-area, not a seventh module (R-15, ADR-0014).
- **R-15** Split a sub-area into its own module only when one of these happens: two people (or agents) keep colliding in it, it needs a different release or scaling rhythm, its model language diverges from its neighbour, its module has more than about 40 slices, or its README no longer fits in about two screens or agents routinely need to read another sub-area's code to change this one. Record the split as an ADR.

The ten-row table below is the **target map**: read "Module" as bounded context. In phase 1 the contexts marked in 2.0 share a module, and their "Publishes/Consumes" events are dispatched in-process as domain events inside that module.

| Module | Schema | Type | Owns | Public API (Contracts) | Publishes | Consumes |
|---|---|---|---|---|---|---|
| **Ledger** | `ledger` | Supporting | **Accounts list** (user-given **display name**, bank, type, masked number as a secondary label, ZAR, opening balance and date, owner(s), joint allowed); transactions; classification snapshot; **dated balance snapshots**; cards belong to an account | `ILedgerQueries` (search, totals, spending-by-card, interest-by-account, balances, net balance; always category- and account-scoped), `IAccountAccessQueries` | `TransactionsRecordedEvent`, `AccountChangedEvent`, `BalanceRecordedEvent` | `StatementImportedEvent`, `ClassificationDecidedEvent`, `UserChangedEvent` |
| **StatementImport** | `statements` | Supporting | Statements (account, number, period, file hash), idempotent import; **parser selected per account**; one `IStatementParser` adapter per bank/format (FNB PDF first; generic CSV/OFX with saved column mappings per account) | `IStatementImportApi` (used by the desktop worker via HTTP) | `StatementImportedEvent` | — |
| **Documents** | `documents` | Supporting | Documents with 1..n pages (invoice, payment slip, other), uploader, OCR result, **link-status projection**, file storage ref | `IDocumentsApi` (submit from email, add page) | `DocumentSubmittedEvent`, `DocumentOcrCompletedEvent` | `MatchSuggestedEvent`, `MatchConfirmedEvent`, `MatchRemovedEvent` |
| **Matching** | `matching` | **Core** | Match candidates and matches, scoring (amount, date window, time, merchant, card), split across slips, manual link/unlink | `IMatchingQueries` | `MatchSuggestedEvent`, `MatchConfirmedEvent`, `MatchRemovedEvent` | `TransactionsRecordedEvent`, `DocumentOcrCompletedEvent` |
| **Categorisation** | `categorisation` | **Core** | Categories, areas, rules (rule/me/manual/learned/ai-suggested), versions, rule proposals (review queue for rules), CGT flag logic | `ICategorisationQueries` (category catalogue) | `ClassificationDecidedEvent`, `RuleApprovedEvent` | `TransactionsRecordedEvent` |
| **Tax** | `tax` | **Core** | SARS year (1 Mar to end Feb), 20% set-aside on income categories, SARS payments, **CGT improvements register** (farm improvements strictly separate from farm equipment), CGT running total | `ITaxQueries` | — | `TransactionsRecordedEvent`, `ClassificationDecidedEvent` |
| **Cards** | `cards` | Supporting | Card list (last 4 or mask pattern, label, active); **a card MUST belong to an account** (required, editable in the Cards list; spend rolls up to that account) | `ICardsApi.Resolve(mask)` | `CardChangedEvent` | `AccountChangedEvent`, `UserChangedEvent` |
| **Identity** | `identity` | Generic (+ bespoke scope) | Google sign-in, allow-list, users, rights (upload, view, edit category), **category scopes**, assembles **account access** into `AccessScope` via `IAccountAccessQueries` | `IAccessScopeProvider`, `AccessScope`, `ICurrentUser` | `UserChangedEvent` | — (calls Ledger `IAccountAccessQueries`) |
| **Reporting** | `reporting` | Supporting | Monthly position, bullet report, Excel export (ClosedXML), export presets, **Spending by card**, **Interest paid**, **Net balance** (sub-area) | — (read-only) | — | — (calls other modules' query APIs, including `ILedgerQueries`) |
| **Intake** | `intake` | Generic | Gmail watcher (named senders), email to document, digests | — | — | — (calls `IDocumentsApi`) |

Refinements and rules of thumb:

- **R-10** A module MUST own its model and data. Categories are *owned* by Categorisation; other modules store a category id, never a copy of the catalogue logic.
- **R-11** The review queue is a **screen**, not a module. Its tabs are composed by the host from `Categorisation` (mapping rules), `Matching` (unmatched documents) and `Ledger` (unclassified). No cross-module joins.
- **R-12** Reporting MAY call other modules' *public query APIs*. It MUST NOT read their tables. If that becomes slow, Reporting grows its own projection fed by events.

**Spending by card** (decided 5 Dec 2026). A query slice `GetSpendingByCardMonth` in Reporting & Export. Reporting reads Ledger (and the Cards list) through a port (`ILedgerQueries`), never Ledger tables (R-12).

- Matrix: card rows (last 4 digits + label and owner from the Cards list) by month columns, with row and column totals. Extra rows: Cash, EFT/debit order, Unknown card.
- Spending only: transfers, card payments (the cheque-to-card settlement), Tax and Employee RA are excluded, consistent with the existing spending categories.
- Always scoped (R-60): exports, totals and the drill-down list only include categories the user may see. Filters: period, and include or exclude farm.
- Clicking a cell drills down to that card-month's transactions (via `ILedgerQueries`). The matrix itself can be exported to Excel (ClosedXML).
- This is possible because FNB credit-card statements print the card number on each transaction, so Cards list matching (last 4 or mask) can attribute spend to a card. The slice ships with the report views (plan phase 5); the Reporting module itself is created in phase 1.

**Interest paid** (decided 5 Dec 2026; page layout confirmed the same day). A query slice `GetInterestByAccountMonth` in Reporting & Export. Reporting reads Ledger through a port (`ILedgerQueries`), never Ledger tables (R-12). Accounts are shown by **display name**. Scope: category and account (R-60, R-61a), with an optional owner filter.

- **Headline:** net interest for the selected period, the monthly average, and which account carries most of it (for example "Card is 69%").
- **Month table:** one row per month, one column per account (net of rebates), a Total column and a totals row. Totals also roll up by tax year (Mar–Feb, `TaxYear`). Missing statements show **not filed**; months before the account existed show **n/a**.
- **Insight bullets** (auto-generated, short, under the table): this tax year compared with last; the highest month per account; rebate changes (for example the FNB overdraft rebate dropped from about 7% in Jul 2026 and has been gone since Sep 2026); and data gaps.
- **Expand:** the charged / rebate / received columns, and the trend chart, are hidden until expanded. Clicking a net cell drills down to that account-month's interest transactions. Fees stay out of the default view and are an optional second view. Excel export includes the visible table (and detail columns when expanded).
- Interest is identified by a system category `Interest` that Categorisation rules assign, so it is kept out of normal spending totals but remains reportable. The slice ships with the report views (plan phase 5).

**Accounts, multi-bank import and net balance** (decided 5 Dec 2026).

- **Accounts list** in Ledger, maintained like Cards. Fields: a required user-given **display name** (for example "My FNB cheque", "Partner Capitec savings"), bank/institution, type (cheque, credit card, savings, home loan, vehicle finance, investment or RA, cash), masked number, currency ZAR, opening balance and date. The display name is what every screen, report and export shows; the masked number is a secondary label only (lists, import, matching). **Owner(s):** one or more users; joint is allowed (for example owner, partner, or joint). Anyone with an account can add further accounts, including at another bank.
- **Cards MUST be linked to an account.** The link is required and is edited in the Cards list. Ownership follows the account. Card reports (Spending by card) can roll up to the linked account's display name.
- **Bank-agnostic import.** `IStatementParser` is a port in Statement Import (not a Desktop-only type). One adapter per bank/format. FNB PDF is first. A **generic CSV/OFX mapper** stores a column mapping per account, so a new bank usually needs no code: pick CSV or OFX, map columns once, reuse. The account record selects its parser. Adding a format that the generic mapper cannot handle is a new adapter plus a golden-example pattern (R-101). The desktop worker remains the host that runs parsers and posts through `IStatementImportApi`.
- **Balances.** Each imported statement writes a dated **balance snapshot** (closing balance) on the account. Accounts without statements (cash, a loan, an investment) take **manual** dated balance entries.
- **Net balance** is a **Net balance sub-area of Reporting**, not a seventh module (R-15, ADR-0014). It is simply the **sum of the balances of all accounts** the viewer may see. Example: cheque +R2,000 and card −R6,000 is a net balance of −R4,000. A loan or investment is included only if it is added as an account with a balance. There are no separate manual assets or liabilities, and no stale-value flag. Slices such as `GetNetBalance` and `GetNetBalanceTrend` read dated balance snapshots through `ILedgerQueries`. Split out later only if R-15 triggers.
- Views: **Net balance** per owner, and **Household net balance** for the combined household, respecting account sharing (R-61a). A monthly trend built from dated statement closing balances (and manual dated balances for accounts that have no statements). A breakdown per account, each with its **as of** date. Excel export.
- **Reports already specified** (Spending by card, Interest paid, and transaction/spending lists) MUST filter by account access, with an optional owner filter. A totals-only share contributes to totals and to net balance, but cell drill-down and transaction lists are denied.

- **R-13** Modules are created when their phase starts. Empty placeholder modules MUST NOT exist. Phase 0 is the recorded exception in section 0.4: the five module projects exist as shells so the solution matches the approved map. Later phases MUST NOT add a module with no use case.

### 2.1 Build order

| Phase | Modules created |
|---|---|
| 0 Walking skeleton | Solution, BuildingBlocks (Shared Kernel), five module projects, Tier 1 architecture tests, CI gate, one end-to-end account slice (`AddAccount` and `ListAccounts`, account-scoped). See 0.4. |
| 1 Core | Identity, Ledger (incl. Accounts, Statement Import, Cards), Categorisation, Reporting (Excel export, Net balance sub-area) |
| 2 Documents | Documents (incl. Matching) |
| 3 Android | no new module (Android is a host/client of Documents) |
| 4 Email and Tax | Intake (adapter inside Documents), Tax module (and Tax's views in Reporting) |

### 2.2 Event flow

```mermaid
flowchart LR
  StatementImport -- StatementImportedEvent --> Ledger
  Ledger -- TransactionsRecordedEvent --> Categorisation
  Ledger -- TransactionsRecordedEvent --> Matching
  Ledger -- TransactionsRecordedEvent --> Tax
  Categorisation -- ClassificationDecidedEvent --> Ledger
  Categorisation -- ClassificationDecidedEvent --> Tax
  Documents -- DocumentOcrCompletedEvent --> Matching
  Matching -- MatchSuggested/Confirmed/Removed --> Documents
  Intake -. IDocumentsApi .-> Documents
  Reporting -. query APIs .-> Ledger
  Reporting -. query APIs .-> Tax
  Identity -. AccessScope .-> Ledger
```

Dashed = synchronous in-process call through a public API. Solid = event. Events between contexts in the same deployable module are domain events dispatched in-process; events between modules are integration events (section 5.1).

---

## 3. Solution and folder layout

```
/
├─ AGENTS.md                         short agent rules, points here
├─ ARCHITECTURE.md                   this file
├─ .cursor/rules/architecture.mdc    always-on rule that points at AGENTS.md and this file
├─ .github/                          PULL_REQUEST_TEMPLATE.md, CODEOWNERS, workflows/ci.yml
├─ Directory.Build.props             warnings as errors, analyzers, nullable
├─ Directory.Packages.props          central package versions
├─ .editorconfig                     analyzer severities (errors, not suggestions)
├─ BannedSymbols.Domain.txt          banned APIs in Domain/Application
├─ global.json
├─ FinanceApp.sln
├─ spec/                             LIVING SPEC (source of truth)
│  ├─ overview.md, domain-model.md, db-schema.md
│  ├─ modules/<Module>.md            one per module: purpose, contract, rules, examples
│  ├─ api/openapi.json               generated from code, checked in
│  ├─ golden-examples.md             registry of golden slices (16.2)
│  ├─ agent-scorecard.md             per-change measurements (16.8)
│  ├─ generated/slices/<Module>.md   test names per slice, generated (16.5)
│  ├─ security/unscoped-queries.txt  reviewed allow-list for AT-06
│  ├─ acceptance/*.feature|.md       given/when/then examples that run as tests
│  ├─ adr/NNNN-title.md              decision records
│  └─ CHANGELOG.md
├─ templates/                        dotnet new: finance-module, finance-slice
├─ tools/SpecCheck/                  spec-sync checker and slice-index generator, used by CI
├─ tools/OutboxAdmin/                inspect, drain and re-queue outbox messages (R-114)
├─ infra/                            Bicep or azd for the Azure free tier
├─ src/
│  ├─ BuildingBlocks/
│  │  ├─ FinanceApp.BuildingBlocks.Domain/          SHARED KERNEL (section 12): Money, TransactionMoment, TaxYear, UserId, CategoryId; plus Entity, AggregateRoot, ValueObject, Result, IDomainEvent
│  │  ├─ FinanceApp.BuildingBlocks.Application/     ICommand, IQuery, handlers, AccessScope, ICurrentUser, IClock
│  │  ├─ FinanceApp.BuildingBlocks.Contracts/       IIntegrationEvent, shared primitives
│  │  └─ FinanceApp.BuildingBlocks.Infrastructure/  outbox, inbox, event bus, SQL helpers, IEndpoint, ScopeSql
│  ├─ Modules/
│  │  └─ Documents/                                 (example; same shape for every module; Documents arrives in phase 2)
│  │     ├─ FinanceApp.Documents.Contracts/         public: events, API interface, HTTP DTOs
│  │     ├─ FinanceApp.Documents.Domain/            internal
│  │     ├─ README.md, AGENTS.md                    module docs for humans and agents (16.1, AT-16)
│  │     ├─ FinanceApp.Documents.Application/       internal
│  │     │  ├─ Ports/                               IDocumentRepository, IFileStore, ...
│  │     │  └─ Slices/UploadDocument/               UploadDocumentCommand/Handler/Validator
│  │     └─ FinanceApp.Documents.Adapters/          internal, except DocumentsModule
│  │        ├─ Slices/UploadDocument/               UploadDocumentEndpoint
│  │        ├─ Slices/ListDocuments/                ListDocumentsQueryHandler, ListDocumentsEndpoint
│  │        ├─ Persistence/                         DbContext, repositories, migrations (schema documents)
│  │        ├─ Blob/                                IFileStore adapter
│  │        └─ DocumentsModule.cs                   AddDocumentsModule(): the only public type
│  ├─ Hosts/
│  │  ├─ FinanceApp.Host.Api/                       Azure Functions isolated: composition root
│  │  ├─ FinanceApp.Host.Web/                       Blazor WASM (PWA)
│  │  ├─ FinanceApp.Host.Desktop/                   WPF tray app, plus Desktop.Core and Desktop.Adapters
│  │  └─ FinanceApp.Host.Android/                   MAUI, plus Android.Core and Android.Adapters
│  └─ Clients/FinanceApp.ApiClient/                 generated from spec/api/openapi.json, shared by all clients
├─ tests/
│  ├─ FinanceApp.ArchitectureTests/                 AT-01, AT-02, AT-11, AT-06 + canaries (Tier 1); the rest when needed (Tier 2)
│  ├─ FinanceApp.ArchitectureTests.Canaries/        deliberate violations proving each rule can fail
│  ├─ Modules/<Module>/{Domain.Tests, Application.Tests, Adapters.IntegrationTests}   each with Slices/<UseCase>/<UseCase>Tests.cs
│  ├─ FinanceApp.AcceptanceTests/                   runs spec/acceptance examples
│  └─ FinanceApp.Api.ContractTests/                 OpenAPI and PublicAPI surface checks
```

### 3.1 Project reference rules (R-02)

| Project | MAY reference | MUST NOT reference |
|---|---|---|
| `BuildingBlocks.Domain` | nothing | everything else |
| `BuildingBlocks.Application` | `BuildingBlocks.Domain` | Infrastructure, any module |
| `BuildingBlocks.Contracts` | nothing | everything else |
| `BuildingBlocks.Infrastructure` | `BuildingBlocks.*` | any module |
| `<M>.Contracts` | `BuildingBlocks.Contracts` | any other project |
| `<M>.Domain` | `BuildingBlocks.Domain` | any package, `<M>.Application`, `<M>.Adapters`, any other module |
| `<M>.Application` | `<M>.Domain`, `<M>.Contracts`, `BuildingBlocks.Application/Domain/Contracts`, **other modules' `Contracts`** | `<M>.Adapters`, other modules' Domain/Application/Adapters, infrastructure packages |
| `<M>.Adapters` | `<M>.Application`, `<M>.Domain`, `<M>.Contracts`, other modules' `Contracts`, `BuildingBlocks.*`, infrastructure packages | other modules' Domain/Application/Adapters |
| `Host.Api` | every `<M>.Adapters` (to call `Add<M>Module`), `BuildingBlocks.Infrastructure`, `Contracts` | any `<M>.Domain`, any `<M>.Application` |
| `Host.Web`, `Host.Desktop`, `Host.Android` (and their `*.Core`) | `FinanceApp.ApiClient`, `<M>.Contracts`, `BuildingBlocks.Contracts` | any `<M>.Domain/Application/Adapters`, `BuildingBlocks.Infrastructure` |

**R-03** Types in `Domain`, `Application` and `Adapters` MUST be `internal`. The only public types in those assemblies are the `<Module>Module` registration class (Adapters). `Contracts` types are public. Use `InternalsVisibleTo` only from `Domain`/`Application` to the same module's `Adapters` and test projects.

---

## 4. Inside a module: hexagonal layout and vertical slices

### 4.1 Layers (R-30..R-33)

- **R-30** `Domain` holds aggregates, entities, value objects, domain events and domain services. No I/O, no clock (`DateTime.UtcNow` is banned), no random ids from inside the model (ids and time come in as parameters).
- **R-31** `Application` holds **use cases** and **ports**. A port is an interface owned by `Application` and named for what the use case needs (`IDocumentRepository`, `IFileStore`, `IClock`), not for the technology.
- **R-32** `Adapters` implement ports and drive use cases. Driving adapters: HTTP endpoints, event consumers' wiring. Driven adapters: SQL repositories, Blob, Google, Gmail, the OCR-worker API.
- **R-33** An adapter MUST NOT contain business rules. If an `if` encodes a domain rule, it belongs in `Domain`.

### 4.2 Vertical slices (R-40..R-46)

A **slice** is one use case. Its name is the use case, in the imperative for commands and `List/Get/Search` for queries: `UploadDocument`, `ConfirmMatch`, `ApproveRuleProposal`, `ListDocuments`.

- **R-40** Every use case MUST live in a folder `Slices/<UseCase>/` in `Application`, with an identically named folder in `Adapters` for its HTTP endpoint (and, for queries, its handler). The slice name is the folder name in both projects.
- **R-41** Slice contents:

| File | Project | Notes |
|---|---|---|
| `<UseCase>Command.cs` or `<UseCase>Query.cs` | Application | `internal sealed record`, implements `ICommand<T>` / `IQuery<T>` |
| `<UseCase>Validator.cs` | Application | FluentValidation, input shape only. Business rules live in Domain |
| `<UseCase>CommandHandler.cs` | Application | Commands only. Loads aggregates through ports, calls domain methods, saves |
| `<UseCase>QueryHandler.cs` | Adapters | Queries only. A read adapter: SQL projection straight to a DTO |
| `<UseCase>Endpoint.cs` | Adapters | Thin: HTTP in → command/query → HTTP out. Declares its required right |
| `On<EventName>Handler.cs` | Application | Slice for consuming an integration event (the use case is `On<EventName>`) |
| `<UseCase>Tests.cs` | `tests/Modules/<M>/…` | Required (R-46). The slice's executable spec (16.5) |

- **R-42** A slice MUST NOT reference another slice (AT-03). Shared behaviour goes to `Domain`, `Application/Ports`, or `BuildingBlocks`. Copying 5 lines between slices is better than coupling them.
- **R-43** Endpoints MUST be framework-neutral (`IEndpoint` from `BuildingBlocks.Infrastructure`), so slices never reference Azure Functions or ASP.NET types. See ADR-0012 for how the Functions host maps them.
- **R-45** **Every feature is a slice with the same shape, even trivial CRUD** (ADR-0003, reverses the earlier light-CQRS proposal). A command goes through an aggregate (R-50); a query is a projection through a query handler (R-51). There is no "simple CRUD shortcut", no `[CrudSlice]`, and no controller or service that touches tables directly. Reason: for agents, uniformity beats minimalism. They learn one shape, copy a golden example (16.2), and need no judgement about when to skip the structure, which is where freeform code starts. The cost is more files for trivial features (section 0.2), paid by the scaffold (16.3).
- **R-46** Every slice MUST have a test class `<UseCase>Tests` (AT-14); see 16.5.
- **R-44** HTTP DTOs (requests and responses) live in `<M>.Contracts/Api` and are what `spec/api/openapi.json` is generated from. Clients share them.

### 4.3 Naming

| Thing | Convention | Example |
|---|---|---|
| Project | `FinanceApp.<Module>.<Layer>` | `FinanceApp.Matching.Application` |
| Namespace | project name + folder path | `FinanceApp.Matching.Application.Slices.ConfirmMatch` |
| Command / Query | `<UseCase>Command` / `<UseCase>Query` | `ConfirmMatchCommand` |
| Handler | `<UseCase>CommandHandler` / `<UseCase>QueryHandler` | `ListDocumentsQueryHandler` |
| Domain event (internal) | `<PastTense>DomainEvent` | `DocumentSubmittedDomainEvent` |
| Integration event (public) | `<PastTense>Event` in `Contracts.Events` | `MatchConfirmedEvent` |
| Port | `I<Noun>` or `I<Noun>Repository` | `IFileStore` |
| Adapter | `<Technology><Port>` | `SqlDocumentRepository`, `DriveFileStore` |
| SQL schema | module name, lower case | `documents` |
| Test | `<Subject>_<Behaviour>` | `AddPage_with_known_hash_is_idempotent` |

### 4.4 Code shapes (illustrative, normative in structure)

Domain (ring 1):

```csharp
namespace FinanceApp.Documents.Domain;

internal sealed class Document : AggregateRoot<DocumentId>
{
    private readonly List<DocumentPage> _pages = new();

    public UserId UploadedBy { get; }
    public DocumentSource Source { get; }
    public DocumentStatus Status { get; private set; }
    public IReadOnlyList<DocumentPage> Pages => _pages;

    private Document(DocumentId id, UserId uploadedBy, DocumentSource source) : base(id)
        => (UploadedBy, Source, Status) = (uploadedBy, source, DocumentStatus.Draft);

    public static Document Start(DocumentId id, UserId uploadedBy, DocumentSource source)
        => new(id, uploadedBy, source);

    public Result AddPage(PageKind kind, FileHash hash, StorageRef file)
    {
        if (Status is DocumentStatus.Closed) return DocumentErrors.Closed;
        if (_pages.Any(p => p.Hash == hash)) return Result.Ok();      // idempotent by hash
        _pages.Add(new DocumentPage(_pages.Count + 1, kind, hash, file));
        return Result.Ok();
    }

    public Result Submit(DateTimeOffset now)
    {
        if (_pages.Count == 0) return DocumentErrors.NoPages;
        Status = DocumentStatus.Submitted;
        Raise(new DocumentSubmittedDomainEvent(Id, now));
        return Result.Ok();
    }
}
```

Use case (ring 2): command, validator, handler.

```csharp
namespace FinanceApp.Documents.Application.Slices.UploadDocument;

internal sealed record UploadDocumentCommand(
    Guid? DocumentId, PageKind Kind, string FileName, string ContentType, Stream Content)
    : ICommand<UploadDocumentResult>;

internal sealed record UploadDocumentResult(Guid DocumentId, int PageNumber);

internal sealed class UploadDocumentValidator : AbstractValidator<UploadDocumentCommand>
{
    public UploadDocumentValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ContentType).Must(t => t is "image/jpeg" or "image/png" or "application/pdf");
    }
}

internal sealed class UploadDocumentCommandHandler(
    IDocumentRepository documents, IFileStore files, ICurrentUser user, IClock clock)
    : ICommandHandler<UploadDocumentCommand, UploadDocumentResult>
{
    public async Task<Result<UploadDocumentResult>> Handle(UploadDocumentCommand cmd, CancellationToken ct)
    {
        var stored = await files.SaveAsync(cmd.Content, cmd.ContentType, ct);       // port
        var doc = cmd.DocumentId is { } id
            ? await documents.GetAsync(new DocumentId(id), ct)
            : Document.Start(DocumentId.New(), user.Id, DocumentSource.Upload);
        if (doc is null) return DocumentErrors.NotFound;

        var added = doc.AddPage(cmd.Kind, stored.Hash, stored.Ref);
        if (added.IsFailure) return added.Error;

        await documents.SaveAsync(doc, ct);   // aggregate + outbox rows (from domain events, via mapper) in one transaction (pipeline)
        return new UploadDocumentResult(doc.Id.Value, doc.Pages.Count);
    }
}
```

Read side (ring 3 query handler, no domain model, scope applied). The SQL-builder style below is the Dapper variant; the default is an EF `AsNoTracking` projection with `scope.ApplyTo(query)` (ADR-0008). The scope call and the DTO-only result are the normative parts:

```csharp
namespace FinanceApp.Documents.Adapters.Slices.ListDocuments;

internal sealed class ListDocumentsQueryHandler(ISqlConnectionFactory db)
    : IScopedQueryHandler<ListDocumentsQuery, PagedResult<DocumentListItemDto>>
{
    public async Task<PagedResult<DocumentListItemDto>> Handle(
        ListDocumentsQuery q, AccessScope scope, CancellationToken ct)
    {
        var sql = new SqlBuilder("""
            SELECT d.Id, d.Source, d.UploadedByName, d.DocumentDate, d.SupplierName, d.Amount,
                   d.CategoryName, d.LinkStatus, d.LinkedTransactionLabel, d.PageCount
            FROM documents.DocumentListView d
            /**where**/
            ORDER BY d.DocumentDate DESC
            OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY
            """);
        sql.WhereIf(q.Status is not null, "d.LinkStatus = @Status")
           .WhereIf(q.UploadedBy is not null, "d.UploadedBy = @UploadedBy");
        scope.ApplyTo(sql, categoryColumn: "d.CategoryId", ownerColumn: "d.UploadedBy");  // MUST (R-60)

        await using var conn = await db.OpenAsync(ct);
        return await conn.QueryPageAsync<DocumentListItemDto>(sql, q, ct);
    }
}
```

Endpoint (ring 3, thin):

```csharp
namespace FinanceApp.Documents.Adapters.Slices.UploadDocument;

[RequiresRight(Right.Upload)]
internal sealed class UploadDocumentEndpoint : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/documents/{documentId?}/pages");

    public async Task<EndpointResult> Handle(EndpointRequest req, ISender sender, CancellationToken ct)
    {
        var file = await req.ReadSingleFileAsync(ct);
        var result = await sender.Send(new UploadDocumentCommand(
            req.RouteGuid("documentId"), req.QueryEnum<PageKind>("kind"),
            file.FileName, file.ContentType, file.Content), ct);
        return result.ToEndpointResult();      // maps Result errors to 400/404/409
    }
}
```

Module registration (the only public type in Adapters):

```csharp
namespace FinanceApp.Documents.Adapters;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration config)
    {
        services.AddModuleCore<DocumentsModuleMarker>(config, schema: "documents");   // handlers, validators, pipeline, outbox
        services.AddScoped<IDocumentRepository, SqlDocumentRepository>();
        services.AddScoped<IFileStore, BlobFileStore>();
        return services;
    }
}
```

---

## 5. Command/query shape and messaging

Every feature is a **command** or a **query** (or an **event consumer**, which is a command triggered by an event). One shape for all of them, so an agent never has to decide how to structure a use case; it only decides *which* of three.

- **R-50** **Every command** goes through a domain aggregate: handler → port → aggregate method → save. This holds for trivial CRUD too: a card label change is `Card.Rename(...)` on a small `Card` aggregate, not an `UPDATE` in the handler (ADR-0003, AT-15). Aggregates MAY be thin; they MUST exist. Commands return a small result (ids, counts), never a domain object.
- **R-51** **Every query** is a read-only projection: `<UseCase>Query` + `<UseCase>QueryHandler` in `Adapters`, an EF `AsNoTracking` projection straight into a DTO from `Contracts/Api`. Queries MUST NOT change state and MUST NOT load aggregates. Dapper is allowed only for a query where EF's SQL is measurably poor (ADR-0008), still inside a query handler. It reads **only its own module's schema**.
- **R-52** There is **one database** (Azure SQL), **one schema per module**, **no event sourcing**, **no separate read database**. Read models are views or tables in the owning module's schema.
- **R-53** The pipeline for every command: validation → authorisation (right check) → transaction → handler → save aggregate **and enqueue integration events to the outbox (same transaction)** → commit → best-effort drain (R-59).
- **R-54** The pipeline for every query: validation → authorisation → **access scope** (R-60) → handler.

### 5.1 Events and the outbox (reference pattern, ADR-0004)

The outbox and inbox are implemented properly, as a learning reference for client systems, but with **no frequent timer**: Azure SQL's free tier auto-pauses after 15 idle minutes and a poller would keep it awake and burn the vCore-seconds.

- **R-55** Modules talk through (a) integration events and (b) a small public API in `Contracts`. Nothing else.
- **R-55a** Delivery is **at-least-once** through a per-module **outbox**, in-process. Consumers MUST be idempotent (inbox, R-58, plus natural keys, R-68). Events inside one module are domain events dispatched in the same transaction and are not outboxed.
- **R-56** Integration events are `public sealed record`s in `<M>.Contracts.Events`, past tense, immutable, versioned by additive change only (new optional fields). They carry ids and the data consumers need, not domain objects. Every event has an `EventId`, `OccurredUtc` and `CorrelationId` (base record in `BuildingBlocks.Contracts`).
- **R-57** Publishing: the aggregate raises domain events; an `Application` mapper (`<Event>Mapper`) turns them into integration events and calls `IIntegrationEventOutbox.Enqueue(...)`, which inserts a row into `<schema>.Outbox` **in the same transaction** as the aggregate change. Handlers MUST NOT call the dispatcher or bus directly (AT-17).
- **R-58** Consuming: each consumer is a slice `On<EventName>` (R-40) with an **inbox** row (`<schema>.Inbox`, key = `EventId` + handler name) written in the same transaction as the consumer's changes, so redelivery is a no-op. A consumer MUST NOT assume ordering across event types.
- **R-59** **Drain policy: no timer more frequent than daily** (AT-18). The outbox is drained:
  1. **after commit in the same request**, best effort, with a small time budget;
  2. **at the start of the next request** (and at the end of every desktop-worker batch via `POST /system/outbox/drain`), draining anything left over;
  3. by **one rare trigger**: a daily timer (for example `0 0 3 * * *` Africa/Johannesburg) as a safety net, plus a manual Owner-only `POST /system/outbox/drain` and the `tools/OutboxAdmin` CLI.
  Retries use `NextAttemptUtc` with exponential backoff (1 m, 5 m, 30 m, 6 h, 24 h). After 8 attempts a message is `DeadLettered` and visible on the Owner's system page. An event that is not delivered until the next request is acceptable: link status and similar read models are eventually consistent, and the UI shows a pending count.

Dispatch (outer ring, in `BuildingBlocks.Infrastructure.Messaging.Dispatch`; module code MUST NOT reference this namespace, AT-17):

```csharp
namespace FinanceApp.BuildingBlocks.Infrastructure.Messaging.Dispatch;

internal sealed class OutboxDispatcher(
    IOutboxStore store, IEventDispatcher dispatcher, IClock clock, ILogger<OutboxDispatcher> log)
{
    // Claims a batch with UPDLOCK, READPAST so two concurrent requests never double-deliver.
    public async Task<int> DrainAsync(string schema, TimeSpan budget, CancellationToken ct)
    {
        var deadline = clock.UtcNow + budget;
        var delivered = 0;
        while (clock.UtcNow < deadline)
        {
            var batch = await store.ClaimAsync(schema, take: 20, clock.UtcNow, ct);
            if (batch.Count == 0) break;
            foreach (var msg in batch)
            {
                try
                {
                    await dispatcher.DispatchAsync(msg.Type, msg.Payload, msg.EventId, msg.CorrelationId, ct);
                    await store.MarkProcessedAsync(schema, msg.EventId, clock.UtcNow, ct);
                    delivered++;
                }
                catch (Exception ex)
                {
                    log.LogWarning(ex, "Outbox delivery failed. Schema={Schema} Event={Type} EventId={EventId} Attempt={Attempt}",
                        schema, msg.Type, msg.EventId, msg.Attempts + 1);
                    await store.MarkFailedAsync(schema, msg.EventId, ex.Message, clock.UtcNow, ct);   // backoff or dead-letter
                }
            }
        }
        return delivered;
    }
}
```

Schema (one pair per module, created by the module's first migration):

```sql
CREATE TABLE documents.Outbox (
  EventId UNIQUEIDENTIFIER PRIMARY KEY, CorrelationId UNIQUEIDENTIFIER NOT NULL,
  OccurredUtc DATETIME2 NOT NULL, Type NVARCHAR(200) NOT NULL, Payload NVARCHAR(MAX) NOT NULL,
  Status TINYINT NOT NULL DEFAULT 0,            -- 0 Pending, 1 Processed, 2 DeadLettered
  Attempts INT NOT NULL DEFAULT 0, NextAttemptUtc DATETIME2 NOT NULL, LastError NVARCHAR(2000) NULL,
  ProcessedUtc DATETIME2 NULL);
CREATE INDEX IX_Outbox_Pending ON documents.Outbox (Status, NextAttemptUtc) INCLUDE (Type);
CREATE TABLE documents.Inbox (
  EventId UNIQUEIDENTIFIER NOT NULL, Handler NVARCHAR(200) NOT NULL,
  ProcessedUtc DATETIME2 NOT NULL, PRIMARY KEY (EventId, Handler));
```

Required tests for the pattern (module-level integration tests, Testcontainers):

- `Enqueue_is_atomic_with_the_aggregate_save`: roll the transaction back, assert no outbox row.
- `Drain_delivers_each_event_once_even_with_two_concurrent_drains`.
- `Consumer_is_idempotent_when_the_event_is_delivered_twice`.
- `Failed_delivery_backs_off_and_dead_letters_after_8_attempts`.
- `No_timer_is_needed_for_delivery`: the next request drains what a failed after-commit drain left behind.

---

## 6. Persistence

- **R-70** One schema per module, named after the module in lower case. Migrations live in the module's `Adapters/Persistence/Migrations` and only touch that schema.
- **R-71** No foreign keys, views, joins or procedures across schemas (AT-11). To refer to another module's data, store its id and, if you need to display it, keep a **local snapshot** fed by events (for example Matching keeps transaction snapshots).
- **R-72** Writes use EF Core (aggregate mapping, owned types for value objects). Reads use EF projections (Dapper only where measured to be needed, ADR-0008). All live in `Adapters`.
- **R-73** SHOULD (hardening, phase 2): a database user per module with `GRANT` only on its schema, so a bug cannot read across modules even if the code tries. Optional defence in depth for permissions: Azure SQL row-level security keyed by `SESSION_CONTEXT` for the category scope; set it on every connection open.
- **R-74** Time: store UTC instants (`DATETIMEOFFSET`) or, for bank rows with no time, `DATE` plus a nullable `TIME` and a `TimeSource` (statement, slip OCR, email, manual). Never write `00:00` for an unknown time. Display in `Africa/Johannesburg`.

---

## 7. Cross-cutting concerns

### 7.1 Permissions: category- and account-scoped access in the query layer (R-60..R-64)

- **R-60** Every query handler MUST be either `IScopedQueryHandler<TQuery,TResult>` (receives `AccessScope`) or `IUnscopedQueryHandler<TQuery,TResult>` marked `[Unscoped("reason")]` and listed in `spec/security/unscoped-queries.txt` (AT-06). `IQueryHandler` MUST NOT be implemented directly.
- **R-61** `AccessScope` comes from `Identity` (`IAccessScopeProvider`): the user's rights (upload, view, edit category), the set of viewable category ids, and **account access**. Income, Tax, Employee RA and Transfers are hidden unless the Owner grants them. Identity assembles account access by calling Ledger's `IAccountAccessQueries` (Contracts). The app Owner is not unrestricted. Unshared accounts of other users stay hidden, including from the app Owner (decided by the Owner on 2026-12-05, ADR-0014). `IsAppOwner` MUST NOT bypass account access.
- **R-61a** **Account access** (decided 5 Dec 2026). Each account is **private to its owner(s) by default**. Joint accounts are visible to all of their owners at transaction level. An owner MAY share an account with another user at one of two levels: **view totals only**, or **full transactions**. **Household net balance** and combined reports include only what the viewer owns, jointly owns, or has been shared. Totals-only shares contribute amounts but never transaction rows.
- **R-62** Scope is applied **in the SQL/projection** through `scope.ApplyTo(...)` (categories *and* accounts), never by filtering in the UI or after loading. Exports, the documents list, totals, reports (including Spending by card, Interest paid and net balance) and Excel files MUST be computed from scoped data, so totals only add up what the user may see.
- **R-63** A user MAY see their own uncategorised uploads (`ownerColumn`), so a fresh photo does not vanish. Once filed in a category they cannot view, it is hidden from them.
- **R-64** Commands check the **right** (upload, edit category, and for accounts: maintain one's own or jointly owned accounts) and, for edits, that the target is inside the user's scope.

Leak tests (required in `Adapters.IntegrationTests` for every module with scoped data), AT-06 / AT-19:

- Category: seed Income and Groceries rows, run every scoped query as the family-member persona (Groceries only) and assert no Income row appears, and that totals equal the Groceries-only sum.
- Account: seed a owner-only account, a partner-only account, a joint account, and an owner account shared with the partner as totals-only. As the partner: the owner-only account is absent; the joint account's transactions are visible; the totals-only share appears in totals and net balance but its transaction drill-down is empty or forbidden; household net balance equals own + joint + shared totals only.

### 7.2 Other

- **R-65** Results, not exceptions, for expected failures (`Result<T>`). Exceptions are for bugs and infrastructure faults.
- **R-66** `IClock` and `IIdGenerator` are ports. `DateTime.Now/UtcNow`, `Guid.NewGuid()` are banned in `Domain` and `Application` (BannedSymbols).
- **R-67** Logging uses `ILogger<T>` (abstractions only). Never log amounts with account numbers, tokens or file contents.
- **R-68** Idempotency: statement import is idempotent by file hash plus (account, statement number); transactions by fingerprint (hash of account, date, amount, description, balance); document pages by file hash.

---

## 8. Hosts and clients around the modules

| Host | Role | Notes |
|---|---|---|
| `Host.Api` (Azure Functions isolated, behind Static Web Apps) | Composition root. Calls `AddXModule` for each module, maps `IEndpoint`s, validates the Google ID token / JWT, builds `AccessScope` per request | MUST NOT contain business logic. MUST NOT reference Domain/Application |
| `Host.Web` (Blazor WASM PWA) | UI. Phone browser can snap a slip photo in v1 | Talks to the API via `FinanceApp.ApiClient` |
| `Host.Desktop` (WPF tray on the owner’s Windows PC) | Heavy processing: OCR (RapidOCR), statement parsing, bulk imports | Own small hexagon: `Desktop.Core` has ports `IOcrEngine`, `IStatementParser` (the Statement Import port; the account selects the adapter), `IJobQueue`, `IFinanceApi`; `Desktop.Adapters` has `PythonRapidOcrEngine`, `FnbPdfParser`, `CsvOfxMapper`, `SqliteJobQueue`, API gateway. Signs in with Google installed-app/loopback flow |
| `Host.Android` (.NET MAUI) | Capture only: ML Kit Document Scanner, multi-page, offline queue | Own hexagon: ports `IDocumentScanner`, `ICaptureStore`, `ISyncGate`, `IFinanceApi`. Sync only on unmetered Wi-Fi + charging + API health check (WorkManager), with Sync now |

- **R-80** The desktop worker and the MAUI app are **clients of the public HTTP API**. They are driving adapters from the modules' point of view. They never touch the database.
- **R-81** The OCR-worker API is expressed as ordinary slices in `Documents` (for example `ClaimOcrJob`, `SubmitOcrResult`) that the desktop worker calls. OCR itself is not in the cloud.
- **R-82** Heavy work stays off Azure so compute stays within the free tier. The API only validates and saves.
- **R-83** The desktop worker calls `POST /system/outbox/drain` at the end of each batch (R-59), so outbox delivery rides on traffic that already exists and needs no timer.
- **R-84** `IStatementParser` lives in Statement Import. The desktop worker *hosts* the adapters. Adding a bank format is a new adapter and a golden-example entry, not a change to Ledger's domain or to the API.

---

## 9. Testing strategy

| Level | Scope | Tools | Rule |
|---|---|---|---|
| Architecture | Structure, dependencies, naming, scope, slice shape, module docs, outbox, timers | NetArchTest.Rules (or ArchUnitNET), xUnit | Runs first in CI. See section 10 |
| Domain unit | Aggregates, value objects | xUnit, no mocks | **MUST** cover every domain rule. Pure and fast |
| Slice (application) | Command and event-consumer handlers with fake ports | xUnit, in-memory fakes | **MUST** exist for every slice (R-46): happy path, validation failure, one domain-rule failure. Test names are behaviour sentences and form the executable spec (16.5) |
| Adapter integration | Repositories, query handlers, migrations, outbox, scope | Testcontainers SQL Server | **MUST** include the leak test (7.1) for scoped modules |
| Contract | OpenAPI and public API surface | OpenAPI diff, `PublicApiAnalyzers` | Fails when contract changes without spec update |
| Acceptance | Examples from `spec/acceptance` | xUnit or Reqnroll | The spec's examples **are** the tests. Rebuild-from-spec is verified here |
| Canaries | Rules can fail | `ArchitectureTests.Canaries` | Each AT rule has a canary type that violates it, and a test asserts the rule fails on it |

- **R-90** A bug fix MUST add a failing test first at the lowest level that can express it.
- **R-91** Do not mock the database. Do not mock domain objects.
- **R-95** Every architecture-test failure MUST state the rule ID, what was violated, why the rule exists, and how to fix it (10.1). A canary test checks this.

---

## 10. Architecture tests

All live in `tests/FinanceApp.ArchitectureTests`, run before any other test, and a failure fails the build. **AT-01 is the first test in the project and the first CI gate.**

**Every failure message is an instruction** (R-95). It states the rule ID, what was violated, **why the rule exists** and **how to fix it**, and where to read more. An agent that breaks a rule should be able to fix it from the message alone, without opening this file.

Tiers (ADR-0005):

- **Tier 1: blocks the build from phase 0.** AT-01 dependency rule, AT-02 module isolation, AT-03 slice independence, AT-06 scope, AT-11 no cross-schema SQL, AT-13 canaries, AT-19 account scope, and the uniformity and agent-context rules AT-14 slice shape, AT-15 aggregate per command, AT-16 module docs, AT-17 outbox discipline, AT-18 no frequent timers. Tier 1 is deliberately larger than a minimal set: these rules are what keep agent output uniform (section 0).
- **Tier 2: adopted when the need shows** (first violation, second developer or agent, or a module split): AT-04, AT-05, AT-07, AT-08, AT-09, AT-10, AT-12. Tagged `[Trait("Tier","2")]`. A Tier 2 rule MAY be adopted earlier when an agent repeats the same mistake.
- Every Tier 1 rule MUST have a canary (AT-13) and a catalogue entry (`Rules`, 10.1).

| ID | Rule | Tool |
|---|---|---|
| **AT-01** | **Dependency Rule**: Domain depends only inward; Application never depends on outer-ring technology; Contracts depend on nothing; inner rings never reference Adapters | NetArchTest + referenced-assembly allow-list |
| AT-02 | Module isolation: a module reaches another only through its `Contracts` | NetArchTest |
| AT-03 | Slice independence: no slice references a sibling slice | NetArchTest |
| AT-04 | Visibility: only `Contracts` types and `<Module>Module` are public | NetArchTest |
| AT-05 | CQRS: query handlers never touch Domain; commands never return domain types | NetArchTest + reflection |
| AT-06 | Scope: every query handler is scoped, or `[Unscoped]` with a reason on the reviewed list. `AccessScope` includes category *and* account access | reflection |
| **AT-19** | **Account scope**: handlers that read transactions, balances, net balance or account-scoped reports call `scope.ApplyTo` with an account constraint (R-61a), or are on a reviewed allow-list | file scan |
| AT-07 | Every endpoint declares a required right (or `[AllowAnonymous("reason")]`) | reflection |
| AT-08 | Hosts and clients reference only what R-02 allows | referenced assemblies |
| AT-09 | Integration events: public sealed records in `Contracts.Events`, named `*Event`, no Domain references | reflection |
| AT-10 | Project files: Domain has no `PackageReference`; allowed `ProjectReference`s only | csproj parse |
| AT-11 | No cross-schema SQL in any module | file scan |
| AT-12 | Naming conventions (section 4.3) | reflection |
| AT-13 | Canaries: each rule fails on its deliberate violation | NetArchTest |
| **AT-14** | **Slice shape**: every slice folder has the standard files and a test (R-41, R-46) | file scan |
| **AT-15** | **Aggregate per command**: every command and event-consumer handler depends on its module's Domain (R-50) | NetArchTest |
| **AT-16** | **Module docs**: every module has `README.md` and `AGENTS.md` with the required headings, and its events in/out match the code; golden examples exist (R-100..R-102) | file scan + reflection |
| **AT-17** | **Outbox discipline**: module code never uses the dispatcher or bus directly (R-57) | NetArchTest |
| **AT-18** | **No frequent timers**: timer triggers are at most daily, and no in-process pollers exist (R-59) | reflection + NetArchTest |

### 10.1 Rule catalogue and shared helpers (actionable failure messages)

```csharp
using System.Reflection;
using NetArchTest.Rules;

namespace FinanceApp.ArchitectureTests;

/// One entry per rule: what a failure tells the reader. Tier 1 rules MUST have an entry.
internal sealed record Rule(string Id, string Title, string Why, string Fix, string Read)
{
    public string Format(string subject, IEnumerable<string>? offenders) => $"""

        [{Id}] {Title} violated in {subject}
          Offenders: {(offenders is null ? "(see subject)" : string.Join(", ", offenders))}
          Why:  {Why}
          Fix:  {Fix}
          Read: {Read}
        """;
}

internal static class Rules
{
    public static readonly Rule AT01 = new("AT-01", "Dependency Rule",
        Why: "Dependencies point inward only. Use cases and the domain must not know about UI, database or external services; that is what lets an agent change one slice without loading adapters, and lets tests run without infrastructure.",
        Fix: "Remove the reference from Domain/Application. Declare a port (interface) in Application/Ports named for what the use case needs, implement it in Adapters, register it in <Module>Module.",
        Read: "ARCHITECTURE.md 1.1 and 3.1, ADR-0001");

    public static readonly Rule AT02 = new("AT-02", "Module isolation",
        Why: "A module's internals can change freely only if nobody else depends on them. Other modules may see Contracts only; this keeps the context an agent needs per change small.",
        Fix: "Use the other module's Contracts (public API or integration event). Need something new? Add it to that module's Contracts in its own PR with a spec update.",
        Read: "ARCHITECTURE.md 2 and 13.3, ADR-0002");

    public static readonly Rule AT03 = new("AT-03", "Slice independence",
        Why: "A slice is the unit of change. If slices reference each other, changing one forces reading and re-testing the others.",
        Fix: "Move the shared behaviour into Domain (rule), Application/Ports (capability) or BuildingBlocks. A five-line duplicate is better than a shared dependency.",
        Read: "ARCHITECTURE.md 4.2 (R-42)");

    public static readonly Rule AT06 = new("AT-06", "Scoped queries",
        Why: "Category and account permissions must hold in the data layer, or a user can see Income, or someone else's private account, through a new query, export or total.",
        Fix: "Implement IScopedQueryHandler<,> and call scope.ApplyTo(...) with category and account constraints (R-61a). If the query is truly global, use [Unscoped(\"reason\")] and add the handler to spec/security/unscoped-queries.txt (Owner reviews).",
        Read: "ARCHITECTURE.md 7.1 (R-60..R-64, R-61a), ADR-0011, ADR-0014");

    public static readonly Rule AT19 = new("AT-19", "Account scope",
        Why: "Accounts are private to their owners by default. A report, export or net-balance total that skips account access would leak one person's finances to another.",
        Fix: "Call scope.ApplyTo(..., accountAccess: scope.Accounts) (or the account-column overload) in the query. Totals-only shares must not be used in a transaction drill-down. If the query has no account dimension (for example the category catalogue), list it in spec/security/unscoped-accounts.txt with a reason.",
        Read: "ARCHITECTURE.md 7.1 (R-61a), ADR-0014");

    public static readonly Rule AT11 = new("AT-11", "No cross-schema SQL",
        Why: "Schema per module is the data-level module boundary. Cross-schema joins make modules impossible to change or extract independently.",
        Fix: "Read through the other module's public query API, or keep a local snapshot fed by its integration events.",
        Read: "ARCHITECTURE.md 6 (R-71), ADR-0007");

    public static readonly Rule AT14 = new("AT-14", "Slice shape",
        Why: "Every use case has the same files, so an agent can find, copy and review any slice without learning a new layout.",
        Fix: "Run `dotnet new finance-slice --module <M> --name <UseCase> --kind command|query|event` to scaffold the missing files, or rename to match R-41.",
        Read: "ARCHITECTURE.md 4.2 (R-41, R-46) and 16.3, ADR-0003");

    public static readonly Rule AT15 = new("AT-15", "Aggregate per command",
        Why: "Uniformity: every write goes through a domain aggregate, even a trivial one, so business rules always have one home and every command handler reads the same way.",
        Fix: "Load the aggregate through its repository port, change state with an aggregate method, and save it. Create a thin aggregate if there is none. Do not write to tables from the handler.",
        Read: "ARCHITECTURE.md 5 (R-50), ADR-0003");

    public static readonly Rule AT16 = new("AT-16", "Module docs and golden examples",
        Why: "The module README and AGENTS.md are what an agent reads instead of the whole module. If they drift from the code, they mislead.",
        Fix: "Update src/Modules/<M>/README.md (headings Purpose, Public contracts, Invariants, Events in, Events out) so it lists the events the code publishes and consumes. Golden examples must exist and be listed in spec/golden-examples.md.",
        Read: "ARCHITECTURE.md 16.1 and 16.2 (R-100..R-102)");

    public static readonly Rule AT17 = new("AT-17", "Outbox discipline",
        Why: "Integration events must be enqueued in the same transaction as the state change, or a crash loses them or announces changes that were rolled back.",
        Fix: "Call IIntegrationEventOutbox.Enqueue from the event mapper. Never use IEventDispatcher, OutboxDispatcher or the bus from module code.",
        Read: "ARCHITECTURE.md 5.1 (R-57), ADR-0004");

    public static readonly Rule AT18 = new("AT-18", "No frequent timers",
        Why: "Azure SQL free tier auto-pauses after 15 idle minutes. A poller or frequent timer keeps it awake and burns the free vCore-seconds.",
        Fix: "Drain on request, or use the daily trigger and the manual drain endpoint (R-59). If you truly need a frequent job, write an ADR first.",
        Read: "ARCHITECTURE.md 5.1 (R-59), ADR-0004");
}

internal static class Arch
{
    // Deployable modules only (section 2.0). Add a name here in the same PR that creates the module.
    public static readonly string[] Modules =
        ["Ledger", "Categorisation", "Identity", "Reporting", "Documents"];   // + "Tax" (phase 4). Documents is a shell until phase 2 (section 0.4).

    public static IEnumerable<object[]> ModuleData() => Modules.Select(m => new object[] { m });

    public static Assembly Load(string module, string layer) => Assembly.Load($"FinanceApp.{module}.{layer}");

    public static string[] ReferencedNames(Assembly a) =>
        a.GetReferencedAssemblies().Select(r => r.Name!).ToArray();

    /// Fails with an actionable message (R-95).
    public static void Check(Rule rule, bool ok, string subject, IEnumerable<string>? offenders = null)
    {
        if (!ok) Assert.Fail(rule.Format(subject, offenders));
    }

    public static void Check(Rule rule, TestResult result, string subject) =>
        Check(rule, result.IsSuccessful, subject, result.FailingTypeNames);

    // Outer-ring technology that inner rings MUST NOT touch.
    public static readonly string[] OuterRing =
    [
        "Microsoft.EntityFrameworkCore", "Dapper", "Microsoft.Data.SqlClient", "System.Data",
        "Microsoft.AspNetCore", "Microsoft.Azure.Functions", "Azure.", "Google.",
        "Microsoft.Identity", "System.Net.Http", "ClosedXML"
    ];
}
```

### 10.2 AT-01 Dependency Rule (first test)

```csharp
public class AT01_DependencyRuleTests
{
    // Domain: BCL + BuildingBlocks.Domain only.
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Domain_depends_on_nothing_but_the_BCL_and_BuildingBlocksDomain(string module)
    {
        var refs = Arch.ReferencedNames(Arch.Load(module, "Domain"));
        var illegal = refs.Where(n =>
            !(n.StartsWith("System") || n is "netstandard" or "mscorlib" or "FinanceApp.BuildingBlocks.Domain"))
            .Concat(refs.Where(n => n.StartsWith("System.Data") || n.StartsWith("System.Net"))).ToList();
        Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.Domain references", illegal);

        var r = Types.InAssembly(Arch.Load(module, "Domain")).ShouldNot()
            .HaveDependencyOnAny(Arch.OuterRing
                .Append($"FinanceApp.{module}.Application").Append($"FinanceApp.{module}.Adapters").ToArray())
            .GetResult();
        Arch.Check(Rules.AT01, r, $"{module}.Domain types");
    }

    // Application: Domain, Contracts, BuildingBlocks (not Infrastructure), FluentValidation, logging abstractions.
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Application_never_depends_on_Adapters_or_outer_ring_technology(string module)
    {
        var app = Arch.Load(module, "Application");

        var r = Types.InAssembly(app).ShouldNot()
            .HaveDependencyOnAny(Arch.OuterRing
                .Append($"FinanceApp.{module}.Adapters")
                .Append("FinanceApp.BuildingBlocks.Infrastructure").ToArray())
            .GetResult();
        Arch.Check(Rules.AT01, r, $"{module}.Application types");

        var allowedRefs = new[]
        {
            "FluentValidation", "Microsoft.Extensions.Logging.Abstractions",
            "FinanceApp.BuildingBlocks.Domain", "FinanceApp.BuildingBlocks.Application",
            "FinanceApp.BuildingBlocks.Contracts", $"FinanceApp.{module}.Domain", $"FinanceApp.{module}.Contracts"
        };
        var illegal = Arch.ReferencedNames(app).Where(n =>
            !n.StartsWith("System") && n is not ("netstandard" or "mscorlib")
            && !allowedRefs.Contains(n)
            && !(n.StartsWith("FinanceApp.") && n.EndsWith(".Contracts"))).ToList();   // other modules' Contracts
        Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.Application references", illegal);
    }

    // Contracts: nothing but BCL + BuildingBlocks.Contracts.
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Contracts_depend_on_nothing(string module)
    {
        var illegal = Arch.ReferencedNames(Arch.Load(module, "Contracts")).Where(n =>
            !n.StartsWith("System") && n is not ("netstandard" or "mscorlib" or "FinanceApp.BuildingBlocks.Contracts")).ToList();
        Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.Contracts references", illegal);
    }

    // Inward only: nothing but hosts may reference Adapters.
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Inner_rings_never_reference_any_Adapters_assembly(string module)
    {
        foreach (var layer in new[] { "Domain", "Application", "Contracts" })
        {
            var illegal = Arch.ReferencedNames(Arch.Load(module, layer)).Where(n => n.EndsWith(".Adapters")).ToList();
            Arch.Check(Rules.AT01, illegal.Count == 0, $"{module}.{layer} references", illegal);
        }
    }
}
```

### 10.3 AT-02 Module isolation and AT-03 Slice independence

```csharp
public class AT02_ModuleIsolationTests
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void A_module_reaches_other_modules_only_through_Contracts(string module)
    {
        var forbidden = Arch.Modules.Where(m => m != module).SelectMany(m => new[]
        {
            $"FinanceApp.{m}.Domain.", $"FinanceApp.{m}.Application.", $"FinanceApp.{m}.Adapters."
        }).ToArray();

        foreach (var layer in new[] { "Domain", "Application", "Adapters", "Contracts" })
        {
            var r = Types.InAssembly(Arch.Load(module, layer)).ShouldNot()
                .HaveDependencyOnAny(forbidden).GetResult();
            Arch.Check(Rules.AT02, r, $"{module}.{layer}");
        }
    }
}

public class AT03_SliceIndependenceTests
{
    static IReadOnlyList<string> SliceNames(string module) =>
        new[] { "Application", "Adapters" }
            .SelectMany(layer => Arch.Load(module, layer).GetTypes())
            .Select(t => t.Namespace).Where(n => n is not null && n.Contains(".Slices."))
            .Select(n => n!.Split(".Slices.")[1].Split('.')[0])
            .Distinct().OrderBy(x => x).ToList();

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void No_slice_references_a_sibling_slice(string module)
    {
        var slices = SliceNames(module);
        foreach (var layer in new[] { "Application", "Adapters" })
        foreach (var slice in slices)
        {
            var siblings = slices.Where(s => s != slice).SelectMany(s => new[]
            {
                $"FinanceApp.{module}.Application.Slices.{s}.", $"FinanceApp.{module}.Adapters.Slices.{s}."
            }).ToArray();
            if (siblings.Length == 0) continue;

            var r = Types.InAssembly(Arch.Load(module, layer)).That()
                .ResideInNamespace($"FinanceApp.{module}.{layer}.Slices.{slice}")
                .ShouldNot().HaveDependencyOnAny(siblings).GetResult();
            Arch.Check(Rules.AT03, r, $"{module} slice {slice} ({layer})");
        }
    }
}
```

### 10.4 AT-04 Visibility and AT-05 CQRS (Tier 2)

```csharp
public class AT04_VisibilityTests
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Only_the_module_registration_is_public_outside_Contracts(string module)
    {
        foreach (var layer in new[] { "Domain", "Application", "Adapters" })
        {
            var publicTypes = Types.InAssembly(Arch.Load(module, layer)).That().ArePublic()
                .And().DoNotHaveName($"{module}Module").GetTypes().Select(t => t.FullName!).ToList();
            Assert.True(publicTypes.Count == 0, $"{module}.{layer} has public types: {string.Join(", ", publicTypes)}");
        }
    }
}

public class AT05_CqrsTests
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Query_handlers_never_touch_the_domain_model(string module)
    {
        var r = Types.InAssembly(Arch.Load(module, "Adapters")).That().HaveNameEndingWith("QueryHandler")
            .ShouldNot().HaveDependencyOn($"FinanceApp.{module}.Domain").GetResult();
        Assert.True(r.IsSuccessful, $"{module} query handlers must read projections, not aggregates: {string.Join(", ", r.FailingTypeNames ?? Array.Empty<string>())}");
    }

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Commands_never_return_domain_types(string module)
    {
        var domainNs = $"FinanceApp.{module}.Domain";
        var bad = Arch.Load(module, "Application").GetTypes()
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>))
            .Select(i => i.GetGenericArguments()[0])
            .Where(a => a.Namespace?.StartsWith(domainNs) == true).ToList();
        Assert.Empty(bad);
    }
}
```

Tier 2 tests use plain xUnit messages until adopted; when a Tier 2 rule is adopted it gets a `Rules` entry and switches to `Arch.Check`.

### 10.5 AT-06 Scope enforcement, AT-08 hosts, AT-10 project files, AT-11 cross-schema SQL

```csharp
public class AT06_ScopeTests
{
    static bool Implements(Type t, Type open) =>
        t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == open);

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Every_query_handler_is_scoped_or_explicitly_unscoped(string module)
    {
        var handlers = Arch.Load(module, "Adapters").GetTypes()
            .Where(t => !t.IsAbstract && t.Name.EndsWith("QueryHandler")).ToList();
        var allowList = File.ReadAllLines(Repo.Path("spec/security/unscoped-queries.txt"));

        foreach (var h in handlers)
        {
            var scoped = Implements(h, typeof(IScopedQueryHandler<,>));
            var unscoped = Implements(h, typeof(IUnscopedQueryHandler<,>));
            Arch.Check(Rules.AT06, scoped ^ unscoped, h.FullName!, ["implement exactly one of IScopedQueryHandler / IUnscopedQueryHandler"]);
            if (!unscoped) continue;
            var attr = h.GetCustomAttribute<UnscopedAttribute>();
            Arch.Check(Rules.AT06, !string.IsNullOrWhiteSpace(attr?.Reason), h.FullName!, ["missing [Unscoped(\"reason\")]"]);
            Arch.Check(Rules.AT06, allowList.Contains(h.FullName!), h.FullName!, ["not listed in spec/security/unscoped-queries.txt"]);
        }
    }
}

public class AT19_AccountScopeTests
{
    // Handlers that clearly deal in accounts, transactions, balances or net balance
    // must call scope.ApplyTo with an account constraint, unless listed.
    static readonly Regex Accountish = new(@"(Account|Transaction|Balance|NetBalance|SpendingByCard|InterestByAccount)");
    static readonly Regex ApplyAccount = new(@"ApplyTo\s*\([^;]*account", RegexOptions.IgnoreCase | RegexOptions.Singleline);

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Account_scoped_query_handlers_apply_account_access(string module)
    {
        var allow = File.Exists(Repo.Path("spec/security/unscoped-accounts.txt"))
            ? File.ReadAllLines(Repo.Path("spec/security/unscoped-accounts.txt"))
            : Array.Empty<string>();
        var root = Repo.Path($"src/Modules/{module}");
        if (!Directory.Exists(root)) return;

        var offenders = Directory.EnumerateFiles(root, "*QueryHandler.cs", SearchOption.AllDirectories)
            .Where(f => Accountish.IsMatch(Path.GetFileName(f)) || Accountish.IsMatch(File.ReadAllText(f)))
            .Where(f => !ApplyAccount.IsMatch(File.ReadAllText(f)))
            .Where(f => !allow.Contains(Path.GetFileNameWithoutExtension(f)))
            .Select(f => Path.GetRelativePath(Repo.Path("."), f))
            .ToList();
        Arch.Check(Rules.AT19, offenders.Count == 0, $"{module} query handlers missing account scope", offenders);
    }
}

public class AT08_HostReferenceTests   // Tier 2
{
    [Fact]
    public void Host_Api_does_not_reference_module_Domain_or_Application()
    {
        var refs = Arch.ReferencedNames(Assembly.Load("FinanceApp.Host.Api"));
        var illegal = Arch.Modules.SelectMany(m => new[] { $"FinanceApp.{m}.Domain", $"FinanceApp.{m}.Application" })
            .Where(refs.Contains).ToList();
        Assert.Empty(illegal);
    }

    [Theory]
    [InlineData("FinanceApp.Host.Web")]
    [InlineData("FinanceApp.Host.Desktop")]
    [InlineData("FinanceApp.Host.Android")]
    public void Clients_reference_only_ApiClient_and_Contracts(string host)
    {
        var illegal = Arch.ReferencedNames(Assembly.Load(host)).Where(n =>
            n.StartsWith("FinanceApp.") &&
            (n.EndsWith(".Domain") || n.EndsWith(".Application") || n.EndsWith(".Adapters")
             || n == "FinanceApp.BuildingBlocks.Infrastructure")).ToList();
        Assert.Empty(illegal);
    }
}

public class AT10_ProjectFileTests   // Tier 2
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Domain_projects_have_no_packages_and_only_BuildingBlocksDomain(string module)
    {
        var csproj = XDocument.Load(Repo.Path(
            $"src/Modules/{module}/FinanceApp.{module}.Domain/FinanceApp.{module}.Domain.csproj"));
        Assert.Empty(csproj.Descendants("PackageReference"));
        Assert.All(csproj.Descendants("ProjectReference"), r =>
            Assert.EndsWith("FinanceApp.BuildingBlocks.Domain.csproj",
                ((string)r.Attribute("Include")!).Replace('\\', '/')));
    }
}

public class AT11_CrossSchemaSqlTests
{
    static readonly Dictionary<string, string> Schemas = new()
    {
        ["Ledger"] = "ledger", ["Categorisation"] = "categorisation", ["Identity"] = "identity",
        ["Reporting"] = "reporting", ["Documents"] = "documents", ["Tax"] = "tax"
    };

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void A_module_touches_only_its_own_schema(string module)
    {
        var others = string.Join("|", Schemas.Where(kv => kv.Key != module).Select(kv => kv.Value));
        var sql = new Regex($@"\b(FROM|JOIN|UPDATE|INTO|MERGE|DELETE\s+FROM)\s+\[?({others})\]?\.",
                            RegexOptions.IgnoreCase);
        var files = Directory.EnumerateFiles(Repo.Path($"src/Modules/{module}"), "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".sql"));
        var hits = files.Where(f => sql.IsMatch(File.ReadAllText(f))).ToList();
        Arch.Check(Rules.AT11, hits.Count == 0, $"{module}", hits);
    }
}
```

AT-07, AT-09 and AT-12 follow the same pattern (reflection over `IEndpoint`, `IIntegrationEvent` and type names).

### 10.6 AT-14 Slice shape (uniformity)

Required files per slice kind (R-41, R-46). The test finds slices from the folders under `Application/Slices/`, decides the kind from which file exists, and checks every other file.

| Kind | Application (`Slices/<N>/`) | Adapters (`Slices/<N>/`) | Test file |
|---|---|---|---|
| Command | `<N>Command.cs`, `<N>Validator.cs`, `<N>CommandHandler.cs` | `<N>Endpoint.cs` | `tests/Modules/<M>/Application.Tests/Slices/<N>/<N>Tests.cs` |
| Query | `<N>Query.cs`, `<N>Validator.cs` | `<N>QueryHandler.cs`, `<N>Endpoint.cs` | `tests/Modules/<M>/Adapters.IntegrationTests/Slices/<N>/<N>Tests.cs` |
| Event consumer | `On<Event>Handler.cs` (folder `On<Event>`) | none | `tests/Modules/<M>/Application.Tests/Slices/On<Event>/On<Event>Tests.cs` |

```csharp
public class AT14_SliceShapeTests
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Every_slice_has_the_standard_files_and_a_test(string module)
    {
        var src = Repo.Path($"src/Modules/{module}");
        var appSlices = Path.Combine(src, $"FinanceApp.{module}.Application", "Slices");
        if (!Directory.Exists(appSlices)) return;

        foreach (var dir in Directory.GetDirectories(appSlices))
        {
            var n = Path.GetFileName(dir);
            var adapters = Path.Combine(src, $"FinanceApp.{module}.Adapters", "Slices", n);
            bool Has(string folder, string file) => File.Exists(Path.Combine(folder, file));

            string kind = Has(dir, $"{n}Command.cs") ? "command"
                        : Has(dir, $"{n}Query.cs") ? "query"
                        : n.StartsWith("On") && Has(dir, $"{n}Handler.cs") ? "event"
                        : "";
            Arch.Check(Rules.AT14, kind != "", $"{module}/{n}",
                [$"no {n}Command.cs, {n}Query.cs or {n}Handler.cs (event consumers start with 'On')"]);

            var missing = new List<string>();
            void Need(string folder, string file) { if (!Has(folder, file)) missing.Add(Path.Combine(folder, file)); }

            if (kind is "command") { Need(dir, $"{n}Validator.cs"); Need(dir, $"{n}CommandHandler.cs"); Need(adapters, $"{n}Endpoint.cs"); }
            if (kind is "query")   { Need(dir, $"{n}Validator.cs"); Need(adapters, $"{n}QueryHandler.cs"); Need(adapters, $"{n}Endpoint.cs"); }

            var testProject = kind == "query" ? "Adapters.IntegrationTests" : "Application.Tests";
            Need(Repo.Path($"tests/Modules/{module}/{testProject}/Slices/{n}"), $"{n}Tests.cs");

            Arch.Check(Rules.AT14, missing.Count == 0, $"{module}/{n} ({kind} slice) is missing files", missing);
        }
    }
}
```

### 10.7 AT-15 Aggregate per command (uniformity)

```csharp
public class AT15_AggregatePerCommandTests
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Every_command_and_event_handler_works_through_the_domain(string module)
    {
        var r = Types.InAssembly(Arch.Load(module, "Application")).That().AreNotAbstract()
            .And().HaveNameEndingWith("CommandHandler")
            .Or().HaveNameMatching(@"^On\w+Handler$")
            .Should().HaveDependencyOn($"FinanceApp.{module}.Domain").GetResult();
        Arch.Check(Rules.AT15, r, $"{module}.Application handlers");
    }
}
```

### 10.8 AT-16 Module docs and golden examples

Each module folder has `README.md` and `AGENTS.md` (templates in 16.1). The test checks required headings and that the event lists match the code, so the docs an agent reads cannot silently drift.

```csharp
public class AT16_ModuleDocsTests
{
    static readonly string[] Headings = ["Purpose", "Public contracts", "Invariants", "Events in", "Events out", "Slices"];

    static string Section(string md, string heading)
    {
        var m = Regex.Match(md, $@"^##\s+{Regex.Escape(heading)}\s*$(.*?)(?=^##\s|\z)", RegexOptions.Multiline | RegexOptions.Singleline);
        return m.Success ? m.Groups[1].Value : "";
    }

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Module_has_README_and_AGENTS_with_required_headings(string module)
    {
        var dir = Repo.Path($"src/Modules/{module}");
        var missingFiles = new[] { "README.md", "AGENTS.md" }.Where(f => !File.Exists(Path.Combine(dir, f))).ToList();
        Arch.Check(Rules.AT16, missingFiles.Count == 0, $"{module} is missing files", missingFiles);

        var readme = File.ReadAllText(Path.Combine(dir, "README.md"));
        var missing = Headings.Where(h => string.IsNullOrWhiteSpace(Section(readme, h))).ToList();
        Arch.Check(Rules.AT16, missing.Count == 0, $"{module}/README.md is missing or has empty sections", missing);
    }

    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void README_lists_the_events_the_module_publishes_and_consumes(string module)
    {
        var readme = File.ReadAllText(Repo.Path($"src/Modules/{module}/README.md"));

        var published = Arch.Load(module, "Contracts").GetTypes()
            .Where(t => t.IsPublic && (t.Namespace ?? "").EndsWith(".Events") && t.Name.EndsWith("Event"))
            .Select(t => t.Name);
        var out_ = Section(readme, "Events out");
        var unlistedOut = published.Where(e => !out_.Contains(e)).ToList();
        Arch.Check(Rules.AT16, unlistedOut.Count == 0, $"{module}/README.md 'Events out' omits", unlistedOut);

        var consumed = Arch.Load(module, "Application").GetTypes()
            .Where(t => Regex.IsMatch(t.Name, @"^On\w+Handler$"))
            .Select(t => Regex.Match(t.Name, @"^On(\w+)Handler$").Groups[1].Value);
        var in_ = Section(readme, "Events in");
        var unlistedIn = consumed.Where(e => !in_.Contains(e)).ToList();
        Arch.Check(Rules.AT16, unlistedIn.Count == 0, $"{module}/README.md 'Events in' omits", unlistedIn);
    }

    [Fact]
    public void Golden_examples_exist_and_are_registered()
    {
        // spec/golden-examples.md lines look like: - `Matching/ConfirmMatch` (command, aggregate, domain event, outbox)
        var lines = File.ReadAllLines(Repo.Path("spec/golden-examples.md"))
            .Select(l => Regex.Match(l, @"^- `(\w+)/(\w+)`")).Where(m => m.Success).ToList();
        // Phase 0: skip lines marked planned (R-102, section 0.4). Still require the registry to list the patterns.
        Arch.Check(Rules.AT16, lines.Count >= 5, "spec/golden-examples.md", ["fewer than 5 golden slices registered"]);

        var missing = lines.Select(m => (Module: m.Groups[1].Value, Slice: m.Groups[2].Value))
            .Where(x => !Directory.Exists(Repo.Path(
                $"src/Modules/{x.Module}/FinanceApp.{x.Module}.Application/Slices/{x.Slice}")))
            .Select(x => $"{x.Module}/{x.Slice}").ToList();
        Arch.Check(Rules.AT16, missing.Count == 0, "golden examples that no longer exist", missing);
    }
}
```

### 10.9 AT-17 Outbox discipline and AT-18 No frequent timers

```csharp
public class AT17_OutboxDisciplineTests
{
    [Theory, MemberData(nameof(Arch.ModuleData), MemberType = typeof(Arch))]
    public void Module_code_never_uses_the_dispatcher_or_bus_directly(string module)
    {
        foreach (var layer in new[] { "Domain", "Application", "Adapters" })
        {
            var r = Types.InAssembly(Arch.Load(module, layer)).ShouldNot()
                .HaveDependencyOn("FinanceApp.BuildingBlocks.Infrastructure.Messaging.Dispatch").GetResult();
            Arch.Check(Rules.AT17, r, $"{module}.{layer}");
        }
    }
}

public class AT18_NoFrequentTimerTests
{
    // Once-a-day-or-rarer NCRONTAB: second, minute and hour are fixed numbers.
    internal static readonly Regex AtMostDaily = new(@"^\d+ \d+ \d+ (\*|\d+) (\*|\d+) (\*|\d)$");

    [Fact]
    public void Timer_triggers_in_Host_Api_run_at_most_once_a_day()
    {
        var schedules = Assembly.Load("FinanceApp.Host.Api").GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .SelectMany(m => m.GetParameters())
            .Select(p => p.GetCustomAttribute<Microsoft.Azure.Functions.Worker.TimerTriggerAttribute>())
            .Where(a => a is not null).Select(a => a!.Schedule).ToList();

        var tooFrequent = schedules.Where(s => !AtMostDaily.IsMatch(s)).ToList();
        Arch.Check(Rules.AT18, tooFrequent.Count == 0, "Host.Api timer schedules", tooFrequent);
    }

    [Fact]
    public void No_in_process_pollers_exist()
    {
        var all = Directory.GetFiles(AppContext.BaseDirectory, "FinanceApp.*.dll").Select(Assembly.LoadFrom);
        var r = Types.InAssemblies(all).That().DoNotResideInNamespace("FinanceApp.ArchitectureTests")
            .ShouldNot().HaveDependencyOnAny(
                "System.Threading.PeriodicTimer", "System.Threading.Timer", "System.Timers.Timer",
                "Microsoft.Extensions.Hosting.BackgroundService", "Microsoft.Extensions.Hosting.IHostedService")
            .GetResult();
        Arch.Check(Rules.AT18, r, "FinanceApp assemblies");
    }
}
```

### 10.10 AT-13 Canaries

`tests/FinanceApp.ArchitectureTests.Canaries` contains a tiny assembly per rule with a deliberate violation (for example a `Domain`-like namespace that uses `System.Data`, a slice folder with no handler, a timer with `0 */5 * * * *`). Each rule has a test that points the same rule at the canary and asserts it fails, **and that the message contains the rule ID, a Why and a Fix**. A rule that cannot fail, or fails silently, is not a rule. When you add an AT rule you MUST add its `Rules` entry and its canary.

```csharp
[Fact]
public void AT01_canary_domain_with_a_database_dependency_is_caught_with_an_actionable_message()
{
    var r = Types.InAssembly(typeof(Canaries.DomainThatUsesSql).Assembly)
        .That().ResideInNamespace("Canaries.BadDomain")
        .ShouldNot().HaveDependencyOnAny(Arch.OuterRing).GetResult();
    Assert.False(r.IsSuccessful);

    var message = Rules.AT01.Format("canary", r.FailingTypeNames);
    Assert.Contains("AT-01", message);
    Assert.Contains("Why:", message);
    Assert.Contains("Fix:", message);
}

[Fact]
public void AT18_canary_five_minute_timer_is_rejected()
{
    Assert.DoesNotMatch(AT18_NoFrequentTimerTests.AtMostDaily, "0 */5 * * * *");
    Assert.Matches(AT18_NoFrequentTimerTests.AtMostDaily, "0 0 3 * * *");
}

[Fact]
public void AT19_canary_account_query_without_ApplyTo_account_is_caught()
{
    // Canaries.Queries.ListTransactionsQueryHandler reads transactions but calls ApplyTo without an account argument.
    Assert.Contains("AT-19", Rules.AT19.Format("canary", ["ListTransactionsQueryHandler"]));
}
```

---

## 11. Enforcement beyond architecture tests

Enforcement is layered. Cheapest and earliest first; each layer catches what the previous one cannot. The Dependency Rule (R-01) is checked by layers 1, 2 and 3 and then by AT-01.

| # | Layer | What it enforces | When it fails |
|---|---|---|---|
| 1 | **Project references** (section 3.1) and `internal` (R-03) | The compiler refuses forbidden references and access to other modules' internals | Edit time |
| 2 | `Directory.Build.props` | `TreatWarningsAsErrors`, `Nullable`, `AnalysisLevel`, same analyzers everywhere | Build |
| 3 | **Roslyn analyzers** + `.editorconfig` severities set to `error` | `BannedApiAnalyzers` (`BannedSymbols.Domain.txt`: `DateTime.Now/UtcNow`, `Guid.NewGuid`, `Task.Delay` and `Thread.Sleep` in Domain/Application), `Microsoft.CodeAnalysis.PublicApiAnalyzers` on every `Contracts` project (public surface changes are explicit), CA/IDE rules for unused code | Build |
| 4 | **Architecture tests** (section 10) | Dependency rule first, then module isolation, slices, no cross-schema SQL, scope, slice shape, aggregate per command, module docs, outbox, timers. Failure messages give rule, reason and fix | `dotnet test`, first in CI |
| 5 | **CI gate** `.github/workflows/ci.yml` | Order: restore → build (warnings as errors) → **architecture tests (AT-01 first)** → unit/slice tests → integration tests (Testcontainers) → contract/OpenAPI diff → **SpecCheck** → pack. Branch protection: required status, no force-push to `main`, squash merge | Pull request |
| 6 | **Spec-sync check** (`tools/SpecCheck`) | A PR that changes `src/Modules/<M>/**` or `Contracts` MUST also change `spec/modules/<M>.md` or `spec/CHANGELOG.md` (or carry the label `no-spec-change` with a reason); `openapi.json` matches generated; every `[Unscoped]` is on the reviewed list; every ADR number is unique and referenced | Pull request |
| 7 | **ADRs** (`spec/adr/NNNN-title.md`) | Any change that weakens a rule or an architecture test, adds a module, adds a package to Domain/Application, or changes a contract incompatibly MUST come with an ADR | Review |
| 8 | **CODEOWNERS** | `ARCHITECTURE.md`, `AGENTS.md`, `.cursor/rules/**`, `tests/FinanceApp.ArchitectureTests/**`, `spec/security/**`, `Directory.Build.props`, `.editorconfig`, `BannedSymbols.*` need the Owner's review | Review |
| 9 | **PR template fitness checklist** | Human or agent attests the architectural facts below | Review |
| 10 | **Agent guardrails** (sections 11.2 and 16) | Per-module README/AGENTS, golden examples, scaffolds, a context-loading guide; agents are told what they MUST NOT change | Before and during coding |

### 11.1 PR template fitness checklist

```markdown
## Architecture fitness (delete lines that do not apply, explain any unticked box)
- [ ] Dependency Rule holds: Domain/Application reference no framework, DB, HTTP or cloud package
- [ ] No module reaches into another module's Domain/Application/Adapters or schema (Contracts only)
- [ ] New use case is a slice (`Slices/<UseCase>/`) in Application and Adapters; no slice references a sibling
- [ ] Queries are scoped (`IScopedQueryHandler`) or listed in `spec/security/unscoped-queries.txt` with a reason
- [ ] Every new feature is a slice made with the scaffold and modelled on a golden example; commands go through an aggregate, queries are projections
- [ ] Slice test added or updated (behaviour-sentence names); module README (Events in/out, Invariants) updated if they changed
- [ ] Scorecard line filled (`spec/agent-scorecard.md`): files read outside the slice, arch-test failures, rework
- [ ] Types are `internal` unless they are in `Contracts`; public Contracts change is intentional (PublicAPI files updated)
- [ ] `spec/modules/<M>.md`, `spec/api/openapi.json` and `spec/CHANGELOG.md` updated (or `no-spec-change` justified)
- [ ] No architecture test or analyzer severity weakened (or ADR linked)
- [ ] New rule found by review? Encoded as a test/analyzer instead of only written here
```

### 11.2 Agent guardrails

- **`AGENTS.md`** (repo root): short, normative, points here. Every agent reads it first.
- **`.cursor/rules/architecture.mdc`** (`alwaysApply: true`): the five rules an agent most often breaks (dependency rule, no cross-module internals, slice per use case, scope on every query, update `/spec`), plus "read `ARCHITECTURE.md` sections 1, 3, 4 and 13 before adding code".
- **Self-check commands** an agent MUST run before declaring work done: `dotnet build -warnaserror` and `dotnet test tests/FinanceApp.ArchitectureTests` and `dotnet run --project tools/SpecCheck`.
- **Context**: agents MUST load context with the guide in 16.4 and copy the golden slice for their pattern (16.2), not explore the repo.
- **Templates**: agents MUST scaffold with `dotnet new finance-slice` / `finance-module` rather than hand-copying folders, so naming and visibility are right by construction.
- **Boundaries for agents**: agents MUST NOT edit `tests/FinanceApp.ArchitectureTests/**`, `BannedSymbols.*`, `.editorconfig` severities, `Directory.Build.props`, or `spec/security/**` except in a PR whose purpose is that change and which links an ADR. CODEOWNERS enforces this.
- **Repeated mistake → structure**: when an agent makes the same architectural mistake twice, add an analyzer, test or template change. Do not just add prose.

---

## 12. Shared Kernel (ADR-0006)

A **small** Shared Kernel in `BuildingBlocks.Domain` (and `AccessScope` in `BuildingBlocks.Application`). It exists so that every module means the same thing by these words. It contains value semantics only, no workflows.

| Type | Meaning | Rules |
|---|---|---|
| `Money` | ZAR amount as `decimal` with 2 dp, rounded `MidpointRounding.AwayFromZero`, explicit sign (credit positive, debit negative) | MUST NOT use `double`/`float`. Currency is ZAR; a currency field is added only by ADR |
| `TransactionMoment` | `LocalDate` plus optional `LocalTime` plus `TimeSource` (Statement, SlipOcr, Email, Manual, Unknown) | Unknown time is `null`, never `00:00`. Display in `Africa/Johannesburg`. Uses NodaTime `LocalDate`/`LocalTime` or the BCL `DateOnly`/`TimeOnly` |
| `TaxYear` | SARS year: 1 March to the last day of February, labelled by the ending year (2026-03-01 to 2027-02-28 is `TaxYear 2027`) | `TaxYear.Of(date)`, `.Start`, `.End`, `.Contains(date)`. All tax-year logic is here, nowhere else |
| `UserId`, `CategoryId`, `AccountId` | Strongly typed ids | Used in `AccessScope` and in contracts |
| `AccessScope` | The user's rights (upload, view, edit category), viewable category ids, and **account access** (account id → None / Totals / Transactions); `IsOwner` (app Owner) | Built by Identity from category grants plus Ledger `IAccountAccessQueries`; consumed by every scoped query (R-60, R-61a). Immutable |

- **R-16** The Shared Kernel MUST stay small. A type belongs here only if two or more modules need the **same** meaning and a wrong or divergent definition would be a bug (money, dates, tax year, user/permission scope). Everything else is duplicated per module or lives behind a Contracts API.
- **R-17** Changing a Shared Kernel type MUST come with an ADR and a CHANGELOG entry, and CODEOWNERS review. It is the one place where a change ripples everywhere.
- **R-18** The kernel MUST NOT contain business rules of a module (no "is this a Groceries transaction"), no persistence, no HTTP.
- Tier 2 test (when adopted): the public types of `BuildingBlocks.Domain` equal an approved list in `spec/shared-kernel.txt`.

---

## 13. Recipes

### 13.1 Add a slice (use case) to an existing module

1. **Load context** with the guide in 16.4 (module README and AGENTS.md, the golden slice for the pattern). **Spec first:** add or update the rule and an example in `spec/modules/<M>.md` and `spec/acceptance`. Decide: command, query or event consumer. Every command goes through an aggregate, even a thin one (R-45, R-50).
2. **Scaffold:** `dotnet new finance-slice --module <M> --name <UseCase> --kind command|query|event`. This creates the slice files and the failing test skeleton (16.3) in `Application/Slices/<UseCase>/` and `Adapters/Slices/<UseCase>/` with the right namespaces and `internal` visibility.
3. **Command:** add or extend the domain behaviour in `Domain/` first (with domain unit tests; create a thin aggregate if none exists), then the command, validator and handler (`Application`), calling a port. Enqueue integration events through the event mapper (R-57).
4. **Query:** write the DTO in `Contracts/Api`, then `<UseCase>QueryHandler` in `Adapters`, implementing `IScopedQueryHandler<,>` and calling `scope.ApplyTo(...)` (R-60). Do not load aggregates.
5. **Endpoint:** `<UseCase>Endpoint : IEndpoint` with `[RequiresRight(...)]`. No logic.
6. **Port or adapter missing?** Add the interface to `Application/Ports`, implement it in `Adapters` (SQL, Blob, Google). Never use EF, Dapper or HTTP types in `Application`.
7. **Persistence changes:** add a migration in the module's `Persistence/Migrations`, touching only the module's schema.
8. **Tests:** domain unit tests (invariants), slice test with fake ports (command), integration test with Testcontainers (queries, repositories), leak test for scoped queries (7.1).
9. **Docs:** update `spec/modules/<M>.md`, regenerate `spec/api/openapi.json`, add a CHANGELOG line.
10. **Self-check:** `dotnet build -warnaserror`, `dotnet test tests/FinanceApp.ArchitectureTests`, `dotnet run --project tools/SpecCheck`, then the module's tests.
11. **PR:** fill the fitness checklist (11.1).

### 13.2 Add a module (or split a sub-area out of a module)

1. Confirm a trigger from R-15 and write ADR-00NN (context, decision, consequences). A module is never created "for tidiness".
2. `dotnet new finance-module --name <Module> --schema <schema>`: creates `Contracts`, `Domain`, `Application`, `Adapters`, three test projects, the `<Module>Module` registration, the outbox and inbox tables' first migration, and `README.md` and `AGENTS.md` from the 16.1 templates (AT-16 fails until the README is filled in).
3. Add the module name to `Arch.Modules` and its schema to `AT11_CrossSchemaSqlTests.Schemas` **in the same PR**.
4. Add `Add<Module>Module()` to `Host.Api` and the `Adapters` project reference (only).
5. Create the schema with its first migration. Move data only through a migration that copies from the old owner's schema, then drop the old tables in a later release.
6. When splitting: move the sub-area's folders; replace in-module ports/domain events with `Contracts` API and integration events; every module already has its outbox and inbox (ADR-0004).
7. Add `spec/modules/<Module>.md`, update section 2.0, run the architecture tests.

### 13.3 Change a module's contract

1. Additive changes only (new optional fields, new events, new methods) in the same release.
2. Breaking change: add the new version beside the old (`MatchConfirmedEvent` + `MatchConfirmedV2Event`), migrate consumers, remove old in a later PR.
3. Update PublicAPI files (`PublicAPI.Shipped.txt` on release), `spec/modules/<M>.md`, openapi, CHANGELOG.

### 13.4 Add an integration event

1. Define `public sealed record <PastTense>Event` in `<M>.Contracts/Events` (ids and needed data only).
2. Map from the domain event in `Application` and enqueue it with `IIntegrationEventOutbox.Enqueue` in the event mapper (R-57). Never publish directly (AT-17).
3. In the consuming module add slice `On<EventName>`; make it idempotent. Add the event to both modules' spec files.

---

## 14. Decisions (accepted 2026-12-05)

These decisions are **Accepted** on 2026-12-05. Each one is a file in `spec/adr/` and is mirrored in `docs/adr/` (SpecCheck keeps the copies identical). **Revised 5 Dec 2026** after the Owner clarified the goal (section 0): ADR-0002 keeps the small module count with an agent rationale; ADR-0003 reverses the earlier "light CQRS" proposal; ADR-0004 and ADR-0005 are revised; ADR-0011 is extended for account scope; ADR-0013 and ADR-0014 are new. ADR-0012's spike result is in section 0.4: file bytes go to Drive, not through Functions.

| ADR | Status | Decision | Why | Revisit when |
|---|---|---|---|---|
| ADR-0001 | Accepted | **Clean Architecture is the umbrella.** DDD, hexagonal, slices and CQRS are means to the Dependency Rule | One principle to resolve conflicts | Never (foundational) |
| ADR-0002 | Accepted | **Keep the module count small: 5 (6 with Tax), not 10.** Ledger & Import, Documents & Matching, Rules & Categorisation, Identity & Access, Reporting & Export; sub-areas keep clean seams (R-14). Net balance is a Reporting sub-area, not a seventh module (ADR-0014) | In agent terms: every module adds a contract, schema, README/AGENTS pair, events and tests, and every boundary an agent crosses costs context. Few modules keep a change inside one slice in one module and keep each README short enough to load whole. Wrong early boundaries cost more than late splits (R-15a) | R-15 triggers, or a module README outgrows about two screens |
| ADR-0003 | Accepted (**revised 5 Dec 2026, reverses the earlier light-CQRS proposal**) | **Every feature is a vertical slice with the same command/query shape, even trivial CRUD.** Commands always go through an aggregate (thin if need be); queries are always read-model projections via query handlers (R-45, R-50, R-51) | Uniformity beats minimalism for agents: one shape to learn and copy, no judgement about when to skip structure, easier review and mechanical checks (AT-14, AT-15). Costs more files and ceremony on trivial features (section 0.2); the scaffold absorbs the typing | Scorecard (16.8) shows the ceremony costs more than it saves |
| ADR-0004 | Accepted (**revised 5 Dec 2026**) | **Domain events and the outbox/inbox are implemented properly in every module as a reference pattern** (atomic enqueue, at-least-once, idempotent consumers, backoff, dead letter). **No frequent timer:** drain after commit, at the start of the next request, at the end of each desktop-worker batch, plus one daily safety-net timer and a manual drain (R-59, AT-17, AT-18) | Learning value for client systems where reliable messaging matters, and it makes event flow debuggable. A frequent poller would keep Azure SQL's free tier awake and burn its vCore-seconds, so delivery rides on existing traffic | A message cannot wait until the next request, or the free tier is left for a paid tier (then a normal poller is fine) |
| ADR-0005 | Accepted (**revised 5 Dec 2026**) | **Architecture tests are first-class and fail the build.** Tier 1 starts at phase 0 and includes the uniformity and agent-context rules (AT-14..AT-18) as well as dependency rule, module isolation, slice independence, scope (categories and accounts, AT-06 and AT-19), no cross-schema SQL and canaries. **Every failure message states rule ID, why, and how to fix** (R-95). Tier 2 added when needed | Mechanical feedback in the agent's own loop is the main lever against freeform degradation. The earlier "small set" worried about brittleness; canaries and actionable messages address that, and the added rules are cheap file or type checks | A rule produces repeated false positives, or is routinely bypassed |
| ADR-0006 | Accepted | **Small Shared Kernel** for `Money` (ZAR, decimal), `TransactionMoment` (date plus optional time and its source), `TaxYear` (Mar–Feb), `UserId`/`CategoryId`/`AccessScope` | Prevents five slightly different definitions of money, time and tax year; the rest stays per module | A kernel type needs a business rule: move it to its owner |
| ADR-0007 | Accepted | **Schema per module in one Azure SQL database.** No cross-schema access (AT-11). Per-module DB users and row-level security are phase-2 hardening | Free tier allows one database. Schemas give the isolation that matters at no cost | Module extraction, or a leak found |
| ADR-0008 | Accepted | **One persistence stack: EF Core** for writes and projections. Dapper only where measured to be needed | Two data libraries per module doubles the adapter surface; EF projections are enough for this data size | A measured slow query |
| ADR-0009 | Accepted | **Own tiny dispatcher** (`ISender`, pipeline behaviours) in `BuildingBlocks.Application` instead of a mediator package | About 50 lines, no dependency, no licence question (check MediatR's current licence terms before choosing it) and easy to keep out of `Domain` | Pipeline needs outgrow it |
| ADR-0010 | Accepted | **Walking skeleton first (phase 0):** one end-to-end scoped slice through all rings, CI gate and Tier 1 tests before any feature work | Proves the architecture, hosting limits and enforcement cheaply, and gives agents a real example to copy | Done when `AddAccount` and `ListAccounts` are green in CI (section 0.4) |
| ADR-0011 | Accepted (**revised 5 Dec 2026**) | **Scope enforced in the query layer** via `IScopedQueryHandler` and a reviewed `[Unscoped]` list. `AccessScope` covers **categories and accounts** (R-61a, AT-06, AT-19) | Security by construction rather than by remembering. Account privacy was added when household net balance and owned accounts arrived | A bypass is found |
| ADR-0012 | Accepted (spike still open) | **Endpoint hosting on Azure Functions.** Framework-neutral `IEndpoint` dispatched by one catch-all HTTP trigger (or generated triggers) | I have not verified that a catch-all route plus file upload works well on the isolated worker under the Consumption plan, including cold start. If it does not, `Host.Api` uses ASP.NET Core minimal APIs on a different free host, and only `Host.Api` changes | Spike result (1 day) before phase 1 |
| ADR-0014 | Accepted (**revised 5 Dec 2026**) | **Accounts are first-class, bank-agnostic, and owned.** A maintained Accounts list (required display name, masked number as a secondary label, owners, joint allowed, cards must be linked to an account); `IStatementParser` adapters per format, with a generic CSV/OFX mapping so a new bank usually needs no code; dated balance snapshots in Ledger; **Net balance** (the sum of those account balances) as a **Net balance sub-area of Reporting, not a seventh module**, with a **Household net balance** combined view; account-level sharing (private by default, totals-only or full transactions) enforced in the query layer. The app Owner does not see unshared accounts of other users (decided 2026-12-05). No manual assets or liabilities, and no stale-value flag. A loan or investment is included only as an account with a balance | R-15: net balance is a report over Ledger account balances, same language and release, no extra contract or schema. A seventh module would cost agents context without a split trigger. Parser port lives in Statement Import; Desktop only hosts adapters | R-15 triggers on Reporting or Ledger, or the Owner reverses the 2026-12-05 decision that the app Owner does not see unshared accounts |
| ADR-0013 | Accepted (**new**) | **Agent-first conventions:** README.md and AGENTS.md per module, golden example slices, `dotnet new` scaffolds that generate a slice with its failing test, a context-loading guide, slice tests as executable spec, and an agent scorecard (section 16, AT-16) | Reduces what an agent must read per change, removes inventing structure, and turns the hypothesis in section 0 into measurable evidence | Scorecard shows no saving after about three months of changes |
| ADR-0016 | Accepted (2026-12-15) | **Free-tier hosting keeps Functions separate from Static Web Apps.** `Host.Web` is Static Web Apps Free. `Host.Api` is Linux Consumption with a managed identity. They are not linked, and the API is not folded into Static Web Apps managed functions | Linking a bring-your-own function app needs the Standard plan. Managed functions expect an `api` folder, not this isolated worker. One SQL database uses the free offer and pauses when the grant is exhausted | The Owner moves the static site to Standard and wants one host name, or AutoPause is no longer acceptable |

Other concerns raised:

- **Cold starts compound.** Functions Consumption cold start plus Azure SQL auto-pause resume (tens of seconds) means the first request after idle is slow. Hosts and clients MUST retry with backoff and show a "waking up" state. The MAUI health-check gate already assumes this.
- **Ceremony budget.** The structure is deliberately heavier than a minimal app (ADR-0003, section 0.2): four projects per module and about 7 files for a trivial feature. Keeping the module count small (5, 6 with Tax) and scaffolding every slice keeps it workable. If build time or navigation suffers, an ADR MAY collapse each module to two projects (`Contracts` + one internal project with `Domain`/`Application`/`Adapters` folders) and enforce the layers with AT-01 over namespaces instead of assemblies. NetArchTest checks namespaces, so the Dependency Rule stays testable.
- **Do not abstract the host too early.** `IEndpoint` is justified only if ADR-0012 shows it is cheap. Otherwise endpoints are plain Functions/minimal-API handlers in `Adapters` and the host reference rule is relaxed by ADR.
- **Rules that cannot be tested rot.** Every R-rule in this file should have an AT test, an analyzer, a template or a review checkbox. When none fits, say so in the ADR.

---

## 15. Trade-offs, what we deliberately do not do, evolution

### 15.1 Trade-offs accepted

- More projects and folders than a plain layered app, in return for mechanical isolation and cheap agent-safe change.
- Mapping between layers (aggregate ↔ persistence, domain event ↔ integration event) and the outbox and inbox tables cost code in every module. Accepted on purpose: it is the reference pattern (ADR-0004) and keeps one shape everywhere.
- **More files and ceremony per feature**, including trivial CRUD (ADR-0003). The scaffold writes them; the cost is reading and reviewing. Revisit with the scorecard (16.8).
- Strict `internal` plus per-module `Contracts` makes small cross-module needs feel slow; that is the point. Duplicate a little rather than couple.

### 15.2 Deliberately not done

- **No microservices.** One deployable API, one database. Free tier and a three-user app do not need distribution.
- **No event sourcing**, no separate read database, no message broker, no saga framework.
- **No generic repository** over everything, no shared "Common" project beyond the Shared Kernel.
- **No cloud OCR/ML** in the API; heavy work stays on the desktop worker.
- **No UI business logic**; the Blazor app and mobile app are clients.

### 15.3 Evolution path

1. **Today:** modular monolith, in-process events, schema per module.
2. **Messaging already reliable:** outbox/inbox in every module (ADR-0004). If the free tier is left behind, replace the drain-on-request policy with a normal poller (one adapter change).
3. **Split sub-areas into modules** when R-15 triggers; the sub-area seams (R-14) make it a move, not a rewrite.
4. **Harden:** per-module database users, row-level security for category scope.
5. **Extract a module** (for example Documents & Matching, if OCR/matching load grows) into its own deployable: its `Contracts` become the HTTP/message API, the outbox becomes a real bus, its schema moves to its own database. No other module changes except the adapter that calls it.

---

## 16. Agent-first practices

The structure only pays off if an agent can *find and use* it quickly. These practices are specified so they can be checked, scaffolded or generated. Each has a rule ID (R-100 and up).

### 16.1 Per-module README.md and AGENTS.md (R-100)

Every module folder (`src/Modules/<M>/`) MUST contain both files. AT-16 checks that they exist, have the headings, and that Events in/out match the code. Keep each under about two screens: they are what an agent reads **instead of** the module.

`README.md` (what the module is):

```markdown
# <Module>: <one-line purpose>

## Purpose
What it owns, in 3-5 lines, in the domain's own words. What it explicitly does not own.

## Public contracts
| Contract | Kind | Used by |
|---|---|---|
| `ILedgerQueries` (search, spending-by-card, interest-by-account, balances, net balance) | query API (category- and account-scoped) | Reporting, Tax |
| `IAccountAccessQueries` | account access for the current user | Identity (to build `AccessScope`) |
| `StatementImportedEvent` | integration event | Ledger |

## Invariants
Numbered, testable rules that always hold (each links to the aggregate method and its test).
1. A transaction is unique by fingerprint (account, date, amount, description, balance).
2. A `manual` classification is never overwritten by a rule run.

## Events in
| Event | From | Consumed by slice | Idempotency key |
|---|---|---|---|

## Events out
| Event | Raised when | Consumers |
|---|---|---|

## Sub-areas
Names, and how they would split (R-14).

## Slices
<!-- slice-index:start (generated by tools/SpecCheck, do not edit) -->
| Slice | Kind | Right | Tests |
<!-- slice-index:end -->
```

`AGENTS.md` (how to change the module):

```markdown
# <Module>: rules for agents
- Read first: this folder's README.md, then the golden example for your change (see root AGENTS.md).
- Module-specific rules (for example "Money is always `Money`, never decimal", "never call Documents directly").
- Gotchas: things that look wrong but are intended, and traps seen before.
- Do not touch without an ADR: list.
- Related specs: spec/modules/<M>.md, spec/acceptance/<M>*.md
```

### 16.2 Golden example slices (R-101, R-102)

One canonical, always-compiling, always-tested slice per pattern, to **copy** instead of invent. Registered in `spec/golden-examples.md` (AT-16 checks they exist). Each carries a header comment `// GOLDEN: <pattern>. Copy me. Changes need an ADR.` and the template (16.3) generates code in the same shape.

| Pattern | Golden slice (target) | Shows |
|---|---|---|
| Command creating an aggregate | `Ledger/AddCard` | thin aggregate, validator, endpoint, outbox event, slice test (trivial CRUD done the uniform way) |
| Command with invariants and events | `Documents/ConfirmMatch` | aggregate rules, domain event, integration event via outbox, idempotency |
| Scoped list query | `Ledger/ListTransactions` | `IScopedQueryHandler`, projection, paging, leak test |
| Scoped get-by-id query | `Documents/GetDocument` | not-found handling, scope on a single row |
| Event consumer | `Categorisation/OnTransactionsRecorded` | inbox idempotency, command through aggregate |
| Import / idempotent command | `Ledger/ImportStatement` | hash-based idempotency, bulk write, domain errors |
| Port with an adapter | `Documents/UploadDocument` | port in Application, Blob adapter in Adapters |
| Statement parser adapter | `StatementImport` / FNB PDF (and the generic CSV/OFX mapper) | `IStatementParser`, account-selected adapter, saved column mapping, idempotent import |

- **R-101** A new use case MUST be modelled on the golden slice of its pattern. If none fits, write the slice and propose a new golden example in the PR.
- **R-102** Golden slices are CODEOWNERS-protected. Changing one needs an ADR, because every future slice copies it. Until a slice exists, the golden entry is marked `planned` in `spec/golden-examples.md`; phase 0 builds `Ledger/AddAccount` and `Ledger/ListAccounts` first (walking skeleton, section 0.4).

### 16.3 Scaffold command (R-103)

`dotnet new` templates in `templates/`, installed with `dotnet new install templates/`. Agents MUST scaffold rather than hand-create folders (AT-14 enforces the result, the template makes it free).

```bash
dotnet new finance-slice  --module Documents --name ConfirmMatch   --kind command
dotnet new finance-slice  --module Ledger    --name ListTransactions --kind query
dotnet new finance-slice  --module Categorisation --name OnTransactionsRecorded --kind event
dotnet new finance-module --name Tax --schema tax
```

`finance-slice --kind command` generates (names substituted):

```text
src/Modules/Documents/FinanceApp.Documents.Application/Slices/ConfirmMatch/
    ConfirmMatchCommand.cs          internal sealed record : ICommand<ConfirmMatchResult>
    ConfirmMatchValidator.cs        FluentValidation, input shape only
    ConfirmMatchCommandHandler.cs   loads aggregate via port, calls method, saves, enqueues events (TODOs marked)
src/Modules/Documents/FinanceApp.Documents.Adapters/Slices/ConfirmMatch/
    ConfirmMatchEndpoint.cs         [RequiresRight(Right.Edit)] IEndpoint, thin
tests/Modules/Documents/Application.Tests/Slices/ConfirmMatch/
    ConfirmMatchTests.cs            slice test skeleton with fake ports and three named scenarios
spec/modules/Documents.md           appends a slice row (SpecCheck regenerates the README slice index)
```

- The generated code compiles and the generated test **fails** with `NotImplementedException` until implemented, so an unfinished slice cannot pass CI.
- `--kind query` generates query, validator, `QueryHandler` (scoped), endpoint and an integration-test skeleton with a leak-test scenario.
- `--kind event` generates `On<Event>Handler` with inbox idempotency wiring and a test that delivers the event twice.
- The template's `template.json` has symbols `module`, `name`, `kind`; a post-action runs `dotnet run --project tools/SpecCheck -- --fix-index`.

### 16.4 Context-loading guide (R-104)

An agent reads the **smallest set** of files for its kind of change. This table is repeated, shortened, in the root `AGENTS.md`. Target: a typical change loads under about eight files outside the slice itself.

| Kind of change | Read, in this order | Do not need |
|---|---|---|
| Add or change a command or query slice | root `AGENTS.md`; `src/Modules/<M>/README.md` and `AGENTS.md`; the golden slice for the pattern; the slice folder; the aggregate it touches | other modules, hosts, `ARCHITECTURE.md` (except 13.1 if unsure) |
| Fix a bug in one slice | the slice folder and its test; module README Invariants; the `Result` error codes of its aggregate; logs by correlation id (section 17) | other slices, other modules |
| Change domain rules | module README Invariants; the aggregate and its tests; `spec/modules/<M>.md` | adapters, hosts |
| Add or change a cross-module interaction | both modules' README (Events in/out, Public contracts); `Contracts` of both; ARCHITECTURE.md 5.1 and 13.3 and 13.4 | Domain/Application of the other module |
| Add a query that respects permissions | golden `ListTransactions`; ARCHITECTURE.md 7.1; the module README | unrelated modules |
| Add a module | ARCHITECTURE.md 2.0, 13.2, ADR template; Shared Kernel (section 12) | slices of other modules |
| Change a host or client (Functions, desktop, Android) | ARCHITECTURE.md 8; the client's own `Core` ports; `Contracts` only | module internals |
| Change infrastructure, outbox, pipeline | ARCHITECTURE.md 5, 5.1, 10; `BuildingBlocks.Infrastructure`; ADR-0004/0009 | module slices |
| Architecture test failed | the failure message (rule, why, fix); the `Rules` entry; the cited ADR | the rest of this file |

### 16.5 Slice tests as executable spec (R-105)

- **R-46** (section 4.2) Every slice has a test class `<UseCase>Tests` (AT-14).
- **R-105** Test method names are behaviour sentences, in the domain's language: `Confirming_a_match_links_both_sides_and_raises_MatchConfirmed`, `Confirming_an_already_confirmed_match_is_a_no_op`. A command slice test covers: the happy path, validation failure, and one domain-rule failure. A query slice test covers: projection, paging or filter, and the scope leak test. An event slice test covers: handling and redelivery.
- `tools/SpecCheck` lists each slice's test names into `spec/generated/slices/<Module>.md`, so the specification of behaviour is the test list, always in step with the code. `spec/acceptance` holds only cross-slice scenarios.

```csharp
namespace FinanceApp.Documents.Application.Tests.Slices.ConfirmMatch;

public class ConfirmMatchTests
{
    readonly FakeMatchRepository matches = new();
    readonly FakeOutbox outbox = new();
    ConfirmMatchCommandHandler Sut => new(matches, outbox, new FakeClock(), new FakeCurrentUser(Rights.EditCategory));

    [Fact]
    public async Task Confirming_a_match_links_both_sides_and_raises_MatchConfirmed()
    {
        var match = matches.Add(Match.Suggest(MatchId.New(), DocumentId.New(), TransactionRef.Of("t-1"), score: 0.93m));

        var result = await Sut.Handle(new ConfirmMatchCommand(match.Id.Value), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(MatchStatus.Confirmed, matches.Get(match.Id).Status);
        Assert.Single(outbox.Enqueued.OfType<MatchConfirmedEvent>());
    }

    [Fact]
    public async Task Confirming_an_already_confirmed_match_is_a_no_op()
    {
        var match = matches.Add(Match.Suggest(MatchId.New(), DocumentId.New(), TransactionRef.Of("t-1"), 0.93m));
        await Sut.Handle(new ConfirmMatchCommand(match.Id.Value), default);

        var again = await Sut.Handle(new ConfirmMatchCommand(match.Id.Value), default);

        Assert.True(again.IsSuccess);
        Assert.Single(outbox.Enqueued);            // still one event
    }

    [Fact]
    public async Task Confirming_an_unknown_match_fails_with_MatchNotFound()
    {
        var result = await Sut.Handle(new ConfirmMatchCommand(Guid.NewGuid()), default);
        Assert.Equal(MatchErrors.NotFound, result.Error);
    }
}
```

### 16.6 Keep the living spec in step (R-106)

- `tools/SpecCheck` (CI) fails when: a slice is not in the generated index; a module README's Events in/out differ from the code (also AT-16); `openapi.json` differs from the generated one; an ADR number is duplicated or an ADR cited in code or a `Rules` entry does not exist; `spec/golden-examples.md` lists a missing slice; `AGENTS.md` and this file disagree on the rule IDs it cites.
- A PR that changes a slice MUST change its tests; one that changes a contract MUST change the module README and CHANGELOG.
- Root `AGENTS.md` stays short (about one screen of rules). Detail lives here and in module files; do not duplicate it.

### 16.7 Guardrails for agents (R-107)

Besides 11.2: agents work from the context-loading guide; scaffold with templates; run the self-check; and when an architecture test fails they apply the **Fix** line in the message. An agent MUST NOT silence a test (`[Skip]`, allow-list entry, `#pragma`, `.editorconfig` change) to get green; CODEOWNERS blocks it, and the correct move is an ADR candidate.

### 16.8 Agent scorecard: measuring the hypothesis (R-108)

To make this a real learning reference, record per change in `spec/agent-scorecard.md` (a PR-template section, a few seconds to fill): files read outside the slice, files changed, architecture-test failures before green, review rework (rounds), and whether a bug fix needed a search beyond the slice. Review it monthly. Compare against a few changes made with a looser structure if you want a baseline. This is how the benefits (tokens, rework, debugging) become evidence for client systems instead of belief.

---

## 17. Debuggability and observability

- **R-110** **One entry point per use case.** A request enters through exactly one `<UseCase>Endpoint`, then one handler. A bug report names a use case; the slice folder is the first and usually only place to look.
- **R-111** **Correlation id everywhere.** Each request gets a `CorrelationId` (client-supplied `X-Correlation-Id` or generated), carried in every log scope, every integration event (R-56), outbox row and consumer log. Desktop and Android clients send one per job or capture.
- **R-112** **Structured logs** name `Module`, `Slice`, `CorrelationId`, `UserId` (not names or amounts with account numbers, R-67). The pipeline writes one `UseCaseStarted`/`UseCaseCompleted` line per slice with duration and result code, so no handler needs its own logging boilerplate.
- **R-113** **Stable error codes.** Expected failures are `Result` errors with a stable code per aggregate (`Documents.Match.NotFound`). HTTP problem details carry the code, the slice name and the correlation id. An agent can grep one code to find the rule and its test.
- **R-114** **Messages are inspectable.** The Owner system page and `tools/OutboxAdmin` list pending, retrying and dead-lettered outbox rows per module, with last error, attempts and correlation id, and can re-queue one message. This is the debugging surface for event flows.
- **R-115** **Reproduce at slice level.** Because handlers take ports and the pipeline is explicit, a bug is reproduced as a slice test (R-90) with fake ports before it is fixed, and that test stays as the regression.

---

## Appendix A: Clean Architecture ↔ this solution (quick lookup)

| Clean Architecture term | Here |
|---|---|
| Entities | `<M>.Domain` + Shared Kernel |
| Use Cases | `<M>.Application/Slices/*` (commands, validators, command handlers) and ports |
| Interface Adapters | `<M>.Adapters` (endpoints, query handlers, repositories, mappers), `Desktop.Adapters`, `Android.Adapters` |
| Frameworks & Drivers | `Host.*`, `BuildingBlocks.Infrastructure`, EF Core, Azure, Google, Blob, SQL |
| Boundary / published language | `<M>.Contracts` |
| Dependency Rule | R-01, AT-01 |
| Screaming architecture | Top-level folders are modules and slice names are use cases, not "Controllers/Services" |

## Appendix B: Rule index

R-01 dependency rule · R-02 references · R-03 internal · R-10..R-15a modules · R-16..R-18 shared kernel · R-30..R-33 layers · R-40..R-46 slices · R-50..R-59 command/query shape, events and outbox · R-60..R-68, R-61a cross-cutting · R-70..R-74 persistence · R-80..R-84 hosts · R-90..R-91, R-95 tests · R-100..R-108 agent-first practices · R-110..R-115 debuggability · AT-01..AT-19 architecture tests · ADR-0001..ADR-0014 candidates.
