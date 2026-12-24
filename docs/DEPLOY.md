# Deploy to the Azure free tier

This is the click-by-click path. Nothing in git is a password, a client id, or a server name. The names you create stay in Azure and in GitHub variables.

Expected cost while you stay inside the choices below: **nothing**, apart from a possible small storage charge after a free-account year. What starts charging is listed at the end.

The site and the API are two host names. Static Web Apps Free cannot link a separate Functions app (that link needs the Standard plan). See ADR-0016.

## 1. Create the Azure account

1. Open [https://azure.microsoft.com/free](https://azure.microsoft.com/free) and sign in with the Microsoft account you want to own this app.
2. If Azure asks for a card, that is Microsoft's check. The resources in this guide use the free offers. Do not turn on anything the guide does not name.
3. Install the Azure CLI from [https://learn.microsoft.com/cli/azure/install-azure-cli](https://learn.microsoft.com/cli/azure/install-azure-cli). On Windows, the command is `winget install Microsoft.AzureCLI`. Close and reopen the terminal after it finishes.

## 2. Sign in and note three ids

In a terminal:

```bash
az login
az account show --query "{subscription:id, tenant:tenantId, name:user.name}" -o json
az ad signed-in-user show --query id -o tsv
```

Write down, somewhere that is not this git repo:

- subscription id
- tenant id
- the signed-in user object id (the last command)
- the sign-in name Azure printed as `name` (you will paste it as the SQL admin login)

If `az ad signed-in-user show` fails, open the Azure portal, search **Microsoft Entra ID**, open **Users**, open your user, and copy **Object ID**.

## 3. Create the resource group

Pick a region for the resource group, Functions, and SQL. `westeurope` is fine for those. Do **not** put the static site in `westeurope`: new subscriptions are often refused when they create a Static Web App there. Use `eastus2` for the site (`centralus` and `eastasia` are the other usual Free regions). The resource group name is yours; `hhledger-rg` is a fine example. Do not commit it.

```bash
az group create --name hhledger-rg --location westeurope
```

You need permission to assign roles in that group (Owner or User Access Administrator). A brand-new subscription gives you that.

## 4. Deploy the Bicep

From the repo root, copy the example parameters to a file **outside the repo** so it cannot be committed. Replace the two SQL values with what you wrote down in step 2. Leave the Google client id empty for this first deploy. You do not know the site address yet.

```bash
cp infra/parameters.example.json "$HOME/hhledger.parameters.json"
```

Edit `$HOME/hhledger.parameters.json`:

- `sqlAdminLogin`: the sign-in name from step 2
- `sqlAdminObjectId`: the object id from step 2
- `location`: the resource group region from step 3, such as `westeurope`
- `swaLocation`: `eastus2`. Leave this even when the resource group is in `westeurope`
- `googleClientId`: leave `""`

Then:

```bash
az deployment group create \
  --resource-group hhledger-rg \
  --template-file infra/main.bicep \
  --parameters @"$HOME/hhledger.parameters.json" \
  --query properties.outputs -o json
```

Save the outputs. You will need:

- `functionAppName` (example shape `hhledger-api-` plus six characters)
- `functionHostName`
- `staticWebAppName`
- `staticWebAppHostName` (the site address, no `https://`)
- `sqlServerName`
- `sqlServerHost`
- `sqlDatabaseName`

The template creates:

- a Static Web Apps **Free** site for the Blazor app
- a Linux Functions **Consumption** app for the API, with a system-assigned managed identity
- a storage account the function uses through that identity (no account key in git)
- one Azure SQL serverless database on the free offer (`useFreeLimit`, and `AutoPause` when the free amount is used up)
- no Application Insights

One free SQL database is allowed per subscription. If the command says the free limit is already in use, delete the other free database or pick a subscription that does not have one. Do not change `freeLimitExhaustionBehavior` to `BillOverUsage`.

## 5. Create the Google sign-in client

1. Open [https://console.cloud.google.com/apis/credentials](https://console.cloud.google.com/apis/credentials) with the Google account that should own the app.
2. Create a project if you do not already have one. The name is not used by this repo.
3. **Create credentials** → **OAuth client ID**. If Google asks you to configure the consent screen first, choose **External**, fill the app name, and add your own Google account as a test user. You do not need a client secret.
4. Application type: **Web application**.
5. **Authorised JavaScript origins**, one per line:

   - `https://<staticWebAppHostName>` (the output from step 4, with `https://`)
   - `http://localhost:5174`
   - `http://127.0.0.1:5174`

6. Leave authorised redirect URIs empty. This app uses the Google Identity Services button, which posts an ID token to the page. It does not use a server redirect.
7. Copy the **client ID**. It looks like a long string ending in `.apps.googleusercontent.com`. Do not commit it. There is no client secret to copy.

Tell the API that id. Replace the names with your outputs:

```bash
az functionapp config appsettings set \
  --resource-group hhledger-rg \
  --name <functionAppName> \
  --settings Auth__Google__ClientId="<the client id>"
```

To let Grok Bot call the ledger, set `Mcp__ApiToken` on the Function App. Optional: `Mcp__OwnerSubject`. Do not commit the token. The connector URL is `https://<functionAppName>.azurewebsites.net/api/mcp`. See `docs/MCP.md`.

To keep original statement files in Drive, add these Function App settings. Do not commit the token.

```bash
az functionapp config appsettings set \
  --resource-group hhledger-rg \
  --name <functionAppName> \
  --settings Documents__FileStore=Drive Drive__FolderId="<the Drive folder id>" Drive__AccessToken="<a drive.file token>"
```

The API is set to Production and `Auth__Mode=Google`. It will not start until this setting exists. The stub user id cannot be turned on there.

## 6. Let GitHub deploy without a password

Still signed in with `az`:

```bash
az ad app create --display-name hhledger-github --query appId -o tsv
```

Write down that app id. Then, with the app id and your tenant id:

```bash
az ad sp create --id <app-id>
az ad app federated-credential create --id <app-id> --parameters '{
  "name": "github-main",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:<owner>@<ownerId>/<repo>@<repoId>:ref:refs/heads/main",
  "audiences": ["api://AzureADTokenExchange"]
}'
```

GitHub's OIDC subject has two forms. Azure rejects the short one with `AADSTS700213` when the token uses the long one. Add a credential for the long form. You can leave a short-form credential in place as well; they do not replace each other.

- Short form, which older tokens use: `repo:<owner>/<repo>:ref:refs/heads/main`
- Long form, which current tokens use: `repo:<owner>@<ownerId>/<repo>@<repoId>:ref:refs/heads/main`

`<owner>` and `<repo>` are the GitHub names. `<ownerId>` and `<repoId>` are numbers. Do not commit those numbers, and do not put them in this file.

The exact subject is printed in the failed `azure/login` log, inside the `AADSTS700213` message. Copy that subject into the credential. You can also build it from the GitHub API: open `https://api.github.com/repos/<owner>/<repo>` and read `id` (the repository) and `owner.id` (the owner). The workflow only deploys from `main`, so the subject ends with `:ref:refs/heads/main`.

Give that app permission to deploy into the resource group only. Contributor on the group is enough for the workflow to list the SQL server and to create and delete the temporary firewall rule used while it applies the schema:

```bash
az role assignment create \
  --assignee <app-id> \
  --role Contributor \
  --scope /subscriptions/<subscription-id>/resourceGroups/hhledger-rg
```

In GitHub, open the repository **Settings → Secrets and variables → Actions → Variables**. Add these **variables** (not secrets). The workflow reads variables. A password is not one of them. The static site token is fetched during the job.

| Name | Value |
|---|---|
| `AZURE_CLIENT_ID` | the app id from this step |
| `AZURE_TENANT_ID` | tenant id from step 2 |
| `AZURE_SUBSCRIPTION_ID` | subscription id from step 2 |
| `AZURE_RESOURCE_GROUP` | `hhledger-rg` (or the name you chose) |
| `AZURE_FUNCTIONAPP_NAME` | `functionAppName` from step 4 |
| `AZURE_STATIC_WEB_APP` | `staticWebAppName` from step 4 |
| `GOOGLE_CLIENT_ID` | the client id from step 5 |

Until those variables are all set, `.github/workflows/deploy.yml` runs the build and tests and skips the Azure deploy, so `main` stays green. `.github/workflows/ci.yml` is unchanged.

Push a commit to `main`, or on GitHub open **Actions → deploy → Run workflow**. The job writes the function URL and the Google client id into the web app's `appsettings.json` at build time (that file in git stays empty), deploys the static site, and publishes the API as a zip in the private `deployments` blob container. It then sets `WEBSITE_RUN_FROM_PACKAGE` to that blob URL. The function's managed identity reads the zip. A `config-zip` deploy is not used: on Linux Consumption it fails when the storage connection is a managed identity rather than an account key. SQL migrations run only when a file under `infra/sql` changed in that push, or when the workflow is started by hand. A UI-only or API-only deploy skips the temporary firewall rule and does not wake the serverless database.

The GitHub sign-in used by that workflow must be allowed to list the SQL server in the resource group, create and delete a firewall rule, and apply schema. On the database, grant that principal `db_ddladmin`, `db_datareader` and `db_datawriter`. The server and database names are discovered at deploy time and are not stored in git.

Linux Consumption retires on 30 September 2028. Until then it is the free plan this template uses. After that date the function app has to move, most likely to Flex Consumption, which is a different plan and may cost more than this free grant.

## 7. Open the database to your PC

Azure SQL only accepts the function app so far. Add your current public IP. Search "what is my ip" or run the command below, then:

```bash
az sql server firewall-rule create \
  --resource-group hhledger-rg \
  --server <sqlServerName> \
  --name MyPc \
  --start-ip-address <your-ip> \
  --end-ip-address <your-ip>
```

Delete that rule when you are done applying the schema if you do not want your PC to keep reaching the server. The function app uses the built-in "Allow Azure services" rule, which is `0.0.0.0`.

## 8. Let the function read and write the database

Open a SQL window as the Entra admin. Azure portal → the SQL database → **Query editor**, and sign in with the same account as step 2. There is no SQL password.

Run this once. The name in brackets is the function app name, which is also the managed identity name:

```sql
CREATE USER [<functionAppName>] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [<functionAppName>];
ALTER ROLE db_datawriter ADD MEMBER [<functionAppName>];
```

If `CREATE USER` says the principal was not found, wait a minute and run it again. The identity has to show up in Entra first.

## 9. Apply the schema

From the repo root, with the Azure CLI still signed in (`az login`):

```bash
export SQL_CONNECTION="Server=tcp:<sqlServerHost>,1433;Database=<sqlDatabaseName>;Encrypt=True;"
dotnet run --project tools/ApplySql -- --auth devicecode
```

`--auth devicecode` prints a code and a web address. Sign in with the same account that administers SQL. Use it when `Active Directory Default` would pick a different account already cached on the machine. `--auth interactive` opens a browser instead. `--auth default` is the managed-identity and Azure CLI sign-in, which is what the function app uses. A connection string that already contains `Authentication=` is rewritten to the mode you named.

The runner applies `infra/sql` in order and records them in `dbo.SchemaVersions`. Run it again and it skips scripts it already applied. A connection string that contains `Password=` is refused. A paused serverless database is retried, with a 60 second connect timeout. GitHub Actions `deploy.yml` applies the same scripts when `infra/sql` changed, or when the workflow is run by hand: it finds the SQL server and database in the resource group, opens a temporary firewall rule for the runner, signs in with `--auth default`, and deletes the firewall rule afterwards.

That creates `ledger`, `categorisation`, `identity`, empty `documents` and `reporting` schemas, and both outboxes. Documents has no tables; file bytes go to Drive.

## 10. Admit yourself, once

The allow-list starts empty, so a normal sign-in is refused. Turn on the one-time switch:

```bash
az functionapp config appsettings set \
  --resource-group hhledger-rg \
  --name <functionAppName> \
  --settings Auth__BootstrapOwner=true
```

Wait until the function restarts (the portal shows the app as running). Open `https://<staticWebAppHostName>`, choose **Sign in with Google**, and use the Google account that should be the owner. The first successful sign-in, and only that one, is stored as Owner. The subject stored is Google's opaque id, not an email address.

Turn the switch off straight away:

```bash
az functionapp config appsettings delete \
  --resource-group hhledger-rg \
  --name <functionAppName> \
  --setting-names Auth__BootstrapOwner
```

Later people are added from the app by the owner (allow-list), not by this switch. If the switch is left on and the allow-list is empty, the next Google account to sign in becomes the owner.

## 11. Check that it works

1. Open `https://<staticWebAppHostName>`.
2. The page shows the Google button, not the sample role buttons. Those buttons exist only when you run Host.Local in Development.
3. Sign in. The first call after a quiet period can take half a minute: the function cold-starts and the SQL database wakes from pause.
4. Add an account. Reload and confirm it is still there (it is in Azure SQL, not in the browser).
5. In another browser profile, a Google account that is not on the allow-list is refused.

Local development is still `docs/RUNNING.md`. It does not use this database.

## What stays free, and what starts charging

Stays at zero if you leave the template as it is:

- Static Web Apps Free.
- Functions Consumption, inside the monthly free grant (1 million executions and 400,000 GB-seconds). A household app does not get near that.
- The one Azure SQL free database: 100,000 vCore-seconds and 32 GB each month. When that grant is used, the database pauses (`AutoPause`) instead of billing.
- Application Insights is not created. Its free daily cap is easy to pass, so it stays off.

What starts charging:

- A second Azure SQL database, or setting the free database to bill after the grant (`BillOverUsage`).
- Static Web Apps Standard, or linking the function app to the static site (that link is a Standard feature).
- A Functions Premium or dedicated plan, or leaving a function on a plan that is not Consumption.
- Application Insights if you set `deployInsights` to true and ingestion goes past the free amount.
- Bandwidth past the monthly free amount. A household app will not do that.
- The storage account after a free-account year. It holds the function host files and is small, but it is the line most likely to show a few cents. Check **Cost Management → Cost analysis** once a month.

Do not put the parameters file, the client id, the SQL host, or a connection string into git.
