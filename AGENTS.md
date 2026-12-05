# AGENTS.md: rules for coding agents on the Finance app

Normative. Read this file first. Then load **only** the context for your kind of change (table below). Do not read `ARCHITECTURE.md` end to end; use its section numbers. Key words MUST / MUST NOT / SHOULD are as in RFC 2119.

## Why the rules are strict

This app is built to be maintained by agents. A strict, uniform structure means you need to know little of the app to change it, produce less code to rewrite, and debug from one slice and one log trail. Follow the shape; do not invent one.

## Principle

**Clean Architecture.** The **Dependency Rule** (R-01) comes first: source-code dependencies point **inward only** (Frameworks & Drivers → Interface Adapters → Use Cases → Entities).

| Ring | Project |
|---|---|
| Entities | `FinanceApp.<Module>.Domain` + Shared Kernel (`BuildingBlocks.Domain`) |
| Use Cases | `FinanceApp.<Module>.Application` (slices, ports) |
| Interface Adapters | `FinanceApp.<Module>.Adapters` (endpoints, query handlers, repositories) |
| Frameworks & Drivers | `FinanceApp.Host.*`, EF Core, Azure, Google, Blob |
| Published language | `FinanceApp.<Module>.Contracts` (depends on nothing) |

DDD, modular monolith, hexagonal ports and adapters, vertical slices and uniform CQRS are the means. If rules conflict, keep the Dependency Rule.

## Load this context (R-104)

| Kind of change | Read, in order |
|---|---|
| Add or change a slice | this file; `src/Modules/<M>/README.md` and `AGENTS.md`; the golden slice for your pattern (`spec/golden-examples.md`); the slice folder; the aggregate it touches |
| Fix a bug in a slice | the slice folder and its test; module README "Invariants"; the aggregate's error codes; logs by correlation id (`ARCHITECTURE.md` 17) |
| Change domain rules | module README "Invariants"; the aggregate and its tests; `spec/modules/<M>.md` |
| Cross-module interaction | both modules' README (Events in/out, Public contracts) and `Contracts`; `ARCHITECTURE.md` 5.1, 13.3, 13.4 |
| Permission-aware query | golden `Ledger/ListTransactions`; `ARCHITECTURE.md` 7.1 |
| New module | `ARCHITECTURE.md` 2.0, 13.2, 12 (needs an ADR) |
| Host or client (Functions, desktop, Android) | `ARCHITECTURE.md` 8; the client's `Core` ports; `Contracts` only |
| Architecture test failed | the failure message (rule ID, why, fix) and the cited ADR. Apply the Fix line |

Target: under about eight files outside the slice. If you need more, a README is missing something: say so in the PR.

## MUST rules

1. **Dependency Rule (R-01, AT-01).** `Domain` and `Application` MUST NOT reference EF Core, Dapper, SQL, ASP.NET, Azure, Google, HTTP clients, or any `Adapters` project. Define a port in `Application`, implement it in `Adapters`.
2. **Modules (R-02, AT-02).** Use another module only through its `Contracts`. MUST NOT reference its `Domain`, `Application` or `Adapters`, or read its schema (AT-11).
3. **Visibility (R-03).** Types are `internal` unless they live in `Contracts`. The only public type outside `Contracts` is `<Module>Module`.
4. **Every feature is a slice (R-40..R-46, AT-14).** One use case = `Slices/<UseCase>/` in `Application` and `Adapters`: command or query, validator, handler, endpoint, and a test. **Even trivial CRUD.** No shortcuts, no services or controllers touching tables. No slice references a sibling slice (AT-03).
5. **Scaffold, do not hand-make (R-103).** `dotnet new finance-slice --module <M> --name <UseCase> --kind command|query|event`. Model it on the golden slice for the pattern (R-101). Changing a golden slice needs an ADR.
6. **Commands go through an aggregate (R-50, AT-15)**, thin if need be. Queries are projections in a query handler and never load aggregates (R-51). Commands return small results, never domain objects.
7. **Permissions (R-60, AT-06, AT-19).** Every query handler is `IScopedQueryHandler` and applies `scope.ApplyTo(...)` in the query, including account access. `[Unscoped("reason")]` needs an entry in `spec/security/unscoped-queries.txt`. Add a leak test. Accounts are private to their owners unless shared. The app Owner does not see another user's unshared accounts (decided 2026-12-05).
8. **Events (R-55..R-59, AT-17, AT-18).** Enqueue integration events through the outbox mapper, in the same transaction. Never use the dispatcher or bus directly. Consumers are `On<Event>` slices and idempotent (inbox). **No timer or poller more frequent than daily** (it would keep Azure SQL awake).
9. **Shared Kernel (R-16..R-18).** Use `Money` (ZAR, decimal), `TransactionMoment` (date, optional time + source; unknown time is blank, never 00:00), `TaxYear` (1 Mar to end Feb), `UserId`, `CategoryId`, `AccessScope`. Changing the kernel needs an ADR.
10. **Time and ids (R-66).** No `DateTime.Now/UtcNow` or `Guid.NewGuid()` in `Domain`/`Application`; use `IClock` and `IIdGenerator`. Display time in `Africa/Johannesburg`.
11. **Slice tests are the executable spec (R-105).** Behaviour-sentence names; happy path, validation failure, one domain failure (query: projection, filter, leak; event: handle and redeliver).
12. **Keep the docs true (R-100, R-106).** Update the module `README.md` (Invariants, Events in/out), `spec/modules/<M>.md`, `spec/api/openapi.json` and `spec/CHANGELOG.md` in the same PR. AT-16 and SpecCheck check this.
13. **Guarded files.** MUST NOT weaken, skip or delete architecture tests, `Rules` entries, `BannedSymbols.*`, analyzer severities, `.editorconfig`, `Directory.Build.props`, `spec/security/**` or golden slices, unless the PR's purpose is that change and it links an ADR.
14. **No casual modules or packages.** New module: `ARCHITECTURE.md` 13.2 and an ADR. No new package in `Domain`/`Application`.

## Before you code

1. Load context (table above). Find the module and sub-area in `ARCHITECTURE.md` 2.0.
2. Decide: command, query or event consumer. Scaffold it.
3. Write the domain rule and its test first when there is an invariant. The generated slice test fails until you implement it.

## Before you say "done"

```bash
dotnet build -warnaserror
dotnet test tests/FinanceApp.ArchitectureTests     # AT-01 dependency rule runs first; MUST be green
dotnet run --project tools/SpecCheck
dotnet test                                         # slice, module, acceptance and contract tests
```

Then fill the **Architecture fitness** checklist in the PR template and the scorecard line (`spec/agent-scorecard.md`).

## When something is hard

- A rule blocks you: do not work around it (no `InternalsVisibleTo`, reflection, shared "Common" project, cross-schema SQL, `[Skip]`, allow-list edits). Write an ADR candidate in `spec/adr/` and ask the Owner.
- An architecture test fails: read the message, apply its Fix line, re-run. The message names the rule, why it exists and where to read more.
- You made the same architectural mistake twice: propose an analyzer, test, template or golden-example change, not more prose.
- Business rules and bank-statement specifics (FNB date-only rows, several cards identified by last four digits, CGT improvements vs equipment) are in `/spec`, not here.

Owner: Gerrie Pretorius. Last reviewed: 2026-12-05.
