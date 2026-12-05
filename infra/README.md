# Deployment

Nothing in this folder is deployed. Phase 0 does not provision Azure.

Azure SQL is the target database (ADR-0007). The schema script is `src/Modules/Ledger/FinanceApp.Ledger.Adapters/Persistence/Migrations/001_ledger.sql`. Apply it to an empty database when a host exists. Use Azure AD authentication. Do not put a password or a server name in the repo.

Local tests and the stub API use SQLite (`Data Source=finance-ledger.db` or an in-memory connection). SQLite has no schemas, so the EF model drops the `ledger` schema name for that provider.

Google sign-in is not configured. `Auth` is not read yet. The API is in stub mode and trusts `X-User-Id`. Do not deploy that mode.

ADR-0012 (catch-all Functions route and file upload) has not been spiked.
