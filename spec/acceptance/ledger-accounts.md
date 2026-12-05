# Acceptance: accounts

These are the phase 0 examples. The slice tests are the executable copy.

## Add an account

Given a signed-in owner
When they add an account named "Owner cheque", institution "Example Bank", type cheque, masked number `****1001`, opening balance 2000.00 on 2026-03-01
Then the account is stored with that display name and that owner
And an `AccountChangedEvent` is enqueued in the same save.

## Reject a full number

Given a signed-in owner
When they submit a number with more than four digits and no mask
Then the command fails with `Ledger.Account.NumberNotMasked`
And nothing is stored.

## List is private

Given the owner has "Owner cheque" and the partner has "Partner savings"
When the partner lists accounts
Then the list contains "Partner savings" only.

Given the same data and the caller is the app Owner, who does not own "Partner savings" and has not been granted it
When they list accounts
Then "Partner savings" is absent.

Given the owner has shared "Owner cheque" with the partner as totals only
When the partner lists accounts
Then "Owner cheque" is included
And a later transaction drill-down on that share stays empty (no transaction slice yet; the grant is the rule the drill-down will use).
