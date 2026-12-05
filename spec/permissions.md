# Permissions

Decided 2026-12-05. Enforced in the query layer (R-60, R-61, R-61a, ADR-0011, ADR-0014).

## Category scope

Each user has rights: upload, view, edit category. View and edit category apply only to the categories they are granted.

Income, Tax, Employee RA and Transfers are hidden unless the Owner grants them.

A user still sees their own uncategorised uploads, so a photo they just took does not disappear. Once it is filed under a category they cannot view, it is hidden.

## Account scope

An account is private to its owner or owners. Joint accounts are visible to every owner, at transaction level.

An owner may share an account with another user in one of two ways:

- **Totals only.** Amounts count in totals and in net balance. Transaction lists and cell drill-down do not include those rows.
- **Full transactions.** The other user sees the transactions as well.

Household net balance and combined reports include only what the viewer owns, jointly owns, or has been shared.

The app Owner does **not** see unshared accounts of other users. The Owner flag does not widen account access. This closed the earlier open question.

## Example grants

These are roles, not named people. The Owner can change the grants.

| Role | Categories | Accounts | Rights |
|---|---|---|---|
| Owner | All | Own, joint, and accounts shared with them. Not other users' unshared accounts | Upload, view, edit category, manage users, approve rules, manage own accounts |
| Partner | Household spending the Owner grants. Income, Tax, Employee RA and Transfers stay hidden unless granted | Own accounts, joint accounts, and anything shared | Upload, view, edit category on granted categories. Add and track own accounts |
| Family member | Groceries only, including grocery rows they did not upload | Own accounts only, unless something is shared | Upload, view, edit category on Groceries |

## What must be scoped

The documents list, Excel exports, totals, spending by card, interest paid, net balance, and transaction lists. A leak test seeds a private account, a partner-only account, a joint account, and a totals-only share, and asserts the partner's view.

Every request, including the stub user id, loads category grants and account shares before the query runs. A categorised row is hidden unless that category was granted, or the stored role is Owner. The request's app-owner flag does not add accounts or categories. Uncategorised rows on an account the user may see stay visible.
