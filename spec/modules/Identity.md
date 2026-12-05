# Identity

Owns Google sign-in, the allow-list, rights and category grants. It builds `AccessScope` by reading its own grants and calling Ledger `IAccountAccessQueries`. It does not own accounts.

Phase 0 is a shell. The API stub reads `X-User-Id` and does not validate a Google token. `Auth:Mode` must stay `Stub` until the real validator is configured outside the repo. No client secret belongs in source.

The allow-list is invited addresses only. Addresses are data, not spec. A signed-in account that is not on the list is refused, once sign-in is real.

See `../permissions.md`.
