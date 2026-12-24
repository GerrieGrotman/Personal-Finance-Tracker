# Identity

## Purpose

Owns Google sign-in, the allow-list, rights and category grants. It builds `AccessScope` from those grants plus Ledger account access. It does not own accounts.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `IHouseholdOwner` | query port | MCP adapter, to run tools as the household owner |

`IAccessScopeProvider` is consumed by every scoped query.

## Invariants

No invariants are implemented in this shell. When sign-in exists, an address that is not on the allow-list is refused. The app Owner flag must not widen account access.

## Events in

None yet.

## Events out

None yet. Later: `UserChangedEvent`.

## Slices

AddAllowListEntry, GrantCategory, SignIn, and DrainOutbox. DrainOutbox is `POST /system/outbox/drain` and accepts only the stored Owner role. The allow-list key is an opaque subject, not an address. `GoogleIdTokenValidator` checks a Google ID token when `Auth:Google:ClientId` is set. Production refuses to start if that id is missing or if `Auth:Mode` is Stub. `Auth:BootstrapOwner=true` admits one Owner while the allow-list is empty. The stub `X-User-Id` header works only in Development. Account sharing itself is Ledger `ShareAccount`. Every request, including the stub `X-User-Id` path, loads account shares and category grants through `ComposedAccessScopeProvider`. `SeesAllCategories` is set only when the stored role is Owner. The app-owner header does not add accounts or categories.
