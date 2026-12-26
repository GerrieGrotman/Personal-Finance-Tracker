# MCP connector

The API exposes a Streamable HTTP MCP endpoint at `POST /api/mcp`. Grok Bot can use it as a custom connector. The adapter calls the existing CQRS endpoints. It does not keep a second copy of the ledger rules.

## Settings

| Setting | Meaning |
|---|---|
| `Mcp:ApiToken` / `Mcp__ApiToken` | Shared bearer token. If it is empty, `/api/mcp` returns 503. |
| `Mcp:OwnerSubject` / `Mcp__OwnerSubject` | Optional allow-list subject. When empty, the adapter uses the stored Owner role. |

Send `Authorization: Bearer <token>`. The token is compared in constant time and is never logged. Do not commit a token.

Unsupported methods return 405. A JSON-RPC notification without an `id`, including `notifications/initialized`, returns 202 with an empty body.

## Tools

Reads: `list_accounts`, `list_cards`, `list_statements`, `list_transactions`, `list_triage`, `get_net_balance`, `get_monthly_summary`, `list_accounting_accounts`, `get_cgt_proof`. Every tool sets `annotations.readOnlyHint` to true or false. `annotations` is never null.

`get_cgt_proof` `taxYear` is the February ending year. `2026` is `2025-03-01` to `2026-02-28`. `2027` is `2026-03-01` to `2027-02-28`. The result has `taxYear`, `from`, `to`, `total`, `itemCount`, `items` (`date`, `supplier`, `amount`, `category`, `workNote`, `slips`) and `standaloneSlips`. Improvement costs are positive. A refund reduces the total. Each slip is `{ slipId, fileName, link, externalPath }`. Set `includeWorkbookBase64` to true to also receive the xlsx.

Writes: `add_account`, `add_card`, `allocate_transaction`, `create_accounting_account`, `import_statement`, `import_rules`, `import_slip_reference`.

`add_account.type` is cheque, credit card, savings, home loan, vehicle finance, investment or RA, or cash. `create_accounting_account.group` is Household, Farm running costs, Farm equipment, Farm property improvements, Home improvements, Income, Tax, Employee retirement, Transfers and savings, or Unallocated. `bucket` is farm, tax, employee-ra, capital-gain, or blank.

`import_statement` takes `accountId`, `transactions`, and optional `statementNumber`, `periodFrom`, `periodTo`, `openingBalance`, `closingBalance`, `source`, `fileBase64` or `existingFile`. `existingFile.sha256` is optional. Each transaction `amount` is signed ZAR: negative for an outflow or charge, positive for an inflow or credit. Optional row fields are `balance`, `cardLast4`, `accountingAccountId`, `categoryName`, `capitalGains`, `workNote` and `transferLinkId`. The result is `statementId`, `importedCount`, `skippedDuplicateCount`, `allocatedCount`, `currentBalance` and `gaps`.

`import_rules` takes `rules` of `{ pattern, accountingAccountId or categoryName, matchType?, matchMode?, priority? }`. `matchMode` is `contains`, `prefix`, `exact` or `regex`. The default is `contains`. The result is `{ importedCount, skippedCount }`.

`import_slip_reference` takes `slips` of `{ supplier, date?, amount?, bucket, cardLast4?, fileName?, link?, externalPath?, notes?, transactionId? }`. `amount` defaults to 0. An omitted date is stored as undated. `bucket` is `capital-gain`, `tax` or `other`. `notes` may be up to 2000 characters. `transactionId` is stored as the matched bank transaction. A repeat of the same link, path or file name updates `bucket` or `transactionId` when those changed, and otherwise skips. The result is `{ importedCount, skippedCount }`.

Each tool runs as the household owner, with the same account and category scope as the web app.
