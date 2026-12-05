# Identity

## Purpose

Owns Google sign-in, the allow-list, rights and category grants. It builds `AccessScope` from those grants plus Ledger account access. It does not own accounts.

## Public contracts

None in phase 0. Later: `IAccessScopeProvider` is consumed by every scoped query. The phase 0 stub lives in BuildingBlocks.Infrastructure.

## Invariants

No invariants are implemented in this shell. When sign-in exists, an address that is not on the allow-list is refused. The app Owner flag must not widen account access.

## Events in

None yet.

## Events out

None yet. Later: `UserChangedEvent`.

## Slices

No slices in phase 0. This module is a shell until phase 1 (ARCHITECTURE.md section 0.4).
