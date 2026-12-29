# AppointMe — Azure infrastructure & deployment

How to deploy your own copy of AppointMe to Azure. Everything is provisioned
by the Bicep templates in this folder and deployed continuously by GitHub
Actions (`.github/workflows/devtest.yml`): every push of a `v*` release tag
builds the container image and updates the Web App. Pushes to `main` only build
and test.

Follow the steps in order — each one uses outputs from the previous.

## What you get

A single `devtest` environment sized for demos and evaluation (the App
Service plan is free; SQL is the smallest paid tier):

| Module                          | Resource                                                    |
| ------------------------------- | ----------------------------------------------------------- |
| `modules/log-analytics.bicep`   | Log Analytics workspace (PerGB2018, 30-day retention, 0.5 GB/day ingestion cap) |
| `modules/app-insights.bicep`    | Workspace-linked Application Insights                       |
| `modules/key-vault.bicep`       | Key Vault (RBAC mode, standard tier, soft-delete on) + the key that encrypts the app's cookie keys |
| `modules/sql.bicep`             | Azure SQL Server without password sign-in + database (`Basic`) + audit log to Log Analytics |
| `modules/sql-firewall.bicep`    | SQL firewall rules for the app's outbound addresses, and nothing else |
| `modules/container-registry.bicep` | Azure Container Registry (Basic)                          |
| `modules/storage.bicep`         | Storage Account without account-key access + private blob container `data-protection-keys` for the app's cookie keys |
| `modules/app-service-plan.bicep` | Linux App Service Plan (F1, free)                          |
| `modules/app-service.bicep`     | Web App for Containers + system-assigned managed identity + Key Vault references for secrets; no password sign-in to Kudu or FTP |
| `modules/role-assignments.bicep` | What the App Service identity may do: pull images, read secrets, and read and encrypt the cookie keys |
| `modules/custom-domain.bicep` + `custom-domain-ssl-binding.bicep` | *(optional, B1+ plans only)* hostname binding + free App Service Managed Certificate — see [Custom domain](#optional-custom-domain) |

Deliberately **not** in the Bicep:

- **Microsoft Entra External ID tenant** and app registration — tenant creation is portal-only (step 2).
- **Key Vault secret values** — you seed them once after provisioning (step 3).
- **Keycloak** — local development only; `Authentication:Provider` selects `Keycloak` (local) or `EntraExternalId` (deployed).
  Never import `src/AppointMe.Aspire/appointme-realm.json` into a Keycloak that others can reach: its client secrets and
  the demo user's password are committed to the repository, and one of those clients can manage every user.
- **WAF, private endpoints, VNet integration, deployment slots** — see [the prod-hardening checklist](#prod-hardening-checklist).

**What to expect on the free (F1) plan:** the app unloads after ~20 minutes
idle and the next request cold-starts the container (30–90 s, EF migrations
included), and Azure enforces a daily CPU quota (HTTP 403 until midnight UTC
when exhausted). Fine for demos; move to B1+ when that hurts.

## Prerequisites

- An Azure subscription and the `az` CLI logged into it (`az login`).
- Your clone of this repo on GitHub, with permission to manage repo settings
  (`gh` CLI optional but handy).

## 1. Provision the infrastructure

```bash
# Resource group — pick your region
az group create --name rg-appointme-devtest --location westeurope

# Who administers the SQL server. There is no password: the admin signs in with Microsoft Entra.
export SQL_ADMIN_NAME=$(az ad signed-in-user show --query userPrincipalName -o tsv)
export SQL_ADMIN_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)
# Better for a team: a group. Set its name and object ID instead, and:
#   export SQL_ADMIN_TYPE=Group

# Optional: CUSTOM_HOSTNAME binds a custom domain via App Service Managed
# Certificate. Requires a B1+ plan; leave UNSET on the default F1 plan
# (see "Custom domain" below).

# Shows the changes and asks before applying them. Note the outputs; later steps use them
bash infra/deploy.sh rg-appointme-devtest
```

The Web App starts with a public hello-world placeholder image so it can run
before your first CI build; step 6 replaces it.

### Applying the Bicep again

After a change to the Bicep, run `infra/deploy.sh` again with the same variables
set. The app keeps the image it is running. Don't run it while a release is being
deployed: the script reads the image at the start, so it could put the previous
one back.

## 2. Set up Microsoft Entra External ID

1. Create an External ID tenant in the Azure portal: **Microsoft Entra ID → External ID → Create a new tenant**. Choose a subdomain `<tenant>.ciamlogin.com`.
2. In the new tenant, **App registrations → New registration**:
   - Name: e.g. `appointme-api-devtest`
   - Supported account types: **Accounts in any organizational directory and personal Microsoft accounts** (or restricted, per your policy).
   - Redirect URI (Web): `https://<your-app-service>.azurewebsites.net/signin-oidc` (the hostname is in step 1's outputs). If you'll add a [custom domain](#optional-custom-domain), also register `https://<your-public-host>/signin-oidc`.
3. **Authentication → Implicit grant and hybrid flows** — leave both off (authorization code flow is used).
4. **Certificates & secrets → New client secret** — create one and copy the value immediately (you'll store it in Key Vault in step 3).
5. **Expose an API → Add a scope** — define a scope like `access_as_user`. Note the App ID URI (e.g. `api://<client-id>`) — this is your `ApiAudience`.
6. **Token configuration → Add optional claim** — add `email` to the *ID* and to the *Access* token. The app refuses a user whose token has no email address. When you create a user by hand, fill in their **Email** too.
7. **API permissions → Add a permission → Microsoft Graph → Application permissions** — add these two, then **Grant admin consent**. Without them the app can't invite anyone, and nobody can sign up:
   - `User.Invite.All` sends the invitation.
   - `User.Read.All` finds out whether a refused address already has an account.
8. **User flows → New user flow** — create a Sign-up and sign-in flow and wire it to the app registration.

Put the non-secret identifiers into `src/AppointMe.Api/appsettings.Devtest.json`:

```bash
cp src/AppointMe.Api/appsettings.Devtest.example.json src/AppointMe.Api/appsettings.Devtest.json
```

| Value           | Where it comes from                                |
| --------------- | -------------------------------------------------- |
| `Authority`     | `https://<tenant>.ciamlogin.com/<tenantId>/v2.0`  |
| `ClientId`      | App registration → Application (client) ID         |
| `ApiAudience`   | Expose an API → Application ID URI                 |

The **client secret is never committed** — it lives only in Key Vault and reaches the app as the `Authentication__EntraExternalId__ClientSecret` setting via a Key Vault reference.

## 3. Seed Key Vault

### The app's database user

The app signs in to SQL with its managed identity, so there is no database password to store or leak. Its user can
change this one database and nothing else on the server.

Sign in to the `appointme` database as the admin from step 1, for example with **Query editor** in the Azure portal. The
firewall has to let your own address in for this; Query editor offers to add it. Then run:

```sql
CREATE USER [<app-service-name>] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [<app-service-name>];
ALTER ROLE db_datawriter ADD MEMBER [<app-service-name>];
ALTER ROLE db_ddladmin ADD MEMBER [<app-service-name>]; -- creates and migrates its own tables at startup
GRANT EXECUTE TO [<app-service-name>];                  -- runs Wolverine's stored procedures
GRANT VIEW DATABASE PERFORMANCE STATE TO [<app-service-name>]; -- lets Wolverine count its queued messages
```

Don't skip the two `GRANT`s. The app starts and works without them, but fails when Wolverine has to run one of its
procedures, and logs a `permission denied` error every few seconds.

Afterwards, delete the firewall rule for your own address.

### The secrets

The App Service reads secrets via Key Vault references. Populate these once:

| Secret name                    | Value                                                                                                     |
| ------------------------------ | -------------------------------------------------------------------------------------------------------- |
| `AppointMeSql`                 | SQL connection string: `Server=tcp:<server>.database.windows.net,1433;Initial Catalog=appointme;Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;` |
| `EntraExternalIdClientSecret`  | Client secret value from step 2.4                                                                         |

```bash
KV=$(az deployment group show -g rg-appointme-devtest -n main --query 'properties.outputs.keyVaultName.value' -o tsv)

az keyvault secret set --vault-name "$KV" --name AppointMeSql --value "..."
az keyvault secret set --vault-name "$KV" --name EntraExternalIdClientSecret --value "..."

# Restart so the Web App picks up the Key Vault references
az webapp restart --name <app-service-name> --resource-group rg-appointme-devtest
```

## 4. Create the CI deployer identity

GitHub Actions authenticates to Azure with OIDC federated credentials on a
user-assigned managed identity — no static credentials in the repo or CI.

```bash
az identity create \
  --name id-appointme-devtest-ci \
  --resource-group rg-appointme-devtest

PRINCIPAL_ID=$(az identity show -n id-appointme-devtest-ci -g rg-appointme-devtest --query principalId -o tsv)

# Build images in ACR. `az acr build` runs a server-side ACR Task, which needs
# control-plane access (read the registry + schedule the build run) — AcrPush is
# data-plane only and is NOT sufficient. Contributor scoped to the single registry
# covers it. (If you switch the pipeline to docker build + push, AcrPush is enough.)
az role assignment create --assignee $PRINCIPAL_ID --role Contributor --scope $(az acr show -n <acr-name> -g rg-appointme-devtest --query id -o tsv)

# Update the Web App's container settings
az role assignment create --assignee $PRINCIPAL_ID --role "Website Contributor" --scope $(az webapp show -n <web-app-name> -g rg-appointme-devtest --query id -o tsv)
```

Use the `<acr-name>` and `<web-app-name>` from step 1's outputs.

## 5. Wire up GitHub Actions

**Enable Actions** on your repo first (**Settings → Actions**) — fresh
organization repos may have it disabled, which leaves runs stuck in `queued`.

**Federated credential.** One is needed. Every Azure call happens in the
`deploy-devtest` job, which targets the `devtest` GitHub *environment*, so its
token carries an environment-scoped `sub` claim. That subject is the same for
every release tag, whereas a branch- or tag-scoped subject would need a new
credential per ref:

```bash
az identity federated-credential create \
  --identity-name id-appointme-devtest-ci \
  --resource-group rg-appointme-devtest \
  --name github-env-devtest \
  --issuer https://token.actions.githubusercontent.com \
  --subject "repo:<owner>/<repo>:environment:devtest" \
  --audiences api://AzureADTokenExchange
```

The `--audiences` value must match what `azure/login` requests
(`api://AzureADTokenExchange`, its default).

**Actions secrets** — under **Settings → Secrets and variables → Actions**
(or `gh secret set`):

| Secret                  | Value                                                        |
| ----------------------- | ------------------------------------------------------------ |
| `AZURE_CLIENT_ID`       | `clientId` of the identity (`az identity show -n id-appointme-devtest-ci -g rg-appointme-devtest --query clientId -o tsv`) |
| `AZURE_TENANT_ID`       | Azure tenant ID **of the tenant holding your subscription** (`az account show --query tenantId -o tsv`) |
| `AZURE_SUBSCRIPTION_ID` | Your subscription ID                                         |
| `AZURE_RESOURCE_GROUP`  | `rg-appointme-devtest`                                       |
| `ACR_NAME`              | ACR name from step 1's `containerRegistryName` output (no `.azurecr.io`) |
| `APP_SERVICE_NAME`      | Web App name from step 1's output (just the name, no URL)    |

The pipeline derives the ACR login server as `$ACR_NAME.azurecr.io`.

**Actions variables** — optional, same settings page:

| Variable         | Value                                                              |
| ---------------- | ------------------------------------------------------------------ |
| `APP_PUBLIC_URL` | Public URL shown on the deployments page (e.g. `https://app.example.com`). A *variable*, not a secret — GitHub refuses secret-derived environment URLs. |

The deploy job targets a GitHub environment named `devtest`. Pre-create it
under **Settings → Environments** and set **Deployment branches and tags** to
*Selected branches and tags* with the tag pattern `v*` and the branch `main`. That
rule is what stops any other ref (another branch, or a pull request editing the
workflow) from getting the environment's Azure credential. Optionally add required reviewers there to
approve each release before it deploys.

## 6. Tag to deploy

Push a release tag:

```bash
git tag v1.2.0
git push origin v1.2.0
```

The `devtest` workflow first builds and tests, then builds the container image
in ACR (tagged with the release version, which the app's footer shows, and the
commit's short SHA), points the Web App at it and restarts it. EF migrations run
on container startup before the API serves traffic. The run is green only once
the new version is running: its page names the version, and `/health` answers. If
that takes longer than 10 minutes, the run fails, and the Web App's log stream
says why.

To redeploy an existing release, run the workflow manually from the Actions tab
against that tag. To deploy `main` without cutting a release, run it manually
against `main`; the footer then shows `main-<short sha>`. A manual run against
any other branch only builds and tests.

Verify: the run is green.

## Moving an existing environment off the SQL password

Environments created before the SQL password was removed still have it, and let every Azure customer reach the server.
Bicep can't switch them by itself. Keep to this order, because turning off password sign-in cuts off anything that still uses the password.

1. Deploy a version of the app that has the `Microsoft.Data.SqlClient.Extensions.Azure` package.
2. Set the admin, with the variables from step 1 of this guide:

   ```bash
   az sql server ad-admin create --resource-group rg-appointme-devtest --server <sql-server-name> \
     --display-name "$SQL_ADMIN_NAME" --object-id "$SQL_ADMIN_OBJECT_ID"
   ```

   If you have subscriptions in several tenants, run `az account set --subscription <this-subscription>` first. The command
   takes the tenant from your default subscription, even with `--subscription`. With the wrong tenant, the server refuses
   the admin with "not currently configured to accept this token".

3. Create [the app's database user](#the-apps-database-user).
4. Put the new connection string in [the `AppointMeSql` secret](#the-secrets). App Service can keep the old value for up
   to 24 hours, so make it read the new one, and restart:

   ```bash
   APP_ID=$(az webapp show --resource-group rg-appointme-devtest --name <app-service-name> --query id -o tsv)
   az rest --method post --url "$APP_ID/config/configreferences/appsettings/refresh?api-version=2022-03-01"
   az webapp restart --ids "$APP_ID"
   ```

   Open `/health`, then check in the `appointme` database that the old login is no longer listed:

   ```sql
   SELECT login_name, COUNT(*) AS sessions FROM sys.dm_exec_sessions GROUP BY login_name;
   ```

5. Turn off password sign-in:

   ```bash
   az sql server ad-only-auth enable --resource-group rg-appointme-devtest --name <sql-server-name>
   ```

6. [Apply the Bicep again](#applying-the-bicep-again). It adds the app's addresses to the firewall and turns on the audit
   log.
7. Bicep doesn't delete the old firewall rule. Do it yourself, wait five minutes, and check `/health` again:

   ```bash
   az sql server firewall-rule delete --resource-group rg-appointme-devtest --server <sql-server-name> \
     --name AllowAllAzureServices
   ```

## Moving an existing environment off the storage account key

Environments with a `DataProtectionStorage` secret still use the key of the whole storage account to open the app's
cookie keys, and those aren't encrypted.

1. Deploy a version of the app that reads the `DataProtection` settings. Until the next step it keeps its cookie keys in
   the container, so every restart signs everyone out.
2. [Apply the Bicep again](#applying-the-bicep-again). If you are also moving off the SQL password, its step 6 is the
   same deployment. The app may need a few minutes until its new rights work. It starts with new cookie keys, so everyone
   has to sign in again once.
3. Delete the secret that nothing uses any more:

   ```bash
   az keyvault secret delete --vault-name "$KV" --name DataProtectionStorage
   ```

## SQL firewall and audit log

**Firewall.** Only the app's outbound addresses can reach the server. Other App Service customers can share them, so this
narrows access rather than closing it; a private endpoint closes it, and needs a B1+ plan. The addresses can change when
you move the app to another plan tier: [apply the Bicep again](#applying-the-bicep-again). Premium V4 reports no
addresses, so it needs the private endpoint.

**Audit log.** Sign-ins and changes to users, rights and tables go to Log Analytics, in the `AzureDiagnostics` table with
the category `SQLSecurityAuditEvents`. Queries are not logged, because they would carry customer data into the logs.

## Optional: custom domain

**On the default F1 plan** App Service hostname bindings are unavailable, so
the custom domain terminates at the edge instead. This template ships a
Cloudflare Worker for that (requires your DNS on Cloudflare — free plan is
enough):

- Edit `infra/cloudflare-worker/wrangler.jsonc` — set your public hostname in
  the route and your azurewebsites origin in `ORIGIN_HOST` — then
  `npx wrangler deploy`.
- The Worker forwards requests to the origin and carries the public hostname
  in an `X-Original-Host` header; the app maps it via
  `ForwardedHeadersOptions` (`src/AppointMe.Api/ForwardedHeaders`), keeping
  OIDC redirects and generated URLs on your domain. The app accepts only the
  host of `Frontend:BaseUrl`, so set that to your public URL in
  `appsettings.Devtest.json`.
- The Worker also adds Cloudflare Web Analytics to the app's content security
  policy, because Cloudflare can add its script to your pages.
- Register `https://<your-public-host>/signin-oidc` as a redirect URI
  (step 2.2) and set the `APP_PUBLIC_URL` variable (step 5).
- App Service sees the Worker as the client, so every visitor arrives with
  Cloudflare's address and they all share the per-IP rate limits (signup, demo
  login). Use B1 when that matters (see "Behind a proxy").

**On B1 or higher** skip the Worker: set `CUSTOM_HOSTNAME` when deploying the
Bicep (step 1) and `modules/custom-domain.bicep` binds the domain with a free
App Service Managed Certificate. DNS preconditions are documented in that
module's header.

## Behind a proxy

The app takes the client's IP and scheme from the last `X-Forwarded-For` and
`X-Forwarded-Proto` values, from any caller (`ForwardedHeadersOptions` in
`src/AppointMe.Api/ForwardedHeaders`). It takes the public host from
`X-Original-Host`, but only when it matches the host of `Frontend:BaseUrl`.
It expects:

- Exactly one proxy in front of the app that appends the client's address:
  App Service, an AWS load balancer, a Kubernetes ingress.
- Nothing reaching the app except through that proxy. App Service guarantees
  this: every request, whatever hostname it uses, passes through its front
  end.
- The proxy passing on only your own host names, as App Service does. If yours
  passes on any name, list your names in `AllowedHosts`, including the one its
  health check uses.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED` not set. It would add the middleware a
  second time, and the second read takes a value the client sent.

With more than one proxy, such as a CDN in front of App Service, the app sees
the CDN's address: adjust `ForwardedHeadersOptions` for your setup, and close
the origin to everything but the CDN. A proxy that reports the host in the
standard `X-Forwarded-Host` header needs `ForwardedHostHeaderName` removed.

## Messaging (Wolverine)

The deployed app runs `Wolverine:Transport=SqlDurable` (set in
`appsettings.Devtest.json`): durable local queues on top of the SQL outbox.
Messages survive restarts and no broker is required.

To use Azure Service Bus instead: set `Wolverine:Transport=AzureServiceBus`,
provision a Service Bus namespace, seed an `AppointMeMessaging` connection
string secret in Key Vault, and add a `ConnectionStrings__AppointMeMessaging`
Key Vault reference to `infra/modules/app-service.bicep`. Wolverine
auto-provisions queues on startup (`.AutoProvision()` in
`WolverineHostBuilderExtensions.cs`); the SQL outbox stays active as the
durability layer either way.

`/health` then checks the connection to Service Bus too. A lost connection makes it
answer `Degraded`, still with a 200, because App Service would otherwise replace the
instance, which doesn't bring the broker back. The log names the reason, as a warning
of the check `wolverine-transports`.

## Prod-hardening checklist

When promoting beyond a demo environment:

- [ ] App Service Plan → S1 or P1v3 for deployment slots and zone-redundancy
- [ ] Azure SQL → enable Microsoft Defender for SQL (it detects SQL injection), tune backup retention
- [ ] Run migrations as a separate identity, so that the app's own user doesn't need `db_ddladmin`
- [ ] Private endpoints for SQL, Storage, Key Vault, ACR (and Service Bus, if you use it)
- [ ] VNet integration for the App Service
- [ ] WAF (Azure Front Door or App Gateway) in front of the App Service; that's a second proxy, see [Behind a proxy](#behind-a-proxy)
- [ ] Customer-managed keys for Storage and Key Vault
- [ ] Custom domain + managed TLS
- [ ] Multi-region: Front Door + paired-region App Service + SQL geo-replication
- [ ] Set `publicNetworkAccess: 'Disabled'` on the SQL server once it has a private endpoint
- [ ] Replace the Hangfire dashboard email allow-list with a role/permission integration once roles are projected into JWT claims
- [ ] Set Key Vault `enablePurgeProtection: true`. It can't be turned off again, and a deleted vault then blocks its name until the retention period is over
