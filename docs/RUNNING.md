# Running

No secrets belong in the repo. Sample users are `owner-subject`, `partner-subject`, and `family-subject`.

## Local

1. Start the API:

   `dotnet run --project src/Hosts/FinanceApp.Host.Local --urls http://127.0.0.1:5080`

   SQLite files are under `/tmp` (`finance-ui-ledger.db`, `finance-ui-categorisation.db`, `finance-ui-identity.db`). `Identity:SeedSampleUsers` creates the three sample users. The stored Owner role is the user id `11111111-1111-1111-1111-111111111111`.

2. Start the web app:

   `dotnet run --project src/Hosts/FinanceApp.Host.Web --urls http://127.0.0.1:5174`

   In Development, `wwwroot/appsettings.Development.json` sends the browser to `http://127.0.0.1:5080/api/`.

3. The role buttons sign in as owner, partner, or family member through `X-User-Id`. The app-owner header does not reveal unshared accounts.

## Desktop worker

| Variable | Meaning |
|---|---|
| `DESKTOP_DB` | SQLite job queue. Default `Data Source=desktop-jobs.db`. |
| `DESKTOP_PYTHON` | Path to the external parser/OCR script. It is not in this repo. |
| `DESKTOP_API` | API base URL. Default `http://127.0.0.1:5080/api/`. |
| `DESKTOP_USER` | User id sent as `X-User-Id`. Drain requires the stored Owner role. |

`dotnet run --project src/Hosts/FinanceApp.Host.Desktop` uses `ConsoleTray`, pumps the queue once, and calls `POST /system/outbox/drain`.

On Windows, `dotnet run --project src/Hosts/FinanceApp.Host.Desktop.Windows` is the notify-icon process. That project targets `net8.0-windows` only on Windows. On Linux it builds as a library so CI still passes.

## Go live (owner)

These are not in the repo. The owner has to supply them.

- [ ] Google OAuth client id in `Auth:Google:ClientId`. No client secret is stored here. Until it is set, sign-in stays on the stub `X-User-Id` path.
- [ ] Azure Static Web Apps for `Host.Web`.
- [ ] Azure Functions for `Host.Api` (isolated worker). Do not send file bytes through Functions; originals go to Drive.
- [ ] Azure SQL free offer. Connection strings for Ledger, Categorisation, and Identity. No password in the repo; use Azure AD. A connection string that contains `Password=` is refused.
- [ ] Google Drive folder id in `Drive:FolderId`, `Documents:FileStore` set to `Drive`, and OAuth scope `drive.file`.
