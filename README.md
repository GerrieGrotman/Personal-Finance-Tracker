# Personal finance tracker

A small household ledger, built as a modular monolith so an agent can change one slice without loading the rest. The rules are in `AGENTS.md` and `ARCHITECTURE.md`. The product spec is in `spec/`.

Phase 0 started as a walking skeleton: add an account and list the accounts you are allowed to see. Production sign-in is a Google ID token. Local Development still trusts an `X-User-Id` header and a local SQLite file. Do not deploy that stub. Azure steps are in `docs/DEPLOY.md`. Local steps are in `docs/RUNNING.md`.

## Run the tests

```bash
dotnet build -warnaserror
dotnet test tests/FinanceApp.ArchitectureTests
dotnet test
dotnet run --project tools/SpecCheck
```

CI on `main` runs the same steps. Architecture tests fail the build when a dependency, a slice or an account query breaks the rules. The repo targets `net8.0`. `global.json` uses `rollForward: latestMajor`, so a machine with only the .NET 10 SDK can still build it. CI itself installs the .NET 8 SDK.

## Run the API and the web app

The API is an isolated Azure Functions app. Install [Azure Functions Core Tools](https://learn.microsoft.com/azure/azure-functions/functions-run-local) v4 and start Azurite (the Functions host wants a storage emulator). From the repo root:

```bash
cd src/Hosts/FinanceApp.Host.Api
func start
```

`func start` uses the Development stub on `http://localhost:7071/api`. In another terminal:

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

`ARCHITECTURE.md` sections 0.4 to 0.6. Local runs use SQLite and the stub. The Azure free-tier path is `infra/` and `docs/DEPLOY.md`.
