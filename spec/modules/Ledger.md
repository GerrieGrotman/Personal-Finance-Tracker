# Ledger

Owns accounts, and later transactions, statement import and cards. Does not own categories, documents or reports.

## Public contracts

| Contract | Kind | Used by |
|---|---|---|
| `AccountChangedEvent` | integration event | Later: Categorisation, Reporting, Identity's account-access cache |
| `AddAccountRequest`, `AddAccountResponse`, `AccountListItemDto` | HTTP DTOs | Host.Web through `FinanceApp.ApiClient` |

`ILedgerQueries` and `IAccountAccessQueries` are specified for phase 1. They are not in the phase 0 assembly.

## Invariants

1. An account has a non-blank display name of at most 80 characters. `Account.Open`, `Opening_an_account_requires_a_display_name`.
2. The stored number is masked: at most four digits, or a value that contains `*`. `Account.Open`, `Opening_an_account_rejects_an_unmasked_number`.
3. An account has an owner. `Account.Open`, `Opening_an_account_requires_an_owner`.
4. Listing accounts applies account scope. The app Owner does not see an unshared account they do not own. `ListAccountsQueryHandler`, `The_app_owner_does_not_see_an_unshared_account`.

## Slices in phase 0

| Slice | Kind | Right | Behaviour |
|---|---|---|---|
| `AddAccount` | command | ManageAccounts | Opens an `Account`, saves it, enqueues `AccountChangedEvent` |
| `ListAccounts` | query | View | Projects display name, institution, type, masked number, opening balance and owner. Filters by an optional display-name fragment. Scoped |

## Events out

`AccountChangedEvent` when an account is opened. Payload: event id, occurred time, correlation id, account id, owner id, display name. No full number and no balance, so a log of the payload is not a statement.

## Events in

None yet.
