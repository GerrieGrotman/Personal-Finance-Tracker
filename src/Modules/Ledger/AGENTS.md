# Ledger: rules for agents

- Read first: this folder's README.md, then `Ledger/AddAccount` or `Ledger/ListAccounts` in `spec/golden-examples.md`.
- Money is `Money` (ZAR, decimal). Do not store a `double`. Unknown time is null, never 00:00.
- Commands go through `Account` (or a later aggregate). Queries project rows and call `scope.ApplyTo` with an account column. Do not load the aggregate in a query.
- The app Owner does not see unshared accounts. Do not add an `IsAppOwner` bypass.
- Do not reference another module's Domain, Application or Adapters. Do not mention another module's schema in SQL.
- Related specs: `spec/modules/Ledger.md`, `spec/acceptance/ledger-accounts.md`.
