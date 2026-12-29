# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build and Development Commands

### Running the Full Stack (Recommended)
```bash
cd src/AppointMe.Aspire && dotnet run
```
This starts all services via .NET Aspire: SQL Server, Keycloak, Mailpit, API, and Frontend.

### Backend Only
```bash
dotnet build AppointMe.slnx       # Build entire solution
dotnet run --project src/AppointMe.Api --launch-profile https  # Run API on https://localhost:7233 (the frontend proxies to it)
```

### Frontend Only
```bash
cd src/AppointMe.Frontend
npm install
npm run dev          # Development server (port 5173)
npm run build        # Production build (vp build)
npm run check        # Format check + lint + type-check in one pass (vp check) — what CI runs
npm test             # Unit tests (vp test)
npm run lint         # Oxlint + type-check (vp lint)
npm run format       # Oxfmt (vp fmt)
npm run generate:api # Build the API (writes obj/openapi.json), then regenerate the client (see /regenerate-api skill)
```

### Regenerating the frontend API client after backend contract changes

After any change that alters the OpenAPI surface — new/renamed/removed endpoint, changed `*Request.cs`/`*Response.cs` shape, changed route or HTTP verb, changed auth/permission attributes on an endpoint — invoke the `/regenerate-api` skill **in the same task**. It runs `npm run generate:api`, which builds `AppointMe.Api` (Release, so it doesn't clash with a running Aspire app) — the build writes the OpenAPI document to `src/AppointMe.Api/obj/openapi.json`, a build artifact that is never committed — and then runs orval against that file, so no running backend is needed. It reports the diff on `src/AppointMe.Frontend/src/api/`, which is where a contract change shows up in review. CI regenerates the client and fails when the committed one differs.

The build-time step runs the app's startup in the `Codegen` environment (`appsettings.Codegen.json` placeholders, no database, Wolverine as an in-memory mediator), selected by `<OpenApiGenerationEnvironment>` in `AppointMe.Api.csproj`; `Program.cs` keys its `isCodegen` branches off that environment name. Startup code that needs real infrastructure must be gated on it, or `dotnet build` fails.

Do **not** invoke `/regenerate-api` for backend-only changes that don't affect the contract (internal handlers, domain events, EF config, migrations, tests).

### EF Core migrations

Each module owns its migrations, so run `dotnet ef` from the module's project directory and name
the context. `.config/dotnet-ef.json` supplies the startup project (`src/AppointMe.Api`), so
`--startup-project` is not needed:

```bash
dotnet tool restore        # once per clone, installs `dotnet ef`
cd src/CRM/AppointMe.Crm
dotnet ef migrations add AddSomething --context CrmDbContext
dotnet ef migrations has-pending-model-changes --context CrmDbContext
```

`--context` is still required: the startup project registers all four contexts. The `--context "*"`
wildcard is unreliable with contexts spread over several projects (`migrations script` works from a
module directory, `migrations list` does not), so don't rely on it.

### Testing
```bash
dotnet test                                    # All tests
dotnet test src/CRM/AppointMe.Crm.Tests        # Single test project
dotnet test --filter "FullyQualifiedName~TestName"  # Single test
dotnet test src/AppointMe.Architecture.Tests   # Architecture rules only
```

### Architecture tests

`src/AppointMe.Architecture.Tests` turns the conventions in this file into failing tests: module
boundaries, endpoint and handler shape, where Dapper may be used and that its repositories take the
company, the company filter of entities, missing migrations, value-object construction, ids and their prefixes, event naming,
permission declarations, the permission check of handlers and the rate-limit choice of anonymous endpoints. A failure lists every offending type and says what the rule wants.
Fix the code; do not add an exception to the test. Modules are found by convention (an assembly
with a matching `.Contracts` assembly), so a new module is covered without editing a rule.
`Solution.cs` holds that discovery; structural checks use reflection and dependency checks use
ArchUnitNET, which also sees what lambdas and async methods touch.

The tests are grouped by subject, one class per subject and one assertion per test, so a failure
names the broken rule on its own: `Domain/EventTests.should_be_sealed`,
`Slices/HandlerTests.should_name_asynchronous_methods_HandleAsync`. Add a rule as a new test in the
subject's class (or a new class in `Modules/`, `Slices/`, `DataAccess/` or `Domain/`), written as a
LINQ method chain that selects the offenders and ends in `Rule.HasNoViolations`. Each class also
has a `should_find_…` test (`Modules/` has them in `SolutionDiscoveryTests`), because a rule over an empty set passes
without checking anything.

### Formatting

[CSharpier](https://csharpier.com) formats the C# code, and CI fails on unformatted code. After changing C#, run it from
the repository root:

```bash
dotnet tool restore        # once per clone
dotnet csharpier format .
```

Don't align or wrap code by hand: CSharpier decides the layout. `.csharpierignore` lists what it leaves alone.

### Code analysis

A compiler or analyzer warning fails the build, locally and in CI (`TreatWarningsAsErrors` in
`Directory.Build.props`; only NuGet advisories stay warnings). The .NET analyzers run at
`latest-recommended`, and `.editorconfig` raises the style rules the build enforces: file-scoped
namespaces, unused usings and private members, primary constructors, target-typed `new`
and collection expressions (`[.. items]`, not `.ToList()`). `dotnet format AppointMe.slnx --severity warn`
fixes most findings; run CSharpier after it, because it also changes the layout. Fix the code; switch a rule off in
`.editorconfig` only when it contradicts a convention in this file, with a comment saying which. Migrations are marked as
generated code and are not analyzed.

Unused parameters are reported only on non-public methods. A handler method's parameters are a
declaration to Wolverine even when the body ignores them: the message parameter selects the message
type, and `CompanyId` attaches the middleware that requires and loads it
(`AppointMe.Api/Wolverine/Middleware`). Removing an "unused" `CompanyId` removes the
check that there is a company.

`///` comments on request and response types flow into the OpenAPI document and from there into the
generated frontend client as JSDoc, so changing one is a contract change (`/regenerate-api`).

### Releasing

`main` is the development branch: pushes and PRs build and test, but deploy nothing.
A release is a `v*` tag (`git tag v1.2.0 && git push origin v1.2.0`), which deploys the
devtest environment (`.github/workflows/devtest.yml`). To deploy `main` to devtest without
a release, run `devtest.yml` manually against `main`
(`gh workflow run devtest.yml --ref main`).
<!--#if (upstream)-->

### Template package (`dotnet new appointme`)

This subsection documents how this repository packages itself as the
`dotnet new appointme` template. The `#if (upstream)` comments around it keep it out of
generated projects.

A `v*` tag also publishes the package to nuget.org (`.github/workflows/template.yml`).
Bump `<Version>` in `templates/AppointMe.Templates.csproj` to match the tag first: the
publish job fails on a mismatch. A manual run never publishes.

The repo root **is** the template source — `templates/AppointMe.Templates.csproj`
packs it directly into the nupkg, so there is no separate copied tree to keep in
sync. That project is deliberately excluded from `AppointMe.slnx`;
`dotnet build`/`dotnet test` are unaffected by it.

Two independent exclusion layers decide what ships, and they are not
interchangeable:

- **Pack-time** — the `None` item's `Exclude` glob in
  `templates/AppointMe.Templates.csproj` decides what enters the nupkg.
- **Generation-time** — `sources[].modifiers[].exclude` in
  `.template.config/template.json` decides what lands in a generated project's
  output.

```bash
./templates/smoke-test.sh   # pack, install locally, generate, build + test the output
```

That script is the gate: it packs, installs the package locally, generates a
project, builds and tests the generated solution, lints and builds its frontend,
and structurally compares `git ls-files` against the packed nupkg in both
directions. CI runs it on every PR (`.github/workflows/template.yml`) and
publishes on a `v*` tag.

Two literal baselines inside that script move with the app, not with the
template — an otherwise unrelated PR can legitimately push either of them out of
date: the `appointment` occurrence count (`EXPECTED_APPOINTMENT`) and the
`appointment`-named path count (`EXPECTED_APPOINTMENT_PATHS`). Touching booking
code or adding a file under that domain word will fail the smoke test against one
of them; the failure message names which constant to bump. That is the fix — it
is not evidence the rename broke. Tests have no baseline: the script requires
every test project in the generated solution to report a result, with at least
one test each and none failed or skipped.

**Never replace a bare occurrence of the lowercase brand token.** It is chosen to
be a strict prefix of the domain word `appointment` — the aggregate, the
`/appointments` route, and the `appointments.statistics:view` permission all
share its first nine letters. `.template.config/template.json` matches it only
when immediately followed by a punctuation guard, such as `appointme-` or
`appointme.` (see the `tok*` symbols there) — never bare — precisely so
`appointment` itself is never touched. Adding a new bare use of the brand token,
or a new PascalCase `AppointMe-prefixed` identifier, needs a matching guarded
symbol added to `template.json`, followed by another run of
`templates/smoke-test.sh`. The same applies to the PascalCase family: a new
follower character falls out of every bucket.

`templates/README.md` is where that rename design actually lives — the
routing rule, the closed per-follower enumeration for each token family, and
the per-bucket rationale. `template.json` has no comment syntax, so read that
file, not just this section, before adding or changing a symbol there.

`is_withheld()` in `templates/smoke-test.sh` hand-maintains a mirror of the
`Exclude` list in `templates/AppointMe.Templates.csproj` — changing one without
the other breaks the manifest-parity check. This has already caused a failure
once during development; it remains the single easiest way to break the harness.
<!--#endif-->

## Architecture

This is a **modular monolithic** .NET 11 application following Domain-Driven Design principles.

### Module Structure
```
src/
├── AppointMe.Api/           # ASP.NET Core API entry point
├── AppointMe.Aspire/        # .NET Aspire orchestrator for local dev
├── AppointMe.Shared/        # Shared domain abstractions and value objects
├── Identity/AppointMe.Identity/           # User auth module (Keycloak)
├── Organizations/AppointMe.Organizations/ # Companies & employees
├── CRM/AppointMe.Crm/                     # Customer management
├── Booking/AppointMe.Booking/             # Appointments and dashboard statistics
└── AppointMe.Frontend/      # React/Vite/TypeScript frontend
```

Next to each module are its `.Contracts` project, the only part that other modules may use, and its `.Tests` project.

### Key Patterns

**Bounded Contexts**: Each module has its own `DbContext` with separate database schema:
- `IdentityDbContext` (schema: "identity")
- `OrganizationsDbContext` (schema: "organizations")
- `CrmDbContext` (schema: "crm")
- `BookingDbContext` (schema: "booking")

**Vertical Slice Architecture**: Inside each module, code is organized by feature/use case rather than by technical layer. Each slice owns everything required to serve that use case and lives in its own folder named after the action (verb-first, CRUD-style for projections).

Example layout:
```
Customers/
├── Customer.cs                       # aggregate root
├── CustomerId.cs
├── RegisterCustomer/                 # one slice per use case
│   ├── RegisterCustomer.cs           # domain factory (extension on aggregate)
│   ├── RegisterCustomerCommand.cs
│   ├── RegisterCustomerCommandHandler.cs
│   ├── RegisterCustomerEndpoint.cs
│   └── RegisterCustomerRequest.cs
├── UpdateCustomer/
├── DeleteCustomer/
├── GetCustomers/                     # queries are slices too
└── Database/                         # shared EF config / Dapper queries
```

Slice rules:
- Handlers are `sealed`. A handler method that returns a `Task` or `ValueTask` is `HandleAsync`; a synchronous one is `Handle`. Its parameters are the message, `CompanyId`, `Principal`, `Identity` and `CancellationToken`, in this order, without those it doesn't need.
- An endpoint creates its command or query itself and only copies the values of the request into it. The handler creates the value objects and rejects what is invalid, so the rules hold whoever sends the message.
- Requests, commands, queries, responses and DTOs are sealed records with `required … { get; init; }` properties, not positional parameters, so every value is named where it is set. An optional property leaves out `required`. A type inside a request or response is a `…Dto`. Collections in them are `IReadOnlyList` or `IReadOnlyDictionary`. An id in a command or query is named after what it identifies: `EmployeeId`, not `Id`.
- Dapper is used only inside `Database` namespaces (repositories and their records). A query handler may read through a Dapper repository or through EF Core, whichever fits the query.
- A Dapper query reads into a `…Record`, a sealed record with the columns of its SQL. The repository maps it to the DTO with `ToDto()`, names and initials included, so a handler adds only what the row can't tell, such as `IsCurrentUser`. Rows that a handler only calculates with stay records (`DashboardAppointmentRecord`).
- A public method of a Dapper repository ends with `CompanyId companyId, CancellationToken cancellationToken`. EF Core reads are scoped by the `DbContext` query filter, which every entity with a `CompanyId` must have; hand-written SQL has no such net, so the signature is the guard. The test checks the signature only: the `WHERE [CompanyId] = @CompanyId` is still yours to write.
- Events (domain and integration) are sealed positional records named for what happened, without an `Event` suffix: `CustomerRegistered`, not `CustomerRegisteredEvent`. Their handlers keep the `EventHandler` suffix (`CustomerRegisteredEventHandler`). An aggregate raises them with `Raise`. A handler does not return an event: only a raised event is sent as the system.
- A command that another project sends (the API's `DemoSeedingSaga`, another module) lives in the module's `Contracts` project under `<Feature>/Commands/`, next to `Events/`; its handler stays in the slice. Commands used only inside the module stay in their slice.
- `AppointMe.Api` uses a module only through its `Configuration` namespace (the `Add…Module()` registration) and its `Contracts`. A module registers its own services; the API never names a module's internal type.
- Event handlers live in the slice whose domain operation they invoke (e.g. `CustomerRegisteredEventHandler` sits in `ReconcileAttendees/`, because it brings an attendee up to date with its customer), **not** in a shared `Handlers/` folder.
- Domain operations on aggregates are expressed as extension methods co-located with the slice (`extension(Aggregate)` for factories, `extension(Aggregate instance)` for mutators) — see `RegisterCustomer.cs`, `UpdateCustomer.cs`, `DeleteCustomer.cs`.
- Use CRUD-style verbs (`Create`, `Update`, `Delete`) for projection/synchronization slices, and domain-specific verbs (`Register`, `Schedule`, `Cancel`) for slices that own business intent on the source aggregate.
- Shared infrastructure (EF type configurations, Dapper queries reused across slices, ID types, the aggregate itself) lives alongside the slices in the parent feature folder, not inside any one slice.
- Endpoints, job registrars and the `…Queries` classes that extend a `DbSet` are `internal`: only their module uses them.

**Endpoint Convention**: Implement `IEndpoint` interface. Endpoints are auto-discovered via Scrutor. What callers see follows one shape:

- The method of an endpoint is named after its slice (`GetCustomerByIdEndpoint.GetCustomerById`), and `.WithName(nameof(…))` makes that the name of the operation, so the generated hook is `useGetCustomerById`.
- An answer without a body is a 204: the endpoint returns `NoContent`.
- A list is a property of a response (`GetAppointmentsResponse.Appointments`), never the answer itself, so that something can be added next to it later.

**Module Registration**: Each module exposes extension methods:
```csharp
.AddIdentityModule(builder.Configuration)
.AddOrganizationsModule()
.AddCrmModule()
.AddBookingModule()
```
Next to it, the module declares `[assembly: WolverineModule]`. Without it, Wolverine doesn't look for the module's handlers.

**Domain Events**: Aggregate roots inherit from `AggregateRoot` and raise `IDomainEvent` events. Wolverine handles async messaging. The transport is chosen by `Wolverine:Transport` (`AppointMe.Api/Wolverine/WolverineHostBuilderExtensions.cs`):

- **`SqlDurable`** — the default, and what local dev and devtest run (`appsettings.json`, `appsettings.Devtest.json`). Broker-less: durable local queues on top of the SQL outbox, so no Service Bus emulator or other broker is needed and in-flight messages survive a restart. Do not swap this for non-durable local queues — that loses messages on every restart/deploy.
- **`AzureServiceBus`** — the recommended production transport. Requires an `AppointMeMessaging` connection string; Wolverine auto-provisions queues on startup. The SQL outbox stays active as the durability layer either way.

`infra/README.md` (Messaging section) documents what to provision when switching production to Service Bus.

**Which company**: A request says which company it is for, or that it needs none. If it says neither, its command or query is refused with a 403 before the handler runs, whatever the handler takes. The `X-Company-Id` header names the company (`com_…`). An endpoint that needs none declares `.WithoutCompany()`, and the header is then ignored. What a handler sends, events included, is for the same company, unless the sender names another one. The company is read from the message that a handler runs for: a behavior passes it on as a parameter, and the query filters of a `DbContext` take it from `IMessageContext`. Outside a handler there is no company, so an endpoint that queries a `DbContext` itself is refused; it sends a query instead.

**Who may act for the company**: When there is a company, every handler checks that the caller is a member of it, or is the system. The check doesn't depend on what the handler takes. What a member may do is still up to the handler: `principal.Require(permission)`. An architecture test fails a handler behind an endpoint that needs a company when it doesn't check.

**Work without a user**: A job, a hosted service, and a handler or saga that receives only events have no user, so they send messages as the system. They call `bus.InvokeAsSystem(companyId, message)`, or `bus.InvokeAsSystemWithoutCompany(message)` when the work needs no company. A saga returns `message.AsSystem(companyId)`. Each message says it for itself: a plain `InvokeAsync` inside a handler that runs as the system isn't sent as the system. An event that an aggregate raises is sent as the system too. A message is handled by one node. For something that every node has to do, such as clearing a cache in memory, an event handler calls `bus.BroadcastAsSystem(companyId, message)`; a node can miss it, so give the cache a short lifetime too. Architecture tests check who sends as the system, and keep endpoints from sending events.

**What can go on the queue**: The queue keeps the company of a message, but not its user. So only a message sent as the system can go there. A user's command is refused with an exception where it is sent, whether an endpoint publishes it or a handler returns it. Run it with `bus.InvokeAsync(command)`, or let the aggregate raise an event.

**CQRS Pattern**:
- Writes use Entity Framework Core. An entity comes with its id, so it is added with `Add`, not `AddAsync`
- Reads use Dapper with `IDbConnectionFactory` where hand-written SQL earns its place (paging, search, unions, reporting); a simple read may use EF Core directly

**Authentication**: Hybrid auth scheme (JWT Bearer for API calls, Cookies for browser flows) with Keycloak.

**Strongly-Typed IDs**: An id is a `readonly record struct` that wraps a `Guid` and implements `IId`, which gives it a prefix (`CustomerId` has `cus`). Each module defines its own types. A projection of another module's record has one too, with the prefix of the original: `AttendeeId.Prefix => CustomerId.Prefix`. An id that another module needs for this lives in the `Contracts` project of its own module.

**Ids in the API**: Callers see an id with its prefix, `cus_01h455vb4pex5vsknk084sn02q`, in the [TypeID](https://github.com/jetify-com/typeid) format. In the address or the body of a request, an id with another prefix, or a GUID, is a 400.

- A request, response or DTO has a `ResourceId<CustomerId>`, and so does the route parameter of an endpoint. `ResourceId` reads and writes the text, and converts to and from a `CustomerId` implicitly.
- A command or query has the `CustomerId` itself.
- Events, the other types in `Contracts`, the queue, the database and the logs have the `Guid`.
- A property that can have ids of several kinds is a union, such as `TeamMemberId`.

While Aspire is running, `aspire resource appointme-api convert-id --id cus_…` prints the GUID of an id, and `--id cus_<GUID>` the id.

**Value Objects**: Value objects like `PersonName`, `DateOfBirth`, `Email`, `LongString` live in `AppointMe.Shared/Domain/Common`. They expose two kinds of constructors:

- The **primary constructor** (`new DateOfBirth(value)`, `new Email(value)`, `new PersonName(...)`) is unvalidated. Reserve it for trusted paths only — EF Core materialization via `HasConversion`, Dapper projections, and similar infrastructure code.
- **Validating factories** live in a companion `…Factory` static class as extension methods on the value object's type. Always construct value objects from untrusted input (HTTP commands, event payloads from other modules, etc.) via these factories — never via the primary constructor.
  - `Create(...)` — validates and throws `ValidationException` on invalid input.
  - `CreateOrNull(...)` — returns `null` when the input is null, otherwise delegates to `Create`.

Example (from `RegisterCustomerCommandHandler`):
```csharp
var customer = Customer.Register(
    companyId: companyId,
    name: PersonName.Create(command.FirstName, command.LastName),
    dateOfBirth: DateOfBirth.CreateOrNull(command.DateOfBirth, timeProvider),
    gender: Gender.ParseOrNull(command.Gender),
    email: Email.CreateOrNull(command.Email),
    registrationDate: timeProvider.GetUtcNow()
);
```

The same rule applies inside event handlers that build projections from cross-module events — the payload is untrusted, so reconstruct value objects via `Create` / `CreateOrNull`, not `new`.

**Rate Limiting**: An endpoint that makes the app send email or call the identity provider (signup, invitations), or that a caller could repeat at a cost, gets a limit.

- **A limit per client IP** goes on the endpoint itself: `.RequireClientRateLimit(permits, window)`. The API applies these limits first, so a request rejected by one never counts against the endpoint's policy.
- **Any other limit is a policy the module owns.** It is either per user (`RateLimitPartitions.PerUser`) or a cap across all clients (`RateLimitPartitions.AllClients`).
  - It lives next to the endpoint that uses it (`Signup/SignupRateLimit.cs`), or in the parent folder when several slices share it (`Invitations/InvitationRateLimit.cs`).
  - Its name starts with the module (`identity.signup`).
  - The module registers it in its `Add…Module()` with `.Configure<RateLimiterOptions>(…RateLimit.AddPolicy)`, and the endpoint opts in with `.RequireRateLimiting(…RateLimit.Policy)`.
- **An anonymous endpoint that needs no limit** says so with `.DisableRateLimiting()`. An architecture test fails an anonymous endpoint that does none of the three.

**Permission Auto-Discovery**: Permissions are auto-discovered by assembly scanning. Define permissions as `public static readonly Permission` fields on static classes ending with `Permissions`. Register via `.AddPermissions(assembly)` which also auto-discovers `IDefaultGrantPolicy` implementations via Scrutor.

**Error messages**: The message of a `DomainException` is what the user reads, so write it for them, without ids, permission names or other internal words. It uses the words of the pages: "customer", "staff member" (who provides the service), "team member" (everyone in the company). An exception that needs such details in the log keeps them in `Message` and overrides `UserMessage`, which is what the API answers (`NotFoundException`, `MissingPermissionException`). Refused requests (400, 404, 409) are logged at `Debug`, which is on only in Development. There, the answer to an unexpected error (500) also contains the exception.

**Error codes**: An error that a caller reacts to in particular gets an `ErrorCode`: `throw new ConflictException("…", code: InvitationErrorCodes.EmployeeAlreadyExists)`. Declare it as a `public static readonly ErrorCode` field on a static class ending with `ErrorCodes`, next to the feature that throws it. `.AddErrorCodes(assembly)` in the module's registration finds the codes and puts them on the `ErrorCode` list in the API contract, so a new code needs `/regenerate-api`.

**Sealed types**: A class or record is `sealed` until another type inherits from it. Test classes are the exception.

**One type per file**: A file holds one type and has its name. Its extensions and its factory, private helpers, and the cases of a union stay in the same file.

**Log messages**: A `[LoggerMessage]` method takes the `Guid` of an id (`companyId.Value`). The id itself is logged as `CompanyId { Value = … }`, and an id with its prefix can't be used in a SQL query.

### Naming Conventions

**Async suffix**: In async-only APIs, asynchronous behavior is implicit; the `Async` suffix is used only to disambiguate from synchronous alternatives: `CustomersRepository.GetRegistrationDates`, not `GetRegistrationDatesAsync`. Such an alternative exists for the names that Wolverine uses (`HandleAsync` / `Handle` of a handler, `LoadAsync` / `Load` of a middleware) and for an extension of a library type that has both versions of its methods (`LoadAsync` on an `IQueryable`, next to EF Core's `Load`). `IDbConnectionFactory.OpenConnectionAsync` keeps the suffix too, because it stands for ADO.NET's `OpenAsync`, next to `Open`. A name that a library expects, such as `InvokeAsync` of a middleware, stays as it is.

**Lambda parameters**: Use full, descriptive names — not one- or two-letter abbreviations. Prefer `appointment => appointment.Id` over `a => a.Id`, `customer => customer.Name` over `c => c.Name`. Applies especially to EF `IEntityTypeConfiguration`, LINQ chains, and converter lambdas. Exceptions: single-char names are fine when the lambda is purely structural and the identifier carries no domain meaning (e.g. `x => x` in a trivial selector), but default to the full name.

**Test methods**: Use `snake_case` with a `should_` or descriptive verb prefix that reads as a sentence describing the expected behavior. Test classes are non-sealed. Example:
```csharp
public class PermissionResolverTests
{
    [Fact]
    public void should_deny_permission_when_any_role_denies() { ... }

    [Fact]
    public void should_return_empty_when_no_roles() { ... }
}
```

### Tech Stack
- **Backend**: .NET 11, C# 15, EF Core 11, Wolverine 7.0, Dapper
- **Frontend**: React 19, TypeScript 7, Vite+ 1.10 (Vite 8, Oxlint, Oxfmt), Tailwind CSS 4, TanStack Query
- **Infrastructure**: SQL Server 2025, Keycloak, Mailpit (local dev); Azure Service Bus for production messaging

## Local Development Services

When running via Aspire:
- **SQL Server**: localhost:60740 (sa/Password1)
- **Keycloak**: https://localhost:8082 (admin/admin)
- **Mailpit SMTP**: localhost:1026, Web UI: http://localhost:8026
- **Frontend**: https://localhost:5173

Keycloak imports `appointme-realm.json` only into an empty volume. To apply a change to that file, run **Reset local
data** on `appointme-sql` in the Aspire dashboard (or `aspire resource appointme-sql reset-local-data`). It deletes the
database and all Keycloak data, so ask the user first.
