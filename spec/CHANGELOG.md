# Changelog

## 2026-12-05

- Accepted ADR-0001 through ADR-0014. The app Owner does not see unshared accounts of other users.
- Added the living spec: product overview, permissions, domain model, phase 0 schema, module notes, report shapes, desktop worker and Android.
- Phase 0 walking skeleton: Shared Kernel, five module projects, Ledger `AddAccount` and `ListAccounts` with EF Core, SQLite tests, Azure SQL as config only, Tier 1 architecture tests with canaries, `dotnet new finance-slice`, and a CI workflow.
- Google sign-in and Azure deployment are not implemented. ADR-0012's file-upload spike is still open.
