# AppointMe

A modular-monolith .NET 11 + React 19 multi-tenant SaaS foundation, generated
from a production-grade template.

> Generated from a `dotnet new` template. The `-n <Name>` you passed must be a valid
> dotted .NET identifier — e.g. `Contoso.Booking` — because it becomes C#
> namespaces, project names, and folder paths. A non-dotted name such as
> `my-booking-app` (a common choice for kebab-case slugs) produces a solution
> that does not compile — regenerate with a dotted name if that's what happened
> here.

## Run it

One-time, per machine: trust the ASP.NET Core HTTPS dev certificate. The API,
the frontend and Keycloak all serve HTTPS locally, and the AppHost refuses to
start until the certificate is trusted.

```bash
dotnet dev-certs https --trust
# still reported untrusted (e.g. a certificate left over from an older SDK)?
# dotnet dev-certs https --clean && dotnet dev-certs https --trust
```

Then start everything:

```bash
cd src/AppointMe.Aspire && dotnet run
```

Or open the solution in Visual Studio or Rider, set `AppointMe.Aspire` as the
startup project, and run it.

.NET Aspire starts SQL Server, Keycloak, Mailpit, the API and the frontend, and applies
database migrations. Demo data is seeded for each company you create. The frontend comes
up on https://localhost:5173.

### Demo user

The local Keycloak realm ships with a seeded demo account, which is also a
super admin:

| Email | Password |
|---|---|
| `demo@appointme.dev` | `AppointMe1` |

The values above are already renamed for this project. They follow your
`-n <Name>`: the email is `demo@<name, lowercased>.dev` and the password is
`<name without separators>1`. Sign in with them on the Keycloak login page, or
skip the form entirely with https://localhost:5173/api/v1/login/demo (Development
only, `Demo:Enabled` in `appsettings.Development.json`). While `Demo:Enabled` is off,
the account is no super admin.

Prefer to run the backing services yourself? First, one-time setup so HTTPS works
outside Aspire — trust the ASP.NET Core dev certificate and export it for Keycloak
and the frontend to read (`docker/export-dev-cert.sh` does both steps, or
run them yourself):

```bash
dotnet dev-certs https --trust
dotnet dev-certs https --format PEM --no-password -ep docker/certs/localhost.crt
```

Then `docker compose up` brings up SQL Server, Keycloak and Mailpit on the same
ports Aspire uses; run `dotnet run --project src/AppointMe.Api --launch-profile https`, and in
`src/AppointMe.Frontend`, `npm ci` followed by `npm run dev`.

### Reset local data

Keycloak imports the realm file only on its first start, so a later change to it
reaches you only after a reset. In the Aspire dashboard, open the actions of the SQL
Server resource and choose **Reset local data**. It deletes the database and all
Keycloak data, and starts both again as on the first run. With Docker Compose, stop the
API, run `docker compose down -v` and `docker compose up -d`, and start the API again.

### Find the GUID of an id

The API and the addresses of pages have ids with a prefix, such as
`cus_01h455vb4pex5vsknk084sn02q`. The database and the logs have the GUID. To convert one,
click ⇄ (**Convert an id**) in the row of the API in the Aspire dashboard. It also works the
other way: write the prefix in front of the GUID, `cus_01890a5d-ac96-774b-bcce-b302099a8057`.

### When a background message fails

When the handler of an event fails, the user sees nothing: the request that caused the
event has already succeeded. The API logs an error, `… was moved to the error queue`,
with the exception, and keeps the message in the table `wolverine.wolverine_dead_letters` for
10 days. Fix the cause, restart the API, and run the failed messages again:

```bash
dotnet run --no-build --project src/AppointMe.Api -- storage counts   # "Dead Letter" is the number of failed messages
dotnet run --no-build --project src/AppointMe.Api -- storage replay   # the running API handles them again
```

A message that fails again goes back to the table.

Recurring jobs run in Hangfire, which retries a failed job by itself.
https://localhost:7233/admin/jobs shows the exception and can run a job right away. The
demo user has access.

### Formatting

The C# code is formatted by [CSharpier](https://csharpier.com), and CI fails on
unformatted code. Your project's name changes the length of some lines, so format
everything once before your first commit:

```bash
dotnet tool restore
dotnet csharpier format .
```

