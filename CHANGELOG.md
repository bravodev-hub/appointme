# Changelog

All notable changes to AppointMe are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- **Convert an id** in the Aspire dashboard, on the API, turns an id with a prefix into the GUID that
  the database and the logs have, and back. In a terminal it is
  `aspire resource appointme-api convert-id --id cus_…`.
- **`/health` also checks Wolverine** and, with Azure Service Bus, the connection to it. A lost
  connection is reported as `Degraded`, which still answers 200, so the app keeps getting requests.
- **An error dock in Development**, at the bottom of every page, collects the unexpected errors of the
  API and the frontend. It shows the failed request, the exception and the lines of your own code in
  it. A click on a file name opens the file in the editor.

### Changed

- **The frontend is sent compressed**, so the first visit downloads about 0.6 MB of code instead of
  2.1 MB.
- **Ids in the API have a prefix that says what they identify**, such as
  `cus_01h455vb4pex5vsknk084sn02q` for a customer. The generated client covers it; another caller of
  the API has to change, because a GUID is refused:

  | Prefix | Identifies                       |
  | ------ | -------------------------------- |
  | `com`  | a company                        |
  | `usr`  | a user                           |
  | `emp`  | an employee, a service provider  |
  | `inv`  | an invitation                    |
  | `cus`  | a customer, an attendee          |
  | `apt`  | an appointment                   |

  - The `X-Company-Id` header takes the id with its prefix too. With a GUID, the request counts as one
    without a company.
  - The format is [TypeID](https://github.com/jetify-com/typeid), so a caller that has stored GUIDs can
    convert them with one of its libraries.
  - Links to a customer from before the update no longer work, and a user with several companies
    starts in the first one once.
  - The database, the queue and the logs keep the GUIDs, so there is nothing to migrate.
- **All forms behave the same**: a required field has a star, fields are checked on submit, and a wrong
  one gets a red border and a message. That includes email addresses, for which the browser showed a
  message of its own. When the API refuses a form, the form says why, not a toast.
- **One word for one thing** on the pages and in the messages of the API: "customer", never "client";
  "staff member" for the person who provides the service; "team member" for everyone in the company.
- **The theme has a `success` and a `warning` colour**, next to `destructive`. The app used colours of
  Tailwind's palette for them, which a change of the theme didn't reach.

### Fixed

- An address whose invitation has expired can be invited again. It was refused, because the
  expired invitation still counted as pending.
- After signing in again, the user returns to the full address, with the page number and the
  search. Only the path was kept.
- `npm run dev` without the HTTPS certificate says which script creates it, instead of
  `PEM routines::no start line`.
- The peak hours of the dashboard can be requested for at most 366 days, because every
  appointment of the period is read.
- A customer's gender can no longer be saved as a number.
- The page of a customer who doesn't exist says so in place. It led to `/not-found`, without the menu
  and with the address lost.
- A page that the user's role doesn't include says so. Only the dashboard did; the others said that
  loading had failed.
- Signup, onboarding and the invitations page show the logo instead of a placeholder icon.
- Someone who isn't a member of the company is told so, instead of "User is not authenticated".
- The calendar's header shows the right day in a browser whose time zone differs from the company's.
  Only the weekday was right.
- The calendar can't be used to schedule or reschedule an appointment without the permission.
- The button for a new appointment is fully visible on a phone, and on a tablet with the menu open. It was
  cut off at the right edge.
- The month view of the calendar says which month it is, such as "Jan 2027". It showed the first and the
  last visible day, which belong to other months, and on a phone nothing. There, the other views show the
  month too.
- A manager finds the permissions page in the menu and can read it. Only an owner can change
  something there, and only an owner is offered to.
- Removing several team members checks the permission to cancel invitations for the invitations
  among them.
- An owner who gives up their own role loses its menu entries and buttons at once, not after a reload.
- The dates and numbers of the dashboard are in the language of the app, not of the browser.
- A customer's name that is too long is refused with a readable message.
- Searching the customers clears the selected rows, as it does on the team page.
- With the transport `AzureServiceBus` and no connection string, the app says at startup that
  `AppointMeMessaging` is missing. An empty default hid that.
- The health check of the database answers within seconds when the server hangs. It took more than half a
  minute, and blocked a thread.
- The architecture tests pass after the Booking module has been removed.
- A release is deployed to devtest only after the image has been built and the Bicep compiled in
  CI, not only after the tests.

### Security

- The demo account is a super admin only while demo mode is on. With demo mode off but its email
  still in `Authentication:SuperAdmins`, anyone who knew the public password could sign in and
  control the background jobs.

## [1.5.0] — 2026-12-28

The **security and developer experience** release. An audit of the whole repository found two
serious holes, and both are fixed: with Keycloak, a stranger could accept someone else's
invitation, and a manager could remove a company's owners. Every handler now checks that the
caller belongs to the company, the Azure setup works without a SQL password, and each generated
project gets its own Keycloak secrets. Getting started is easier, errors say what went wrong, and
CI checks more of what used to fail only at a release.

**If your project was generated from an earlier version**, take over at least the first two
entries under Security. They affect every release since 1.0.0.

**Upgrading a running deployment:**

1. Check the stored role names. 1.4.0 accepted any name through the API. The new version knows only
   the ones in `Role.BuiltIn` and refuses every request that reads another one, with
   `Unknown role: '…'`. This query must return no rows:

   ```sql
   SELECT Stored.[Table], Stored.[Id], Stored.[Role]
   FROM (
       SELECT 'Employees' AS [Table], Employees.[Id], Names.[value] AS [Role]
       FROM [organizations].[Employees] Employees CROSS APPLY OPENJSON(Employees.[Roles]) Names
       UNION ALL
       SELECT 'EmployeeInvitations', Invitations.[Id], Names.[value]
       FROM [organizations].[EmployeeInvitations] Invitations CROSS APPLY OPENJSON(Invitations.[Roles]) Names
       UNION ALL
       SELECT 'RolePermissionOverrides', Overrides.[CompanyId], Overrides.[Role]
       FROM [organizations].[RolePermissionOverrides] Overrides
   ) Stored
   WHERE Stored.[Role] COLLATE Latin1_General_BIN2 NOT IN ('Owner', 'Manager', 'Staff', 'Receptionist');
   ```

   Take an unknown name out of the `Roles` of an employee or an invitation, and leave at least one
   known role. Delete such a row of `RolePermissionOverrides`; its `Id` in the result is the company.
2. Let the queues drain. Messages queued by 1.4.0 don't say who sent them, so the new version
   refuses them and they go to dead letters.
3. Stop the app and run this as the database admin. It moves Wolverine's tables to the schema
   where the new version looks for them:

   ```sql
   IF SCHEMA_ID('wolverine') IS NULL EXEC('CREATE SCHEMA wolverine');

   DECLARE @sql nvarchar(max) = '';
   SELECT @sql += 'ALTER SCHEMA wolverine TRANSFER dbo.' + QUOTENAME(name) + ';'
   FROM sys.tables
   WHERE schema_id = SCHEMA_ID('dbo') AND (name LIKE 'wolverine[_]%' OR name LIKE '%[_]saga');
   EXEC(@sql);

   -- Wolverine creates these again in the new schema.
   DROP PROCEDURE IF EXISTS dbo.uspDeleteIncomingEnvelopes, dbo.uspDeleteOutgoingEnvelopes,
       dbo.uspDiscardAndReassignOutgoing, dbo.uspMarkIncomingOwnership, dbo.uspMarkOutgoingOwnership;
   DROP TYPE IF EXISTS dbo.EnvelopeIdList;
   ```

4. Make sure the identity provider sends the email address. A user whose token has no verified
   address is refused. For Entra, add the optional claim `email` to the ID token and the access
   token. A Keycloak of your own, from 26.8 on, also has to give the client that calls its admin
   API the `kc-admin-api` scope.
5. Start the new version. It adds one column to the invitations table by itself.
6. On Azure, follow `infra/README.md` to move the environment off the SQL password and off the
   storage account key. Everyone has to sign in again once.

If the new version started before the script of step 3 ran, it created new, empty tables, and the
script fails because they exist. The app works, but it never handles the messages left in the old
tables in `dbo`. Look through them, redo what still matters, and delete the old tables.

**Updating a local clone:** Keycloak starts with a new realm, and your database still refers to its
old users. Run **Reset local data** on `appointme-sql` in the Aspire dashboard once; it deletes all
local data. With Docker Compose, run `docker compose down -v` and `./docker/export-dev-cert.sh`
instead.

```bash
dotnet new install BravoDev.AppointMe.Templates::1.5.0
```

### Added

- **Rate limits.** Within an hour, one client address can sign up 50 times and open the demo login
  600 times, all clients together can sign up 100 times, and a user can send 30 invitations and
  create 5 companies. A refused request gets a 429 that says when to try again. An endpoint sets
  its limit with `RequireClientRateLimit` or a policy of its module, and an architecture test fails
  an anonymous endpoint that makes no choice. An invitation can be resent once a minute.
- **Reset local data.** A command on `appointme-sql` in the Aspire dashboard deletes the database
  and the Keycloak data together and starts both again. Each clone now has its own Keycloak volume.
- **`infra/deploy.sh`.** It shows what the Bicep would change, asks, and keeps the image that the
  app is running. Applying the Bicep by hand put the hello-world image back.
- **Frontend tests.** `npm test` runs the first unit tests, in CI and in the template smoke test
  too.
- **More architecture tests.** They fail when a handler doesn't check what the caller may do, a
  model change has no migration, an entity with a `CompanyId` has no company filter, a module
  doesn't declare `[assembly: WolverineModule]`, or code acts as the system without a reason. They
  also cover the code conventions listed under Changed.
- **CI builds what a release needs.** Every push and pull request builds the Docker image, compiles
  the Bicep, and fails when the committed API client is out of date.
- **A deployment is green only when the new version runs.** The devtest workflow waits until the
  page names the version that was just deployed and `/health` answers.
- **`GET /companies/{id}` and `GET /invitations/{id}`**, which the answers to creating a company and
  an invitation point to.
- **The READMEs say what to do when a background message fails**: where to find it and how to run it
  again.
- **`dotnet-ef` is pinned** next to CSharpier. `dotnet tool restore` installs both.

### Changed

- **The API contract follows one shape.** The generated client covers it; another caller of the API
  has to change:
  - An answer without a body is a 204 instead of an empty 200.
  - `GET /appointments` answers `{ "appointments": […] }` and `GET /booking/service-providers` answers
    `{ "serviceProviders": […] }`, not a bare list.
  - Operations are named after their action: `GetCustomerById`, `GetAppointmentById`, `GetCompanyById`,
    `GetInvitationById` and `UpdateEmployeeRoles`.
  - Query parameters are in camel case, such as `timeZone`. The old spelling still works.
  - A signed-out caller gets a 401 instead of a redirect to the identity provider, and an unknown
    `/api` address a 404 instead of the start page.
  - `POST /logout` answers `{ "redirectUrl": … }`, the address where the sign-out continues.
  - The contract contains the error answer and the list of error codes, `ErrorCode`.
- **The company and the caller travel on the message.** `ICurrentCompany`, `ICurrentIdentity` and
  `ICurrentPrincipal` are gone. A handler gets `CompanyId`, `Identity` and `Principal` as parameters,
  and the company filters of a `DbContext` follow the message that is being handled. An endpoint
  that needs no company says so with `.WithoutCompany()`. A job sends its messages with
  `InvokeAsSystem`, which replaces `InvokeForCompany`. A member of the company is now a
  `MemberPrincipal`, and `UserPrincipal` is a signed-in user without a company.
- **Only the system uses the queue.** The queue doesn't keep the user of a message, so a user's
  command that would go there is refused where it is sent.
- **Endpoints create their messages, handlers validate them.** The rules hold whoever sends a
  message. Requests, commands, queries, responses and DTOs are sealed records with `required`
  properties, and Dapper repositories read into records and map them to DTOs. `CLAUDE.md` has the
  details.
- **The API's error messages are written for the user**, without ids, permission names or other
  internal words. The log keeps the details. Error codes are declared once per feature.
- **Errors in Development say what went wrong.** The answer to an unexpected error contains the
  exception, and refused requests are in the local log. Elsewhere, a 400, 404 or 409 is no longer
  logged as an error.
- **C# code is formatted by CSharpier**, and CI fails on unformatted code. Install its editor plugin,
  or run `dotnet csharpier format .`. A new project needs that once before its first commit, because
  its name changes the length of some lines.
- **The frontend uses the .NET dev certificate instead of mkcert**, which installed a certificate
  authority of its own. The exported certificate moved to `docker/certs/`, and the script to
  `docker/export-dev-cert.sh`.
- **`AppointMe.slnx` is the only solution file**, so plain `dotnet build` and `dotnet test` work at
  the root.
- **Wolverine's tables are in the `wolverine` schema.** The setup always named that schema, but
  after the call that reads it, so the tables were in `dbo`.
- **The README starts with the commands that run the app**, and the demo login is one of the first
  steps.
- **A cancelled invitation stays in the database** with the status `Cancelled`. It was deleted before
  its event could be sent, so `EmployeeInvitationCancelled` never arrived.
- **The customer and team lists keep their page in the address**, so a reload or a shared link shows
  the same rows.
- **Two stricter TypeScript options**: `noUncheckedIndexedAccess` and `noImplicitOverride`.
- **Aspire 17.0.2**, and Docker Compose runs the same Keycloak version as Aspire, 26.8.

### Fixed

- **Sign-up and invitations work with Keycloak 26.8.** Under Aspire, 1.4.0 got a 401 from Keycloak's
  admin API, so nobody could sign up or be invited in a new project.
- **Logging out works.** It was refused with a 400, and the session stayed alive.
- **An account that the app refuses can log out.** It saw a page it couldn't leave.
- **Docker Compose works on a clean machine.** The API failed to start because the database didn't
  exist yet.
- **Members can accept an invitation to another company.** The invitations page was only open to
  people without a company, so a member's invitation stayed pending. Now everyone sees
  their pending invitations after signing in, and accepting one opens the new company.
- **An expired invitation no longer blocks onboarding.** It counted as pending, so someone without
  a company was held on an invitation they could not accept.
- **An expired invitation can be resent.** It was refused, and the same email couldn't be invited
  again either, until someone cancelled the invitation. Resending now makes it valid for another
  7 days.
- **Inviting someone again sends the email again.** Someone who hadn't set up their account got no
  email when their invitation was cancelled and they were invited again. "Resend" sent them a link
  that led nowhere once their address was confirmed.
- **Every failed action shows a message.** Many failed without one. Forms show the API's reason, and
  a bulk delete names the rows that failed and keeps them selected.
- **A page says when its data couldn't be loaded or refreshed**, with a retry button. It looked
  empty, or kept showing older data with only a toast. A thin bar at the top of the window shows
  that data is being loaded.
- **A page that crashes no longer takes the menu with it.**
- **An ended session leads to the sign-in page**, and back to the same page afterwards. The app
  showed "Network Error" and an empty table.
- **Date ranges and time zones are shown correctly.** A range could leave out a month or a year when
  the browser's time zone differed from the company's, and offsets such as +05:30 lost their
  minutes.
- **Customers can be saved without an email**, as the API always allowed.
- **New demo companies no longer stay empty.** Seeding missed an event when it arrived first. Turning
  demo mode off now also removes the two demo jobs.
- **`null` for a property that isn't nullable is a 400.** `PATCH /settings/permissions` with
  `"grants": null` answered 500.
- **A very large page number returns an empty page** instead of a 500.
- **The message after a customer is renamed** no longer shows the old name.
- **Generated projects no longer contain leftovers of this repository**, and their shell scripts are
  executable.

### Removed

- **Unused packages and files**: `coverlet.collector`, `Microsoft.EntityFrameworkCore.InMemory`,
  `vite-plugin-mkcert`, the compiled `infra/main.json`, the Service Bus emulator's `Config.json`, and
  old design documents.

### Security

- **Signing up can no longer take over someone else's invitation.** With Keycloak, a sign-up with an
  email that already had an account linked that email to an account found by a partial match, which
  could be the attacker's. They could then accept the invitations of that email, or become
  super-admin when it was on that list. Sign-up now only creates an account, and the local user
  comes from the token at the first sign-in. Users that were linked this way before are not
  detected: look for local users whose email differs from the one in Keycloak.
- **A manager can no longer remove an owner.** Only an owner can, and nobody can remove the primary
  owner.
- **Every handler checks that the caller belongs to the company.** Before, that depended on which
  parameters the handler took. No endpoint was open because of it, but a new one could have been.
  A request that doesn't say which company it is for is refused.
- **The email address has to be verified.** Invitations and super-admin rights go by it. For Entra,
  the sign-in name no longer stands in for a missing address.
- **Only owners and managers can invite people and change roles**, and only an owner can change their
  own roles. The two permissions can't be granted to other roles any more, and grants from
  before are ignored. Unknown role names are refused.
- **A changed permission reaches every node right away**, or after 5 minutes if a node misses the
  message. Other nodes could use the old one for up to an hour.
- **Azure SQL has no password.** The app signs in with its managed identity and has rights in its own
  database only, the firewall lets in the app's addresses instead of all of Azure, and sign-ins and
  changes to rights are logged.
- **The app's cookie keys are encrypted** with a key in Key Vault. The storage account refuses its
  account key, and Kudu and FTP refuse passwords.
- **Generated projects get their own Keycloak secrets.** They all had the same ones. Only the demo
  client accepts a password directly, sign-in needs PKCE, and Keycloak slows down password guessing.
- **Forwarded headers are read once, and only the public host is accepted.** A caller could choose the
  address and the host that the app saw.
- **The content security policy is enforced** instead of only reported.
- **Switching company forgets the data of the previous one.** Its customers could stay on the screen.
- **The generated API client encodes ids in addresses**, so a crafted link can't call another
  endpoint, and the CSRF token goes only to the app's own API.
- **Large requests are limited.** A statistics period has at most about 400 steps, the appointments
  of at most 62 days can be loaded at once, and an appointment lasts at most 24 hours.
- **The public demo account sees the Hangfire dashboard read-only**, and a demo link no longer
  replaces the session of someone who is signed in.
- **The email address is no longer in the page address after sign-up**, where it could end up in
  logs.
- **Docker Compose opens its ports on this machine only**, and image builds leave out local
  secrets and the exported certificate.
- **The workflows can do less.** Actions are pinned to a commit, only the deploy job can sign in to
  Azure, and the template package is built in a job that runs no third-party code.
- **GHSA-r5w3-c3gf-w53h.** `YamlDotNet` is pinned to the fixed 18.1.2, because Aspire still resolves
  18.1.0.

## [1.4.0] — 2026-12-13

The **.NET 11 and guardrails** release. Every project moves to .NET 11 and C# 15, with
Wolverine 7, Aspire 17 and EF Core 11, and `Identity` and `Principal` become C# unions. The
conventions now enforce themselves: architecture tests fail on a broken module boundary or a
misshapen slice, and a compiler or analyzer warning fails the build. The API gains health
endpoints, telemetry reaches Application Insights, and the UI components move from Radix UI to
Base UI.

Upgrading a running deployment: events lost their `Event` suffix and two commands moved to
`Contracts` projects, so outbox messages of those types still in flight at deploy time go to
dead letters. Let the queues drain first.

```bash
dotnet new install BravoDev.AppointMe.Templates::1.4.0
```

### Added

- **Architecture tests.** `src/AppointMe.Architecture.Tests` (ArchUnitNET 0.13.5 plus reflection)
  enforces what `CLAUDE.md` only described: a module reaches another module through its
  `Contracts` project only; `Contracts` projects and aggregates use no EF Core, ASP.NET Core or
  Dapper; endpoints are `internal sealed` and implement `IEndpoint`; handlers are sealed, with
  `HandleAsync` for asynchronous methods and `Handle` for synchronous ones; Dapper appears only
  in `Database` namespaces, and a public repository method ends with
  `CompanyId companyId, CancellationToken cancellationToken`; a value object's unvalidated
  constructor is called only from `Database` namespaces; events are sealed and carry no `Event`
  suffix; permissions are declared where discovery finds them; the API uses a module only through
  its `Configuration` namespace and its `Contracts`. Modules are found by convention,
  so a new module is covered without editing a rule.

- **Strict code analysis.** A warning now fails the build (`TreatWarningsAsErrors`; NuGet
  advisories stay warnings). The .NET analyzers run at `latest-recommended` and `.editorconfig`
  enforces file-scoped namespaces, unused usings and private members, primary
  constructors, target-typed `new` and collection expressions. Existing code was brought in line:
  imports sorted, `.ToList()` / `.ToArray()` replaced by collection expressions,
  `AggregateRoot.Events` is a property, `InvokeForCompany` lost its unused `timeout` parameter.
  `///` comments on DTOs now appear in the OpenAPI document and in the generated client.

- **Health endpoints.** `GET /alive` answers as soon as the process is up and checks no
  dependency; `GET /health` also requires the database to answer a query within 5 seconds and
  returns 503 otherwise. Both are anonymous, return only `Healthy` / `Unhealthy`, and are left
  out of request tracing. The Aspire AppHost waits on `/health` before it reports the API as
  running, and `infra/modules/app-service.bicep` points the App Service health check at
  `/health` instead of the SPA page.

### Changed

- **Mutations invalidate their queries by configuration.** `mutationInvalidates` in
  `orval.config.ts` lists what each mutation makes stale, and the generated hooks do the
  invalidation. The eleven components that called `queryClient.invalidateQueries` after a
  mutation no longer do; only the two "invalidate everything" calls (switching company,
  accepting an invitation) remain.
- **Events drop the `Event` suffix.** `CustomerRegisteredEvent`, `CustomerUpdatedEvent`,
  `CustomerDeletedEvent`, `AppointmentScheduledEvent`, `AppointmentRescheduledEvent`,
  `AppointmentCancelledEvent` and `UserRegisteredEvent` lose it, matching the Organizations
  events, and the Organizations events become `sealed`. Wolverine names a message after its
  type, so a message of one of these seven types still waiting in the outbox when the new
  version starts is not recognised and goes to the dead-letter table; deploy with those queues
  drained.
- **Handlers follow one shape.** The Booking projection handlers are now `sealed`, and every
  asynchronous handler method is `HandleAsync` (nine were `Handle`).
- **The API no longer reaches into module internals.** `SeedDemoCustomersCommand` and
  `SeedDemoAppointmentsCommand` move to `Crm.Contracts` and `Booking.Contracts` (under
  `Commands/`), `ClaimsPrincipalExtensions` moves to `Identity.Contracts`, and
  `AddOrganizationsModule()` registers `CurrentPrincipalResolver` itself. The two commands
  change namespace, so the note above about draining queues applies to them as well.
- **The template smoke test no longer pins a test count.** `EXPECTED_TOTAL_TESTS` is gone; the
  script requires every test project in the generated solution to report a result, with at
  least one test each and none failed or skipped.

- **Application Insights keeps 10% of traces.** `Telemetry:TraceSamplingRatio` (0.1 in
  `appsettings.json`) replaces the exporter's default limit of five traces a second, which let
  all of the idle Hangfire and Wolverine polling through, about 400 MB a day. Logs, exceptions
  and metrics are not sampled. Remove the setting to go back to the exporter's default.

- **.NET 11.** Every project targets `net11.0` with C# 15, and the Microsoft packages
  (ASP.NET Core, EF Core, `Microsoft.Extensions.*`) move to 11.0.0. `global.json`, the CI
  workflows and the API Dockerfile (`sdk:11.0`, `aspnet:11.0`) now need the .NET 11 SDK.
  EF Core 11 reports no pending model changes, so there is no new migration, and the
  generated OpenAPI client is unchanged. `AppointMe.Shared` no longer references
  `Microsoft.Extensions.DependencyInjection.Abstractions`, `.Hosting.Abstractions` and
  `.Logging.Abstractions` directly: the shared framework already provides them, and NuGet
  warns (NU1510) about the redundant references on .NET 11.
- **Aspire 13.6.5**, for the AppHost SDK and the hosting packages. It clears the two
  advisories reported against 13.6.4 (GHSA-4g86-54fm-h9h8 in the dashboard,
  GHSA-f7vh-h5g3-7jrh in `Aspire.Hosting`).
- **Wolverine 7.0.1.** `MultipleHandlerBehavior.Separated` is gone from the Wolverine setup
  because 7.0 always behaves that way. The first start on 7.0 upgrades the message-storage
  tables in place (new columns, two deduplication tables, an updated stored procedure); the
  change is additive, but a 6.x node older than 6.67.1 must not run against the same database
  afterwards. Dead letters now expire after 10 days by default.
- **Aspire 17.0.1.** The AppHost is a plain `Microsoft.NET.Sdk` project: the obsolete
  `Aspire.AppHost.Sdk` and the project reference to the API are replaced by the
  `Aspire.Hosting.Dotnet` package and `AddDotnetProject("appointme-api", "../AppointMe.Api/AppointMe.Api.csproj")`.
  Aspire 17 runs a C# AppHost through the Aspire CLI bundle: `dotnet run` uses a matching
  `aspire` from `PATH` or fetches the `Aspire.Cli` package itself, so nothing needs
  installing, but the first build or run needs NuGet access. The CLI records the AppHost
  path in a new `aspire.config.json` at the repository root.
- **.NET 11.0.1 servicing and SqlClient 8.** ASP.NET Core and EF Core packages move to 11.0.1,
  `Microsoft.Extensions.Caching.Hybrid` and `TimeProvider.Testing` to 11.1.0,
  `Microsoft.Data.SqlClient` to 8.0.0, Dapper to 2.1.100, Microsoft Graph to 6.12,
  the Keycloak REST client to 26.8.2, and the test packages to their latest patches.
  The `Microsoft.CodeAnalysis` pin is dropped: Wolverine 7's runtime compiler references
  Roslyn 5.9 itself, so `dotnet ef` works without it.
- **OpenAPI generation skips the JasperFx command line.** The build-time OpenAPI step fails
  on anything written to standard error, and JasperFx 3 reports command discovery there, so
  `Program.cs` runs the host directly in that mode.

- **Remaining dependencies refreshed.** Wolverine 6.64, OpenTelemetry 1.21, SqlClient 7.1.2,
  Microsoft Graph 6.10, `Microsoft.NET.Test.Sdk` 18.12, `xunit.v3.mtp-off` 4.0.3 and the
  ASP.NET Core 2.3.14 abstractions, with no code changes.

- **`IIdentity` is now the union `Identity`.** The marker interface becomes a C# 15 union,
  `union Identity(AnonymousIdentity, SystemIdentity, UserIdentity)`, and the three records no
  longer share a base type. A `switch` over an identity is checked for exhaustiveness at
  compile time, so `CurrentPrincipalResolver` loses its unreachable "unknown identity type"
  arm. Handlers declare an `Identity` parameter instead of `IIdentity`. Inside the Api
  project the name collides with the `AppointMe.Identity` namespace, so the files that use
  it declare `using Identity = AppointMe.Shared.Authentication.Identity;` below their
  `namespace` line.

- **`IPrincipal` is now the union `Principal`.**
  `union Principal(AnonymousPrincipal, SystemPrincipal, UserPrincipal)` forwards `HasRole`
  and `HasPermission` to the case it holds, and denies both for a default, unset principal.
  Handlers declare a `Principal` parameter instead of `IPrincipal`. A union is a closed set,
  so tests can no longer implement their own principal: they use `AnonymousPrincipal` or a
  `UserPrincipal` built with the permissions they need.

- **Service-provider reconciliation decides, then applies.** `ServiceProviderChange` is a
  union of `ProviderCreation`, `ProviderUpdate`, `ProviderDeletion` and `NoProviderChange`,
  and its `Decide` function turns a local provider and an employee snapshot into one of them
  without touching the database. `ServiceProviderSynchronizer` applies the result in a
  `switch` the compiler checks for exhaustiveness, replacing a tuple switch with a silent
  catch-all arm. Behaviour is unchanged; the decision now has unit tests.
- **The full reconcile uses LINQ's built-in `FullJoin`** (new in .NET 11) to pair local
  service providers with employee snapshots.

- **Value objects are mapped as EF Core complex types.** `PersonName` (customers, attendees,
  service providers, users, employees) and the appointment `Period` move from `OwnsOne` to
  `ComplexProperty`, the mapping EF Core now recommends over owned entities. Columns are
  unchanged, so there is no migration.
- **`dotnet ef` reads `.config/dotnet-ef.json`** (new in EF Core 11) for the startup project,
  so migrations commands run from a module directory with only `--context`.

- **The build-time OpenAPI document gets its environment from the project file.**
  `<OpenApiGenerationEnvironment>Codegen</OpenApiGenerationEnvironment>` (new in .NET 11)
  replaces detecting the generator by its entry-assembly name. `Program.cs` now derives
  `isCodegen` from the environment, and command-line detection remains only for Wolverine's
  `codegen` command.

- **Logging is source-generated.** All 22 log statements are `[LoggerMessage]` partial
  methods declared on the class that logs, replacing `logger.LogWarning(...)`-style calls.
  Messages, levels and categories are unchanged; each entry now carries a generated event
  ID and an event name (the method name) where it used to be 0.

- **Frontend dependencies refreshed.** Vite+ 1.10 (the `vite` alias now points at
  `@voidzero-dev/vite-plus-core` 8.4.2000, the numbering Vite+ uses for its core since it
  started tracking Vite's own version), TypeScript 7, `@hookform/resolvers` 7,
  `react-day-picker` 10, `react-resizable-panels` 4, `@tanstack/react-hotkeys` 0.37, orval
  8.53, and patch or minor updates for Radix UI, TanStack Query, React Router, axios,
  Tailwind CSS and the rest. Two shadcn components follow their libraries' renames:
  `resizable.tsx` uses `Group` and `Separator`, and `calendar.tsx` styles `month_grid`
  instead of `table`. orval 8.53 regenerates `src/api/client.ts` with query keys typed by
  the response type; the runtime keys are unchanged. The lockfile was regenerated from
  scratch, which also updates transitive packages. The `undici` and
  `minimatch`/`brace-expansion` overrides are removed: `minimatch` is no longer in the tree,
  and `npm audit` is clean without forcing `undici`.

- **The UI components move from Radix UI to Base UI, in shadcn's Vega style.** shadcn/ui
  made Base UI its default for new projects, so the starter follows: `components.json` is
  `base-vega`, every stock wrapper under `components/ui` is the Base UI variant, and all
  `@radix-ui/*` packages are gone. `index.css` matches a fresh shadcn project
  (`tw-animate-css`, `shadcn/tailwind.css`, Inter, the proportional radius scale), and `cn`
  comes from the `cn` package in place of `clsx` + `tailwind-merge`. The app's look changes
  with the style: tinted destructive buttons, tighter padding, a blurred dialog backdrop.
  Call sites change as Base UI requires: `render` replaces `asChild`; controlled dialogs
  drop their hidden trigger; selects pass `items`; menu labels sit inside groups; the
  series toggle and the select-all checkbox use array values and `indeterminate`. The
  unused `form.tsx` wrapper is removed (shadcn's Base UI registry has no `form`; the app
  uses `Field`). The Client field of the schedule dialog and the header company switcher
  use shadcn's `Combobox` in place of a popover around a command list, and select lists open
  below their field. Every component in shadcn's Base UI registry is now vendored, including
  the ones the app does not use yet (attachment, bubble, code-block, direction, marker,
  message, message-scroller, native-select, questionnaire, toast, trace); unused ones add
  nothing to the bundle. Toasts move from sonner to the Base UI `toast` component, which
  shadcn documents in its place: `toast.add({ type, title })` replaces `toast.success(...)`,
  and toasts stay top centre (the vendored `toast.tsx` is repositioned from its bottom-right
  default). `vaul`, `sonner`, `next-themes` and `openapi-types`
  are removed as unused. `chart.tsx` and `resizable.tsx` keep their previous code, because the
  registry versions target older Recharts and react-resizable-panels releases. The vendored
  shadcn agent skill is refreshed. `src/AppointMe.Frontend/CLAUDE.md` documents the Base UI
  call-site rules.

### Fixed

- **No antiforgery errors from platform probes.** The antiforgery cookies are issued only on HTTPS
  requests. App Service probes a starting container over plain HTTP, and each probe failed with
  "the current request is not an SSL request" because the cookies are secure-only.
- **Demo seeding no longer loses work or floods the log.** Seeding a demo company projects 150
  attendees at once and every event updates the same `DemoSeedingSaga`; the updates collided
  (`SagaConcurrencyException`), the failed events were not retried, so part of the demo
  appointments was never created and the saga never completed. Those events are now handled one
  at a time and a collision is retried. The saga also declares `NotFound` handlers, so a
  service provider or attendee projected after seeding has finished, or with demo mode off, no
  longer fails with `UnknownSagaException`.
- **No more failing saga query after the Wolverine 7 upgrade.** `DemoSeedingSaga` is registered
  with `AddSagaType`, so Wolverine upgrades its table at startup. Before, a table created by
  Wolverine 6 kept its old shape until the saga was next used, and the new open-saga metric
  failed every minute with `Invalid column name 'completed_at'`.
- **Telemetry reaches Application Insights.** The API exports traces, metrics and logs
  through the Azure Monitor exporter when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, and
  over OTLP when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (Aspire sets it for its dashboard); with
  neither set nothing is exported. The service name is left to Aspire when it supplies one
  (`OTEL_SERVICE_NAME`), so the dashboard ties the telemetry to the `appointme-api` resource. Before, the App Service pointed the OTLP exporter at an
  Application Insights ingestion URL that does not accept OTLP, so nothing arrived, and logs
  were not exported at all. `infra/modules/app-service.bicep` no longer sets
  `OTEL_EXPORTER_OTLP_ENDPOINT`; remove that app setting from an existing deployment.
- **An Owner no longer loses a permission denied to another of their roles.** Role overrides
  are resolved deny-wins, so denying `appointments:view` to Staff also took it from an Owner
  who was Staff too (the default for the person who registers a company). The new
  `SystemRoleGrantWinsPolicy` wraps `DenyWinsPolicy`: what a held system role grants stays
  granted, and every other conflict is still decided deny-wins.
- **`dotnet ef migrations add` works again on .NET 11.** EF Core Design 11 brings the Roslyn
  workspaces at 5.9.0 while `JasperFx.RuntimeCompiler` (through Wolverine) asked for 5.0.0,
  and the mix failed with a `ReflectionTypeLoadException`. `Microsoft.CodeAnalysis` is now
  pinned to 5.9.0 as a transitive pin.
- **Local `docker build` after a local .NET 11 build.** A build on macOS or Linux now leaves a
  directory literally named `bin\Debug` next to `bin/` (Roslyn's BuildHost content files, from
  EF Core Design 11). `.dockerignore` did not match it, and inside the image it broke MSBuild
  globbing with MSB3552. It is now ignored. Builds from a fresh checkout, as in CI, were not
  affected.

### Removed

- **The `FullOuterJoin` extension in `AppointMe.Shared.Utilities`.** `Enumerable.FullJoin`
  replaces it; its one caller was the service-provider reconcile.
- **The `System.Security.Cryptography.Pkcs` transitive pin.** SqlClient 7.1.2 and the Aspire
  13.6.5 SQL Server host both reference patched versions themselves, so GHSA-846f-f764-76mx
  no longer needs a central pin.

### Security

- **GHSA-jhxf-6qff-p2jg (CVE-2026-128145, .NET denial of service).** `Microsoft.Bcl.Cryptography`
  is pinned to the fixed 10.0.16; SqlClient and `Microsoft.IdentityModel` still resolve an
  affected 10.0.x. The runtime fix is .NET 11.0.1, which the `aspnet:11.0` image tag picks up
  on the next image build.
- **Frontend advisories cleared.** `npm audit` reported five (one critical, four high):
  `react-router` (GHSA-qhgm-jj2j-75wj), `vite-plus` (GHSA-p79r-mf8q-r78h,
  GHSA-5qr3-w62x-jmwx), and transitive `cross-spawn`, `follow-redirects` and `ws`. It now
  reports none.

## [1.3.0] — 2026-11-08

The **toolchain** release. The frontend moves to Vite+, with one `npm run check` for
formatting, linting and type-checking that CI now enforces. The OpenAPI document is generated
at build time, so regenerating the client no longer needs a running backend. Tests run on
xUnit.net v3, and the major frontend libraries move up a version (FullCalendar 7, TanStack
Table 9, Recharts 3). It also includes .NET 10.0.14, an out-of-band security release.

```bash
dotnet new install BravoDev.AppointMe.Templates::1.3.0
```

### Added

- **Dependabot.** Weekly NuGet, npm and GitHub Actions updates, with minor and patch bumps
  grouped into one PR per ecosystem and a one-week cooldown on new releases (security
  updates are neither grouped nor delayed). Aspire packages get a PR of their own, since
  the AppHost SDK version has to move with them by hand, and Vite+ is excluded because its
  three pinned entries in `package.json` have to change together.
- **CI checks the Wolverine handler code.** The build-and-test job runs `codegen test`,
  which generates and compiles all handler code in memory. Before, only the Docker image
  build did this, and that runs only on deploys.

### Changed

- **.NET 10.0.14 and Wolverine 6.60.** The out-of-band .NET servicing release of 25 October
  2026 fixes CVE-2026-111497 (Brotli decoder out-of-bounds write); every Microsoft 10.0.x
  package and the `System.Security.Cryptography.Pkcs` transitive pin move to 10.0.14. The pin
  stays: SqlClient 7.1.1 still asks for 9.0.18 and the Aspire SQL Server host for 10.0.12.
  Wolverine 6.54–6.60 brings dead-letter failure groups (an additive schema migration: nullable
  columns and an index on `wolverine_dead_letters`, plus a `wolverine_dead_letter_history`
  table, applied at startup like earlier Wolverine migrations) and SQL Server message-store
  fixes, notably 6.59.1, where inbox and outbox statements seek on their indexes again
  instead of scanning the envelope table.
- **Dependencies refreshed and all open npm and NuGet security advisories cleared.** .NET
  10.0.13, Aspire 13.6.4, Wolverine 6.53, OpenTelemetry 1.20; on the frontend Vite+ 1.4,
  React 19.3 and React Router 8.5 among in-range bumps. `System.Security.Cryptography.Pkcs`
  is pinned to 10.0.13 because SqlClient and the Aspire SQL Server host still pull in a
  vulnerable version.
- **Tests run on xUnit.net v3** (`xunit.v3.mtp-off` 4.0, `xunit.runner.visualstudio` 4.0),
  replacing the deprecated v2 `xunit` package. Test projects are now executables
  (`OutputType` `Exe`) and still run through VSTest, so `dotnet test` and its output are
  unchanged. The `-mtp-off` package keeps VSTest working on the .NET 10 SDK, since v3
  defaults to Microsoft Testing Platform; switching to that is a separate step.
- **Recharts 3** (3.10) for the dashboard trend chart, with the vendored shadcn `chart`
  component updated to its Recharts 3 version. `react-is` is now an explicit dependency
  pinned to the React version, as Recharts requires; the version npm picked on its own was
  React 18's. Charts gain Recharts 3's keyboard-accessible layer by default.
- **The OpenAPI document is generated at build time.** Every `dotnet build` of the API writes
  `obj/openapi.json` (a build artifact, not committed), and `npm run generate:api` builds the
  API and then generates the client from that file, so regenerating no longer needs a running backend
  or the TLS workaround.
  The build step runs the app's startup in the `Codegen` environment with no database and
  Wolverine as an in-memory mediator; the shipped Wolverine handler code is generated as
  before.
- **FullCalendar 7** for the appointments calendar. Styling moves from the `fc-*` CSS overrides,
  which v7 no longer supports, to FullCalendar's shadcn theme component
  (`components/ui/event-calendar-views.tsx`) plus a few overrides that keep the existing
  look. The now-indicator line also shows in dark mode now. Named time zones resolve
  through Temporal, so `@fullcalendar/luxon3` and `luxon` are gone, and the toolbar drives
  the calendar through `useCalendarController`.
- **TanStack Table 9** for the Customers and Team tables. The shared `DataTable` components
  are typed against one `dataTableFeatures` set (row selection, column visibility, manual
  pagination), registered explicitly so only those features are bundled.
- **`temporal-polyfill` 1.0**, which uses the browser's native Temporal where available and
  only polyfills elsewhere. Also `@tanstack/react-pacer` 0.24 and `@tanstack/react-hotkeys`
  0.14 (both now ESM-only), and `@types/node` now matches the Node 24 runtime.
- **Aspire hosts the frontend with `Aspire.Hosting.JavaScript`**, replacing the deprecated
  `Aspire.Hosting.NodeJs` and the CommunityToolkit Node.js extensions. It installs packages
  with `npm install --no-save`, so starting Aspire no longer rewrites `package-lock.json`.
- **Node 24 for CI and the Docker build** (and `.node-version`); the lockfile is now written
  by npm 11. Node 22.18+ still works locally.
- **Local SQL Server image is 2025-CU10** (was CU1), and Mailpit is pinned to v1.32.0
  instead of `latest`, in both the Aspire host and `compose.yaml`.
- **Frontend toolchain is now Vite+.** `vp` replaces the separate Vite, ESLint, Prettier
  and `tsc` setup: lint (Oxlint) and format (Oxfmt) config live in `vite.config.ts`, and
  `npm run check` format-checks, lints and type-checks in one pass — which CI now runs.
  Formatting is enforced for the first time, and every Oxlint correctness rule — including
  the React Compiler checks, `exhaustive-deps` and type-aware unhandled-promise detection —
  now fails CI (six existing fire-and-forget calls are marked `void`). Requires Node 22.18+
  (or 24.11+).
- **Generated API client is now `src/api/client.ts`** (and `client.schemas.ts`), imported
  as `@/api/client`, instead of the brand-named `appointme.ts`. A brand-named client made
  `dotnet new` renames change the length of every import line that references it, so
  generated projects could fail the now-enforced format check depending on their name.

### Fixed

- **`limit` and `page` are optional again on paginated endpoints** (`/customers`, `/team`).
  Their defaults were property initializers, which minimal-API `[AsParameters]` binding
  ignores, so omitting either was a bad request. They now default to 10 and 1, and the
  generated client types them as optional.
- **Request binding errors return 400, not 500.** A missing or unparsable parameter or a
  malformed JSON body raises `BadHttpRequestException`, which the catch-all handler turned
  into a 500 in Development. A dedicated handler now answers with the exception's own
  status code as ProblemDetails, which also gives Kestrel limits such as an oversized body
  their real status (413) in every environment.
- **First load no longer starts with a 403.** With no company remembered yet (a new browser)
  or a remembered company the user no longer belongs to, the app rendered with a fallback
  company while requests still carried a missing or stale `X-Company-Id`, so `/me/access`
  failed and was retried about a second later. The app now waits until the selected company
  is stored before rendering.

## [1.2.1] — 2026-09-27

A packaging-only follow-up to 1.2.0. The generated project is unchanged.

### Added

- **Package README on nuget.org.** The package page now explains what the template is,
  how to install and run it, the prerequisites, and what's inside, with links to the source,
  changelog and issues. It is a dedicated `templates/PACKAGE_README.md`, not the generated
  project's README, because nuget.org cannot resolve that file's repo-relative links.
- **Project URL** in the package metadata, pointing at the GitHub repository.

## [1.2.0] — 2026-09-27

The **template** release. AppointMe is now installable as a `dotnet new` template from
nuget.org, so a new project starts as a renamed copy of the whole foundation instead of a
fork:

```bash
dotnet new install BravoDev.AppointMe.Templates::1.2.0
dotnet new appointme -n Contoso.Booking
```

### Added

- **`dotnet new appointme` template package** (`BravoDev.AppointMe.Templates`). The repo root
  is the template source, so the package always ships the current app. Generation renames the
  namespaces, projects, solution, database, Keycloak realm, container and Aspire resource
  names, the demo account and the frontend API client to your project name. The domain word
  `appointment` is left alone. Generated projects get their own README; this repo's changelog,
  release media and deployment config are not included.
- **Template smoke test** (`templates/smoke-test.sh`), run in CI on every PR. It packs the
  template, installs it, generates a project, then builds, tests, lints and builds the
  generated solution and frontend. It also checks the package contents against `git ls-files`,
  checks that the realm file name matches the realm it contains, and fails the pack on
  NU5123 (package paths too long once installed).
- **Dev-certificate check at AppHost startup.** The Aspire AppHost stops with the exact fix
  command when the ASP.NET Core HTTPS development certificate is missing or untrusted,
  instead of starting the stack and failing later with an opaque 500 on login. On Linux it
  only warns.
- **Wolverine tracing and metrics** are exported through OpenTelemetry.

### Changed

- **Releases are tag-based.** `main` is the development branch: pushes and PRs build and test
  but no longer deploy. Pushing a `v*` tag deploys the devtest demo and publishes the template
  package from the same commit. The GitHub `devtest` and `nuget` environments accept `v*` tags
  only. The demo footer now shows the release version.
- **nuget.org publishing uses Trusted Publishing (OIDC).** No long-lived API key is stored;
  the publish job exchanges its GitHub OIDC token for a one-hour, single-use key.
- **The API gets its Keycloak URL from Aspire.** The authority and admin URLs come from
  Keycloak's endpoint reference, so they follow whichever scheme Keycloak actually serves.
  The fixed URL in `appsettings.Development.json` is still used when running without Aspire.
- **The AppHost has only the `https` launch profile.** IDEs can no longer default to the
  plain-HTTP profile.
- **Dependency refresh** — .NET Aspire 13.5, Wolverine 6.40, EF Core and ASP.NET Core 10.0.12,
  OpenTelemetry 1.19, Microsoft.Data.SqlClient 7.1, Microsoft Graph 6.7, Asp.Versioning 10.2,
  Dapper 2.1.89, Hangfire 1.8.25 and the Keycloak admin client 26.7. ASPIRE010 (Aspire CLI
  bundle) is suppressed; the dashboard and orchestrator still come from NuGet packages.

### Fixed

- The `Microsoft.OpenApi` security pin (GHSA-v5pm-xwqc-g5wc) is removed.
  `Microsoft.AspNetCore.OpenApi` 10.0.12 already requires a patched 2.12+, and the pin was
  blocking the upgrade.
- Resolved the high-severity `System.Security.Cryptography.Xml` advisories reported on
  restore (NU1903).

## [1.1.0] — 2026-08-22

The **dashboard** release. AppointMe now ships a business-analytics surface on top of the
booking data it already owns — built the same way as the rest of the app, so it doubles as a
worked example of a read-heavy vertical slice: Dapper reads, calculators unit-tested in
isolation, its own permissions, and a generated typed client on the frontend.

### Added

- **Dashboard** — a new `/dashboard` route summarising a company's booking business over a
  selectable period.
  - **Four KPI cards** — appointments (with cancellations), revenue booked, chair
    utilization (booked vs. bookable hours), and returning-client rate. Each card shows a
    delta against the comparison period.
  - **Trend chart** — appointments, revenue, cancellations, or new customers, bucketed by
    day / week / month and overlaid with the previous period.
  - **Bookings by staff** — per-provider booking counts and utilization, so an overloaded or
    idle provider is obvious at a glance.
  - **Peak hours heatmap** — average bookings per hour-of-day by weekday over the last four
    weeks.
  - **Period picker** — today, yesterday, this/last week, this month, quarter, or year, with
    an optional "compare to previous period" mode. The selection lives in the URL, so a view
    is shareable and survives a reload.
- **Dashboard API** — two new Booking endpoints (`GET /api/v1/booking/dashboard/stats`,
  `GET /api/v1/booking/dashboard/peak-hours`) and one CRM endpoint
  (`GET /api/v1/crm/dashboard/new-customers`), all reading through Dapper with the tenant
  predicate applied, and all range/bucket maths covered by unit tests.
- **Statistics permissions** — `appointments.statistics:view` and `customers.statistics:view`,
  auto-discovered like every other permission and wired into the default grant policies. The
  dashboard degrades per permission: a user with only one of them sees only the widgets that
  permission covers.
- **Shared bucketing primitives** — `StatsBucket` and `StatsBucketing` in `AppointMe.Shared`,
  so day/week/month bucketing is defined once and reused by both modules.
- **Covering index for dashboard queries** — a composite
  `IX_Appointments_CompanyId_Start` (including `End`, `Status`, `ProviderId`, `AttendeeId`),
  added as raw SQL because the index spans an owner scalar and an owned-type property that
  EF's fluent `HasIndex` cannot express together.
- **Administration menu** — a super-admin-only sidebar section (cross-tenant, config-driven),
  currently surfacing the background-jobs dashboard.
- **Demo data top-up jobs** — recurring jobs that keep the demo tenant's appointments and
  customers rolling forward, so the dashboard always has a populated window to render.
- **Build version in the footer** — the frontend now shows the build it was produced from,
  with the commit SHA passed into the image at build time via `APP_VERSION`.

### Changed

- **CI/CD is GitHub-only.** The GitLab pipeline is gone; GitHub Actions covers build, test,
  frontend lint, CodeQL (now v4), and a gitleaks secret scan on every push and PR. The
  `infra/` README was rewritten around GitHub OIDC setup for people cloning the repo.
- **Devtest infrastructure is cheaper.** Azure Service Bus was dropped in favour of
  Wolverine's `SqlDurable` transport, the app-service plan defaults to F1, the SQL SKU matches
  the live Basic tier, and Log Analytics ingestion is capped at 0.5 GB/day. A Cloudflare Worker
  host-rewrite proxy provides a custom domain on the free tier, with the API honouring
  `X-Original-Host` as the forwarded public hostname.
- **Dependency refresh** — React Router 8, and updates to axios, TanStack Query, lucide-react,
  orval, and Vite.
- **Dashboard layout works on phone screens** — KPI cards reflow, the trend-chart series
  toggles collapse into a select, and the wide widgets stack.

### Fixed

- Resolved flagged vulnerable dependencies.
- Added the missing `DialogDescription` to the schedule-appointment dialog, clearing Radix's
  `aria-describedby` console warning.
- Corrected input field names on the sign-up form.
- Added the missing `employees:manage_owners` permission label.
- Cleared pre-existing ESLint errors now that CI runs frontend lint, and split context hooks
  and row-action cells into sibling files to satisfy the fast-refresh convention.

## [1.0.0] — 2026-06-10

Initial public release of the AppointMe modular-monolith foundation: Identity, Organizations,
CRM, and Booking bounded contexts; hybrid JWT/cookie OIDC auth; multi-tenancy; CQRS with EF
Core writes and Dapper reads; Wolverine domain events over a durable SQL transport; an
auto-discovered permission system; a typed React frontend generated from the OpenAPI spec; and
a one-command .NET Aspire local stack.

[Unreleased]: https://github.com/bravodev-hub/appointme/compare/v1.5.0...HEAD
[1.5.0]: https://github.com/bravodev-hub/appointme/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/bravodev-hub/appointme/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/bravodev-hub/appointme/compare/v1.2.1...v1.3.0
[1.2.1]: https://github.com/bravodev-hub/appointme/compare/v1.2.0...v1.2.1
[1.2.0]: https://github.com/bravodev-hub/appointme/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/bravodev-hub/appointme/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/bravodev-hub/appointme/releases/tag/v1.0.0
