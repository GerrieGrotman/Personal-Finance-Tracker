# Deployment

`main.bicep` is the free-tier estate. `docs/DEPLOY.md` is the click-by-click guide. Nothing here is applied until you run that guide. No password, client id, or server name belongs in this folder.

`parameters.example.json` has empty placeholders. Copy it outside the repo before you fill it in.

The template creates:

- Static Web Apps Free for `Host.Web`
- a separate Linux Functions Consumption app for `Host.Api`, with a system-assigned managed identity
- a storage account the function reaches with that identity
- one Azure SQL serverless database on the free offer (`useFreeLimit`, `freeLimitExhaustionBehavior` = `AutoPause`)
- Application Insights only when `deployInsights` is true

Static Web Apps Free cannot link a bring-your-own Functions app. The browser calls the function host directly. ADR-0016 records that choice.

`sql/` holds idempotent scripts for Ledger, Categorisation, Identity, Documents, and Reporting, including both outboxes. `tools/ApplySql` applies them with `Authentication=Active Directory Default` and refuses a connection string that contains `Password=`. It retries a paused serverless database and records applied scripts in `dbo.SchemaVersions`. Schema creation is its own batch so SQL Server can compile the tables afterwards. The deploy workflow applies these scripts when a file under `infra/sql` changed, or when the workflow is started by hand.

Production auth is Google ID tokens (`Auth:Mode=Google` and `Auth:Google:ClientId`). The stub `X-User-Id` path exists only in Development and Host.Local. The API refuses to start in Production if the stub is on or the client id is missing. The static site region defaults to `eastus2` because new subscriptions are often refused in `westeurope`. The identity schema is bracketed because `IDENTITY` is a reserved word.

The deploy workflow uploads the API zip to the private `deployments` container and sets `WEBSITE_RUN_FROM_PACKAGE`. Linux Consumption retires on 30 September 2028.

Local tests and Host.Local use SQLite. SQLite has no schemas, so the EF model drops the schema name for that provider.