After that, let the CSharpier plugin for Rider, Visual Studio or VS Code format on
save, or run the second command before committing.

The frontend is linted and formatted by [Vite+](https://viteplus.dev) (Oxlint +
Oxfmt), and CI fails on unformatted code (`npm run check`). Point your editor at
Oxc — the Oxc plugin from the JetBrains Marketplace, or VS Code's
`VoidZero.vite-plus-extension-pack` — instead of ESLint and Prettier, or run
`npm run format` before committing.

## What's inside

- **Modular monolith** — Identity, Organizations, CRM and Booking, each a bounded
  context with its own `DbContext` and schema, organized by vertical slice.
- **Auth** — OIDC with a hybrid scheme: JWT Bearer for the API, cookies for browser
  flows. Keycloak locally, Entra External ID for the Azure deployment.
- **Multi-tenancy** — company resolution via header/claim, EF Core query filters on
  everything read through a `DbContext`, and Dapper repositories that take the company
  as a required parameter (an architecture test enforces it).
- **CQRS + DDD** — EF Core aggregates and domain events for writes, Dapper for reads
  where hand-written SQL earns its place, Wolverine for async messaging over a durable
  SQL transport.
- **Permissions** — auto-discovered, role-based, with default grant policies.
- **Business dashboard** — KPIs, trends, staff load and a peak-hours heatmap.
- **Typed frontend** — TanStack Query hooks and TypeScript types generated from the
  backend OpenAPI spec via orval.
- **Deployment** — `infra/` holds Bicep IaC for Azure App Service, SQL, Key Vault,
  Container Registry and Application Insights, plus a Cloudflare Worker proxy.

`CLAUDE.md` documents the architecture, slice conventions and naming rules in depth.
`docs/identity-resolution.md` explains how the app separates identity from principal.

## Change these before deploying

The template renamed identifiers for you, but these carry placeholder values —
or, in one case, values that are actively wrong rather than merely unset:

- **`Directory.Build.props`** — `Company`, `Authors`, and `RepositoryUrl` are
  still BravoDev's. The rename only touches the upstream project's own brand
  tokens, and none of these three properties is made only of those
  (`RepositoryUrl` is the closest — its project-name segment did get renamed —
  but the host and org, `github.com/bravodev-hub`, did not). Left alone, every assembly you
  build embeds `Company=BravoDev`, `Authors=BravoDev`, and a `RepositoryUrl`
  pointing at BravoDev's GitHub org under your project's name. Unlike the
  other items in this list, this one is not a placeholder waiting to be
  filled in — it is incorrect metadata about who owns this code, and it ships
  in every build until you fix it.
- `src/AppointMe.Api/appsettings.Devtest.example.json` — copy to
  `appsettings.Devtest.json` and fill in your Entra tenant, client id, base URL,
  super-admin email and demo account. It is the deployment config; nothing works
  without it. (`appsettings.Devtest.json` itself is never shipped — it would leak
  real secrets — so the `.example.json` file is what you actually get.)
- `src/AppointMe.Api/appsettings.Development.json` — ships with the
  `Password1` / `AppointMe1` credential pair. These are already public
  in the upstream repo and only ever protect containers on your own machine —
  not new exposure — but every project generated from this template starts out
  with values that are easy to guess. Rotate them before you rely on this
  environment for anything beyond local development. The Keycloak client secrets
  were generated for this project, and the local realm file has the same ones.
  Both files are committed, so never import that realm into a Keycloak that
  others can reach.
- `infra/cloudflare-worker/wrangler.jsonc` — the `routes` pattern and `zone_name`
  point at a domain derived from your project name, which almost certainly is not
  yours. `ORIGIN_HOST` is a placeholder for your Web App's address.
- `.github/workflows/devtest.yml` — expects the Azure OIDC secrets listed in
  `infra/README.md` section 5. It fails until you set them, and does nothing
  harmful in the meantime.

`LICENSE` is *not* on this list on purpose: it still reads `Copyright (c) 2026
BravoDev`, and that is correct, not a leftover to delete. This project is a
derivative of BravoDev's MIT-licensed template, and the MIT license requires
every copy to retain the original copyright notice — removing it would violate
the license you're using. Add your own copyright line alongside it if you want
one; don't replace it.

## License

MIT — see `LICENSE`. Third-party notices are in `THIRD-PARTY-NOTICES.md`.
