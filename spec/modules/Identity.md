# Identity

Owns Google sign-in, the allow-list, rights and category grants. It builds `AccessScope` by reading its own grants and calling Ledger `IAccountAccessQueries`. It does not own accounts.

`AddAllowListEntry`, `GrantCategory` and `SignIn` are in place. The allow-list key is an opaque subject, not an address. `GoogleIdTokenValidator` calls Google's ID-token check when `Auth:Google:ClientId` is set and rejects a malformed token before that call. No client secret is in the repo. Stub mode still accepts `X-User-Id` for local use. Account sharing is Ledger `ShareAccount`. The stub scope provider does not yet load those shares or category grants into `AccessScope` on each request.

The allow-list is invited addresses only. Addresses are data, not spec. A signed-in account that is not on the list is refused, once sign-in is real.

See `../permissions.md`.
