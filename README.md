# AppointMe

A production-grade **modular-monolith .NET 11 SaaS foundation** for advanced .NET teams, solo founders, and agencies who want a real base.

AppointMe is a modular monolith (.NET 11 + React 19) with the hard parts already solved: multi-tenancy, authentication, authorization, CQRS, domain events, durable messaging, and a typed frontend wired to the backend contract. Clone it, press F5, and you have a running multi-tenant app — then build your product on top.

**Documentation: [appointme.dev/docs](https://appointme.dev/docs/)** — quick start, architecture concepts, a reference page per module, step-by-step guides (add an endpoint, a module, a permission) and Azure deployment.

## Live demo

Try the **[live demo](https://app.appointme.dev/api/v1/login/demo)** — seeded multi-tenant instance, no signup required.

It's a shared public demo seeded with sample data — other visitors' activity may be visible, and the environment may be reset periodically.

![A tour of the AppointMe demo: the appointments calendar, the business dashboard with KPI cards, trend chart, bookings by staff and a peak-hours heatmap, the customer list, and dark mode](./docs/images/live-demo.gif)

## Quick start

You need the .NET 11 SDK, Docker (running) and Node.js 22.18+ or 24.11+ ([details](#prerequisites)).

```bash
git clone https://github.com/bravodev-hub/appointme.git
cd appointme

# One-time, per machine: trust the local HTTPS dev cert (used by the API, frontend, and Keycloak).
dotnet dev-certs https --trust

# Start the whole stack — backing services, API, and frontend
cd src/AppointMe.Aspire
dotnet run
```

The console prints the address of the [.NET Aspire dashboard](https://learn.microsoft.com/dotnet/aspire/fundamentals/dashboard/overview). The first run takes a few minutes, because it pulls container images and restores NuGet and npm packages.

When every resource in the dashboard is **Running** (green), open **https://localhost:5173/api/v1/login/demo**. It logs you in as a demo user, without sign-up. Complete the onboarding to create your company, and you have a multi-tenant app with demo data to explore.

**Prefer your IDE?** Open `AppointMe.slnx` in Visual Studio or Rider, set **`AppointMe.Aspire`** as the startup project, and press **F5**.

Next: [run it without Aspire](#docker-compose-instead-of-aspire), [addresses and passwords](#where-everything-lives), [create an account](#create-your-first-account), [set up your editor](#editor-setup). The [quick start in the docs](https://appointme.dev/docs/start/quick-start/) also has troubleshooting.

## Start from the template

Two ways in. Either clone this repo (see [Quick start](#quick-start)), or install the
template package and generate a renamed copy:

```bash
dotnet new install BravoDev.AppointMe.Templates::1.5.0
dotnet new appointme -n Contoso.Booking

# One-time, per machine: trust the local HTTPS dev cert (the AppHost won't start without it)
dotnet dev-certs https --trust

cd Contoso.Booking/src/Contoso.Booking.Aspire && dotnet run
```

`dotnet new appointme` renames namespaces, projects, the solution file, the database,
the Keycloak realm and the container names to your project name, and leaves the domain
vocabulary alone. It ships the Bicep infrastructure and CI workflows; it does not ship
this project's changelog, release media, or deployment config.

Pin the version — `::1.5.0` — so a generation is reproducible. The template version
tracks the app release it contains.

`-n` must be a valid dotted .NET identifier — e.g. `Contoso.Booking` — since it becomes
C# namespaces, project names, and folder paths. A non-dotted name such as
`my-booking-app` (a common choice for kebab-case project slugs) generates a solution
that does not compile; `dotnet new` reports success either way, so there is no
in-the-moment warning if you pick one.

## What's inside

- **[Modular monolith](https://appointme.dev/docs/concepts/modular-monolith/)** — Identity, Organizations, CRM, and Booking, each a bounded context with its own `DbContext` and schema, organized by vertical slice.
- **[Auth done properly](https://appointme.dev/docs/concepts/identity-and-principal/)** — OIDC with a hybrid scheme: JWT Bearer for the API, cookies for browser flows. Keycloak for local development, Entra External ID for the Azure deployment — swappable behind the app's own provisioning flow. Sign-up, email verification, and password reset included. For how the app separates *identity* from *principal* and resolves both across every entry point, see the two-part deep dive [How does your domain know your user?](./docs/identity-resolution.md).
- **[Multi-tenancy](https://appointme.dev/docs/concepts/multi-tenancy/)** — company resolution via header/claim. EF Core query filters scope everything read through a `DbContext`; Dapper repositories take the company as a required parameter, which an architecture test enforces.
- **[CQRS + DDD](https://appointme.dev/docs/concepts/cqrs/)** — writes through EF Core aggregates and domain events; reads through Dapper where hand-written SQL earns its place, and EF Core otherwise. Async messaging via Wolverine with a durable SQL transport.
- **[Permission system](https://appointme.dev/docs/concepts/permissions/)** — auto-discovered, role-based permissions with default grant policies and conflict-resolution strategies.
- **[Business dashboard](https://appointme.dev/docs/modules/booking/)** — KPIs, trends, staff load, and a peak-hours heatmap over any period, permission-gated and built as a read-only vertical slice.
- **[Typed frontend](https://appointme.dev/docs/frontend/api-client/)** — React 19 + Vite+ (Vite 8) + Tailwind 4, TanStack Query hooks and TypeScript types generated by orval from the OpenAPI document the API build writes (no running backend needed). Which queries a mutation invalidates is declared once in the orval config, not in each component.
- **Conventions that enforce themselves** — [architecture tests](./src/AppointMe.Architecture.Tests) fail on a broken module boundary, a misshapen endpoint or handler, Dapper outside a `Database` folder, or a misnamed event, and a compiler or analyzer warning fails the build.
- **[One-command local stack](https://appointme.dev/docs/start/quick-start/)** — .NET Aspire orchestrates SQL Server, Keycloak, Mailpit, the API, and the frontend, with database migrations applied and demo data seeded automatically. Prefer to skip Aspire? A matching `compose.yaml` runs the same backing services so you can launch the API and frontend yourself.

## Running locally

### Prerequisites

| Requirement | Why | Notes |
|---|---|---|
| [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) | Builds and runs the API and the Aspire host | `dotnet --version` should report `11.x` |
| [Docker](https://www.docker.com/products/docker-desktop/) (running) | Hosts SQL Server, Keycloak, and Mailpit containers | Docker Desktop or any OCI-compatible runtime |
| [Node.js 22.18+ or 24.11+](https://nodejs.org/) | Builds and serves the React frontend | npm ships with Node — nothing else to install. With Aspire the frontend's `npm install` runs automatically on first start |
| HTTPS dev certificate | Frontend and services run over HTTPS | `dotnet dev-certs https --trust`. The Aspire AppHost refuses to start until it is trusted |

> Only the first run is slow. Subsequent runs are fast — the SQL Server, Keycloak, and Mailpit containers are persistent and reused across restarts.

### What Aspire starts

The API waits for SQL Server and Keycloak to be healthy before it starts.

![AppointMe running in the .NET Aspire dashboard with all dependencies running](./docs/images/aspire-dashboard.png)

What happens on startup, with no action from you:

- SQL Server, Keycloak, and Mailpit containers come up.
- The `appointme` Keycloak realm (clients, roles, mappers) is imported.
- EF Core migrations are applied to every module's schema.
- Demo customers and appointments are seeded for each company you create, while `Demo:Enabled` is on (it is in local development).
- The frontend's npm dependencies are installed automatically, then the API starts, followed by the Vite frontend.

### Docker Compose instead of Aspire

Compose runs only the backing services (SQL Server, Keycloak, Mailpit) — on the same ports, images, and credentials as Aspire. You run the API and frontend yourself. Pick this if you'd rather not depend on the Aspire host, or want the dependencies running independently of your debugger.

```bash
# 1. One-time: trust the dev cert and export it for Keycloak (https://localhost:8082) and the frontend.
#    Run it again when you get a new dev cert (it expires after a year).
./docker/export-dev-cert.sh
#    (Windows / no bash — run the commands the script wraps:)
#    dotnet dev-certs https --trust
#    dotnet dev-certs https --format PEM --no-password -ep docker/certs/localhost.crt

# 2. Start the backing services and wait for them to report healthy
docker compose up -d
docker compose ps          # SQL Server and Keycloak should show "healthy"

# 3. Run the API (applies migrations on start).
#    The https profile serves https://localhost:7233, where the frontend proxies /api.
dotnet run --project src/AppointMe.Api --launch-profile https

# 4. In a second terminal, run the frontend
cd src/AppointMe.Frontend
npm install
npm run dev
```

Then open **https://localhost:5173**. To stop the services, `docker compose stop` (keeps data) or `docker compose down` (removes the containers; SQL Server and Keycloak data survive in named volumes — add `-v` to wipe them too).

What Compose does for you:

- SQL Server, Keycloak, and Mailpit containers come up with health checks.
- Keycloak serves HTTPS on `8082` using the dev cert you exported and imports the `appointme` realm.
- SQL Server and Keycloak data persist in named volumes across restarts.

EF Core migrations are applied when **you** start the API in step 3 (same as Aspire — the API does this on startup, not Compose). Demo data is seeded when you create a company.

### Where everything lives

| Service | URL | Credentials |
|---|---|---|
| **Frontend (the app)** | https://localhost:5173 | sign up — see below |
| Aspire dashboard | shown in the console at startup | — |
| Keycloak admin console | https://localhost:8082 | `admin` / `admin` |
| Mailpit (catches all outgoing email) | http://localhost:8026 | — |
| API OpenAPI document | https://localhost:7233/openapi/v1.json | — |
| API health | https://localhost:7233/health (with the database and messaging) and `/alive` (process only) | — |
| SQL Server | `localhost:60740` | `sa` / `Password1` |

> **About these credentials.** Every secret used in local development — the SQL `sa` password, the Keycloak `admin` account, and the Keycloak client secrets in `appsettings.Development.json` and `appointme-realm.json` — is a throwaway default. It only protects containers running on your machine, and it's committed on purpose so the stack runs with zero setup. These are safe to keep in a public repo, but **never reuse them in a real deployment**, and never import `appointme-realm.json` into a Keycloak that others can reach. A project generated from the template gets Keycloak client secrets of its own. Production secrets live in Azure Key Vault and are injected at deploy time — see [`infra/`](./infra). A `gitleaks` workflow scans every push/PR to catch any *real* secret that slips in.

### Create your first account

The app manages its own sign-up — you don't register through Keycloak directly.

1. Open **https://localhost:5173** and go to **Sign up** (`/auth/signup`).
2. Submit the form. AppointMe provisions your user in Keycloak and sends a verification email.
3. Open **Mailpit at http://localhost:8026**, find the verification email, and click the link. (No real mail is sent — Mailpit catches everything locally.)
4. Log in with your new credentials.
5. Complete **onboarding** to create your company. You now have a fully working, multi-tenant AppointMe instance with demo data to explore.

That's it — you're up and running.

### The demo login

Open **https://localhost:5173/api/v1/login/demo** to log straight in as a pre-provisioned demo user (`demo@appointme.dev`) — no sign-up form, password, or email verification. It's a real OIDC login (the same one-click flow behind the [public live demo](#live-demo)), running against your local stack, that redirects you into the app; from there, complete onboarding to create your company. If you're already signed in, sign out first: the link keeps your current session.

Enabled out of the box in local development (`Demo:Enabled` in `appsettings.Development.json`) and inert in production — when disabled, the endpoint returns 404 and the demo account is no longer a super admin. If your production identity provider has that account, remove it: its password is public.

### Reset local data

Keycloak imports `appointme-realm.json` only on its first start, so a later change to that file reaches you only after a reset.

In the Aspire dashboard, open the actions of `appointme-sql` and choose **Reset local data**. It deletes the database and all Keycloak data, and starts both again as on the first run. They are deleted together, because the database refers to users by their Keycloak ID.

With Docker Compose, stop the API, run `docker compose down -v` and `docker compose up -d`, and start the API again.

### Find the GUID of an id

The API and the addresses of pages have ids with a prefix, such as `cus_01h455vb4pex5vsknk084sn02q`. The database and the logs have the GUID. To convert one, click ⇄ (**Convert an id**) in the row of `appointme-api` in the Aspire dashboard, or run this, if you have the Aspire CLI:

```bash
aspire resource appointme-api convert-id --id cus_01h455vb4pex5vsknk084sn02q
```

It also works the other way: write the prefix in front of the GUID, `cus_01890a5d-ac96-774b-bcce-b302099a8057`.

### When a background message fails

When the handler of an event fails, the user sees nothing: the request that caused the event has already succeeded. The API logs an error, `… was moved to the error queue`, with the exception, and keeps the message in the table `wolverine.wolverine_dead_letters` for 10 days.

Fix the cause, restart the API, and run the failed messages again:

```bash
dotnet run --no-build --project src/AppointMe.Api -- storage counts   # "Dead Letter" is the number of failed messages
dotnet run --no-build --project src/AppointMe.Api -- storage replay   # the running API handles them again
```

A message that fails again goes back to the table.

Recurring jobs run in Hangfire, which retries a failed job by itself. **https://localhost:7233/admin/jobs** shows the exception and can run a job right away. The demo user has access.

## Editor setup

The C# code is formatted by [CSharpier](https://csharpier.com), and CI fails on unformatted code. Install its plugin ("CSharpier" for Rider and Visual Studio, "CSharpier - Code formatter" for VS Code) and let it format on save; in Rider that is *Settings → Tools → CSharpier → Run on Save*. The plugin uses the version pinned in `.config/dotnet-tools.json`. Without an editor, `dotnet tool restore` once and then `dotnet csharpier format .` does the same.

The frontend is linted and formatted by [Vite+](https://viteplus.dev) (Oxlint + Oxfmt), and CI fails on unformatted code (`npm run check`). The rules live in the `lint` and `fmt` blocks of `src/AppointMe.Frontend/vite.config.ts` — there is no `.prettierrc` or `eslint.config.js`, so an editor still set up for Prettier or ESLint falls back to its own style. Whatever your editor, `npm run format` in `src/AppointMe.Frontend` fixes formatting before you commit.

**Rider / WebStorm / IntelliJ IDEA**

1. *Settings → Plugins → Marketplace*: install **Oxc** (0.0.43 or newer) and restart the IDE. Older versions launch plain `oxfmt`, which ignores `vite.config.ts` and formats with Oxfmt's defaults.
2. *Settings → Tools → Oxfmt*: leave it on **Automatic** — it finds `vite-plus` in the frontend's `node_modules` (run `npm install` there first) and runs `vp fmt --lsp`, which reads the `fmt` block. Tick **Run 'Fix All' on Save** for format-on-save, and **Prefer Oxfmt configuration to IDE code style** so the IDE's own edits (auto-imports, typing) follow the same style.
3. *Settings → Tools → Oxlint*: leave it on **Automatic** (`vp lint --lsp`) for inline lint and type errors.
4. Turn off the old integrations: *Languages & Frameworks → JavaScript → Prettier* → **Disabled** (and untick *Run on save*), and *Languages & Frameworks → JavaScript → Code Quality Tools → ESLint* → **Disable ESLint configuration**.
5. *Languages & Frameworks → Node.js*: the interpreter must be Node 22.18+ or 24.11+ — the plugin runs `vp` with it.

**VS Code**: install the `VoidZero.vite-plus-extension-pack` extension pack, set `oxc.oxc-vscode` as the default formatter for JavaScript/TypeScript, and disable the Prettier and ESLint extensions for this workspace.

## Project layout

```
src/
├── AppointMe.Aspire/        # .NET Aspire orchestrator — the F5 entry point for local dev
├── AppointMe.Api/           # ASP.NET Core API host (endpoints auto-discovered)
├── AppointMe.Architecture.Tests/  # The conventions as failing tests
├── AppointMe.Shared/        # Shared domain abstractions, value objects, infrastructure
├── Identity/                # Authentication & user provisioning (Keycloak, Entra)
├── Organizations/           # Companies, employees, invitations, onboarding
├── CRM/                     # Customer management
├── Booking/                 # Appointments & scheduling
└── AppointMe.Frontend/      # React + Vite + TypeScript SPA
```

Each module folder holds the module itself, a `.Contracts` project (the only part other modules may reference) and a `.Tests` project.

The codebase follows Domain-Driven Design with **vertical slice architecture** — each use case owns its command, handler, endpoint, and request/response in a single folder. For the full architecture guide, see the [documentation](https://appointme.dev/docs/concepts/vertical-slices/); the conventions are also summarised in [`CLAUDE.md`](./CLAUDE.md).

## Architecture notes

Deeper write-ups on how specific parts of AppointMe are designed:

- [Documentation](https://appointme.dev/docs/) — concepts (modular monolith, multi-tenancy, permissions, CQRS, messaging, background jobs), a page per module, guides and deployment.
- [How does your domain know your user?](./docs/identity-resolution.md) — a two-part deep dive on separating *identity* from *principal* and resolving both across HTTP, Wolverine, background jobs, and domain event handlers.

## Tech stack

- **Backend:** .NET 11, C# 15, EF Core 11, Wolverine 7, Dapper
- **Frontend:** React 19, TypeScript 7, Vite+ (Vite 8, Oxlint, Oxfmt), Tailwind CSS 4, TanStack Query
- **Infrastructure:** SQL Server 2025, Keycloak, Mailpit, orchestrated with .NET Aspire

### Make the UI your own

The frontend uses [shadcn/ui](https://ui.shadcn.com) components (the Vega style on Base UI), vendored
under `src/AppointMe.Frontend/src/components/ui`. To give a generated project its own look, build a preset on
[shadcn/create](https://ui.shadcn.com/create) and apply only its theme and fonts, which leaves the components
untouched:

```bash
cd src/AppointMe.Frontend
npx shadcn@latest apply --preset <code> --only theme,font
```

Without `--only`, `apply` reinstalls every component in the preset's style and can overwrite the ones this
template customises (the data table set and the calendar views among them), so run that on a branch and review
the diff.

## Releases

Version history and release notes live in [`CHANGELOG.md`](./CHANGELOG.md) and on the
[releases page](https://github.com/bravodev-hub/appointme/releases). The current release is
**v1.5.0**, the security and developer experience release (fixes from a full security audit, Azure SQL without a password, rate limits, Keycloak secrets per project, an easier start): install it with `dotnet new install BravoDev.AppointMe.Templates::1.5.0`.

## License

AppointMe is released under the [MIT License](./LICENSE) — free to use, modify, and
distribute, including commercially.

It builds on open-source libraries that remain under their own licenses. See
[`THIRD-PARTY-NOTICES.md`](./THIRD-PARTY-NOTICES.md) for attribution and a note on
Hangfire (LGPL-3.0).
