# Running

No secrets belong in the repo. Sample users are `owner-subject`, `partner-subject`, and `family-subject`.

## Local

1. Start the API:

   `dotnet run --project src/Hosts/FinanceApp.Host.Local --urls http://127.0.0.1:5080`

   SQLite files are under `/tmp` (`finance-ui-ledger.db`, `finance-ui-categorisation.db`, `finance-ui-identity.db`). `Identity:SeedSampleUsers` creates the three sample users. The stored Owner role is the user id `11111111-1111-1111-1111-111111111111`.

2. Start the web app:

   `dotnet run --project src/Hosts/FinanceApp.Host.Web --urls http://127.0.0.1:5174`

   In Development, `wwwroot/appsettings.Development.json` sends the browser to `http://127.0.0.1:5080/api/`.

3. In Development the role buttons sign in as owner, partner, or family member through `X-User-Id`. The app-owner header does not reveal unshared accounts. A Production host does not have those buttons and refuses the stub.

## Desktop worker

| Variable | Meaning |
|---|---|
| `DESKTOP_DB` | SQLite job queue. Default `Data Source=desktop-jobs.db`. |
| `DESKTOP_PYTHON` | Path to the external parser/OCR script. It is not in this repo. |
| `DESKTOP_API` | API base URL. Default `http://127.0.0.1:5080/api/`. The API must be in Google mode. The stub `X-User-Id` path is not used. |
| `DESKTOP_ID_TOKEN` | A Google ID token. When this is set, the worker sends it as `Authorization: Bearer` and does not open a browser. |
| `DESKTOP_GOOGLE_CLIENT_ID` | Same client id the API trusts. Used when `DESKTOP_ID_TOKEN` is empty. The worker opens a browser on `http://127.0.0.1:8745/` and sends the ID token it receives. |
| `DESKTOP_GOOGLE_CLIENT_SECRET` | Optional. Not stored in the repo. A web OAuth client needs it for the loopback exchange. A Desktop client usually does not. |

`dotnet run --project src/Hosts/FinanceApp.Host.Desktop` uses `ConsoleTray`, pumps the queue once, and calls `POST /system/outbox/drain`. Drain still requires the stored Owner role, which now comes from the Google subject on the allow-list.

On Windows, `dotnet run --project src/Hosts/FinanceApp.Host.Desktop.Windows` is the notify-icon process. That project targets `net8.0-windows` only on Windows. On Linux it builds as a library so CI still passes.

## Go live (owner)

The click-by-click Azure steps are `docs/DEPLOY.md`. Short version, in order:

1. Sign in to Azure and create a resource group.
2. Deploy `infra/main.bicep` with parameters that stay outside the repo.
3. Create a Google OAuth client. Authorised JavaScript origins are the Static Web Apps URL, `http://localhost:5174`, and `http://127.0.0.1:5174`. There is no client secret.
4. Put the client id on the function app (`Auth__Google__ClientId`). Production refuses to start without it, and it refuses the stub.
5. Create the GitHub OIDC app registration and the repository variables listed in `docs/DEPLOY.md`. No stored Azure password.
6. Open the SQL firewall for your PC, grant the function's managed identity `db_datareader` and `db_datawriter`, and run `tools/ApplySql`.
7. Turn on `Auth__BootstrapOwner` for the first Google sign-in, then delete that setting.

Grok Bot can call `POST /api/mcp` with `Authorization: Bearer` and `Mcp__ApiToken`. See `docs/MCP.md`. If the token is unset, the endpoint fails closed.

Statement originals use the same Drive folder as other documents. On the Function App set `Documents__FileStore=Drive`, `Drive__FolderId` to the app folder, and `Drive__AccessToken` to a token with scope `drive.file`. Do not commit the token. Local runs use `Documents:FileStore=Local` and `Documents:LocalPath`. If Drive is selected and those settings are missing, import and download fail with a configuration message and the file is not dropped. The desktop worker attaches the original statement file to `POST /statements`. The Import and Accounts screens download a stored file.
