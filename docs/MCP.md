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

Reads: `list_accounts`, `list_cards`, `list_statements`, `list_transactions`, `list_triage`, `get_net_balance`, `get_monthly_summary`, `list_accounting_accounts`, `get_cgt_proof`.

Writes: `add_account`, `add_card`, `allocate_transaction`, `create_accounting_account`.

Each tool runs as the household owner, with the same account and category scope as the web app.
