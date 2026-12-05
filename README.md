# Personal finance tracker

A small household ledger, built as a modular monolith so an agent can change one slice without loading the rest. The rules are in `AGENTS.md` and `ARCHITECTURE.md`. The product spec is in `spec/`.

Phase 0 is a walking skeleton: add an account and list the accounts you are allowed to see. Google sign-in and Azure are not deployed. The API trusts an `X-User-Id` header while `local.settings.json` points at a local SQLite file. Do not deploy that stub.

## Run the tests

```bash
dotnet build -warnaserror
dotnet test tests/FinanceApp.ArchitectureTests
dotnet test
dotnet run --project tools/SpecCheck
```

CI on `main` runs the same steps. Architecture tests fail the build when a dependency, a slice or an account query breaks the rules.

## Run the API and the web app

The API is an isolated Azure Functions app. Install [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local) v4 and start Azurite (the Functions host wants a storage emulator). From the repo root:

```bash
cd src/Hosts/FinanceApp.Host.Api
func start
```

The stub listens on `http://localhost:7071/api`. In another terminal:

```bash
dotnet run --project src/Hosts/FinanceApp.Host.Web
```

Open `http://localhost:5174`. The page can switch between three sample roles (owner, partner, family member). Each role only sees accounts it owns. The owner flag does not reveal another role's accounts.

Sample user ids, not real people:

| Role | X-User-Id |
|---|---|
| owner | `11111111-1111-1111-1111-111111111111` |
| partner | `22222222-2222-2222-2222-222222222222` |
| family member | `33333333-3333-3333-3333-333333333333` |

`POST /api/accounts` and `GET /api/accounts` need the `X-User-Id` header. A masked number looks like `****1001`. A full number is rejected.

## Add a slice

```bash
dotnet new install templates/finance-slice
dotnet new finance-slice --module Ledger --name CloseAccount --kind command
```

The generated test fails until the slice is implemented. Kinds are `command`, `query` and `event`.

## Where reality differs from the architecture

`ARCHITECTURE.md` section 0.4. The short version: the first slice is accounts, not statement import; tests use SQLite; five module projects exist and only Ledger has a slice; the Functions file-upload spike (ADR-0012) has not been run.
