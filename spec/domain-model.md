# Domain model

Illustrative names only. `Owner cheque` and `****1001` are examples, not real accounts.

## Account (Ledger)

Required display name, shown everywhere. Institution, type (cheque, credit card, savings, home loan, vehicle finance, investment or RA, cash), masked number as a secondary label, currency ZAR, optional opening balance and date, one or more owners. Joint ownership is allowed. The account selects its statement parser. Cards belong to an account. A cheque account can be opened with no opening balance; imported statements then supply the balances.

Phase 0 stores one owner. Joint owners and the parser selection are later slices on the same aggregate.

Numbers: Add account and Add card accept the full number (or an older masked form). The full number is stored encrypted (AES-256-GCM, key in the `Numbers__EncryptionKey` app setting), a plain `Last4` column is kept for matching, and lists show only the mask `****` plus last four. The full number is returned only by an explicit reveal to the owner. See `docs/ACCOUNT-NUMBERS.md`.

## Statement and transaction (Ledger, phase 1)

A statement belongs to an account and is unique by account and statement number. Import is idempotent by file hash plus that key. Statements may arrive out of order. Each import stores that statement's closing snapshot and keeps the printed transaction balances. The current balance is the latest dated snapshot. The earliest known opening balance comes from the earliest imported statement. Missing statement numbers, such as 11–19, are reported as a gap and do not block the import.

A transaction has an account, a date, an optional time and time source, description, amount, balance, statement, category id, area, card, and status. The fingerprint is a hash of account, date, amount, description and balance. Time is omitted when the source has none. Bank statement rows that only have a date store a date and a blank time.

A transaction can be marked as a staff payment and can carry an overall work note. Allocations split the amount across accounting accounts. A line may store a percentage (0–100, two decimal places) and a work note. Percentages convert to ZAR cents that add up to the transaction total; a rounding cent goes to the largest share. Percentages over 100% are rejected. A split under 100% stores the remainder on Unallocated and stays in triage until every cent is on a real accounting account.

## Balance snapshot (Ledger, phase 1)

Account, date, amount, source (`statement` or `manual`). The latest snapshot is the as-of balance. If no snapshot exists, a manual opening balance is used. If neither exists, the balance is unknown. Manual entries are for accounts with no statements, such as cash or a loan that was added as an account. A monthly net-balance trend uses only a snapshot filed in that month and does not carry a balance across a missing month.

## Card (Ledger, phase 1)

Last four digits or a mask, a label, an active flag, and a required account. Ownership follows the account. Inactive cards stay in history and are not offered for new rows.

## Category, rule, area (Categorisation)

A category has a name, whether it is in the spending total, and a bucket such as tax, capital gains or farm. A rule is versioned and never edited in place. Sources: `rule`, `me`, `manual`, `learned`, `ai-suggested`. Only `rule` and `me` auto-apply. A `manual` value on a row is never overwritten by a later rule run.

## Document and match (Documents, phase 2)

A document has one or more pages (invoice, payment slip, other), an uploader, and a link status: linked, suggested, or not linked. Pages dedupe by file hash. Matching is deterministic and does not auto-link when two candidates tie.

## User (Identity, phase 1)

An allow-list entry with rights and category grants. Account access is not copied here. Identity asks Ledger, through `IAccountAccessQueries`, and builds `AccessScope`.
