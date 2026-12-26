# AppointMe security audit — 2026-12-19

**Scope.** The whole repository at `9e6cbfc` (branch `feature/app-status`; `main` is `0763a1a`, release 1.4.0): the four modules, the API host, the SPA, `infra/`, the Cloudflare Worker, GitHub workflows, containers, configuration and the template package. Static review plus local tooling. **The deployed Devtest app was not probed.** File and line references point at the audited commit; fixes made since are listed under [Remediation](#remediation).

**Method.**
- Five independent reviewers each read one area: authentication and session; authorization and tenant isolation; input handling and data exposure; frontend; infrastructure, CI and supply chain. None was shown the 2026-07 report's conclusions.
- Every High and Medium finding was then re-read against the code. Three were also exercised:
  - the Keycloak search behaviour, in a throwaway Keycloak 26.8 container;
  - the logout/antiforgery interaction, with a throwaway test using the real `IAntiforgery` (deleted afterwards);
  - the scans below.
- Scans:
  - `dotnet list package --vulnerable --include-transitive` over 18 projects;
  - `npm audit` over 761 packages;
  - gitleaks over all 194 commits, run once with the repo's config and once with the default rules only.

**Severity** is rated for a production adopter running the template defaults. Where the Devtest demo differs, that is stated.

## Summary

| ID | Sev | Finding | Status |
|---|---|---|---|
| H-01 | **High** | Anonymous signup links a victim's email to the attacker's Keycloak account, so the attacker can accept the victim's invitations into other companies | Confirmed and reproduced; **fixed** |
| H-02 | **High** | A Manager can remove every Owner, including the primary owner, and so take over the company | Confirmed; **fixed** |
| M-01 | Medium | UI logout gets a 400 from the antiforgery middleware, so sessions can't be ended (regression) | Confirmed and reproduced; **fixed** |
| M-02 | Medium | Devtest: one anonymous click on demo login makes the visitor super-admin, with full Hangfire control | Confirmed (Devtest only); **fixed** |
| M-03 | Medium | No rate limiting: signup email bombing and account enumeration, invitation-resend loop, onboarding × demo seeding | Confirmed; **fixed** |
| M-04 | Medium | Statistics endpoints accept any date range, enough to exhaust memory or CPU; `/appointments` is unpaged | Confirmed; **fixed** |
| M-05 | Medium | Forwarded headers, now including Host, trusted from any peer; the origin is reachable directly | Confirmed (2026-07 M3, now wider); **fixed** in code, Devtest rollout pending |
| M-06 | Medium | SQL Server: public access plus the `0.0.0.0` rule, the app connects as server admin, no auditing | Confirmed (2026-07 M4); **fixed** in Bicep, Devtest rollout pending |
| M-07 | Medium | Every generated project ships the same Keycloak realm secrets, including a service account with `manage-users` | Confirmed (conditional); **fixed** |
| M-08 | Medium | Company membership is checked only when a handler opts in; a company-only endpoint handler would have none | Latent; **fixed** |
| M-09 | Medium | Release job packs the nupkg and then runs dependency code before publishing it | Plausible; **fixed** |
| L-01…L-18 | Low | Hardening; see below | |

Dependencies: no known vulnerabilities and no deprecated NuGet packages. Secrets: nothing beyond the deliberately allowlisted local-dev values. The real Devtest demo password `AppointMe1` is committed but too low-entropy for gitleaks to flag.

## Remediation
H-01, H-02, M-01 and most of M-02 were fixed on 2026-12-19, the day of the audit, then M-04, M-03 and M-05 in separate commits afterwards, M-08 on 2026-12-25, and M-06, M-07, M-09, L-03 and L-06 to L-09 on 2026-12-26. L-01 was fixed together with H-01. The redirect of signed-out API calls, a note under Info, was fixed on 2026-12-26 too. L-02, L-04, L-05, L-10 to L-15 and L-17 were fixed the same day; L-10 still has to be rolled out to Devtest. The rest of M-02 was closed that day as well. L-16 was closed without a code change, and L-18 because its branch was deleted. The other notes under Info were closed on 2026-12-26 too. What is left is the Devtest rollout of M-05, M-06 and L-10.

### H-01 — fixed
- Signup no longer writes a local user. It only creates the identity provider account. The local user is created at first sign-in from the token's claims (`UserIdentityRegistry.GetOrRegister`), as `docs/identity-resolution.md` already describes.
- `IIdentityProvider.TryCreateUserWithPasswordSetup` reports whether it created the account, and nothing looks an existing account up by email any more:
  - Keycloak returns `false` on a 409 instead of searching.
  - Entra only checks whether a user exists, and now escapes quotes in that OData filter (L-01).
- For an email that already has an account, signup returns 409 `email_already_exists`. The signup form already handles that code ("This email is already registered"). Invitations still accept an existing account.
- Tests: `SignupCommandHandlerTests`, 2 unit tests with a fake provider.
- Verified on the running stack with the attack from this report:

  | Step | Result |
  |---|---|
  | Anonymous signup with the email of an invited user | 409 `email_already_exists`; no local user written |
  | Attacker signs in to their own `0bob@…` account | their local user holds their own email; no pending invitations |
  | Signup with a new email | 200; Keycloak account with verify-email and set-password actions; "Verify email" delivered |
  | Second signup with that email | 409 |

- Not done:
  - No unique index on `Users.Email`. Existing databases need a clean-up first: on Devtest, every Entra signup left a second row with the same email (L-01). Since only sign-in writes users now, from the token's email, it's defence in depth.
  - Rows already created through this hole are not found or removed. On Keycloak, a local user whose stored email differs from its Keycloak account's email is a candidate.
  - Signup now tells an existing email apart (409) on purpose. Keycloak's own registration page already does. The M-03 enumeration note is about the old 500.
- Found while verifying: Keycloak 26.8, which Aspire.Hosting.Keycloak 17 has used since 2026-12-12, accepts admin API tokens only with the `kc-admin-api` client scope. `appointme-realm.json` doesn't give `appointme-api` that scope, so its admin calls get 401. Local signup and invitations have failed ever since, and so would they in every newly generated project.
  - Fixed in the realm file. It now defines the `kc-admin-api` scope (as Keycloak 26.8 creates it) and makes it a default scope of `appointme-api`. A bare reference isn't enough: on import, Keycloak drops it ("Referenced client scope 'kc-admin-api' doesn't exist"), because it creates its own copy of the scope only after the clients.
  - Checked in fresh Keycloak 26.8 containers. With the old file, `appointme-api` gets 401 from the admin API. With the new one, it gets 200, creating a user returns 201, and a duplicate returns 409.
  - A Keycloak whose volume already holds the realm doesn't re-import it. On such a container, add the scope to `appointme-api` by hand, or delete the `AppointMe-Keycloak` volume.

### H-02 — fixed
- `Employee.Delete(lockedRoles, canManageSystemRoles)` (`Employees/DeleteEmployee/DeleteEmployee.cs`) mirrors `UpdateRoles`:
  - it refuses a member holding a locked role (the primary owner), whoever asks;
  - it refuses a member holding a system role (Owner) unless the caller has `employees:manage_owners`.
- `DeleteEmployeeCommandHandler` loads the company to get `LockedRolesFor`.
- On the Team page, Remove and row selection are disabled for those members, with the reason in a tooltip (`app/team/removal.ts`).
- Tests: `DeleteEmployeeTests`, 4 domain tests.
- Verified on the running stack with `DELETE /api/v1/employees/{id}`:

  | Caller → target | Result |
  |---|---|
  | Manager → Owner | 400 "Members with the Owner role can only be removed by an owner." |
  | Manager → primary owner | 400 |
  | Owner → primary owner | 400 |
  | Primary owner → self | 400 (as before) |
  | Primary owner → Owner | 200 |
  | Primary owner → Manager | 200 |

  Signed in as the Manager in the browser, Remove was disabled on both owners' rows, with "Only an owner can remove another owner" and "The company's primary owner can't be removed".
- Remaining: the error code `system_role_not_assignable` doesn't reach the HTTP response, because `ValidationExceptionHandler` returns only the message.

### M-01 — fixed
- Logout is now an ordinary API call instead of a form post:
  - `POST /api/v1/logout` signs out and returns `{ redirectUrl }`, the IdP end-session URL, instead of a 302 to it.
  - The sidebar calls it through the generated `useLogout` hook, so axios sends the `X-XSRF-TOKEN` header like any other mutation. It then navigates to `redirectUrl`. `lib/logout.ts` is gone.
  - Because no form posts to the IdP any more, the CSP `form-action` problem noted under L-05 goes away.
- Demo login now stores the ID token in the auth cookie, as the OIDC sign-in does. Before, logout from a demo session reached Keycloak without `id_token_hint` and stopped on "Missing parameters: id_token_hint".
- Verified in the browser, after both a Keycloak form sign-in and a demo login:
  - `POST /api/v1/logout` returned 200 and cleared the auth cookies.
  - The Keycloak end-session URL carried `id_token_hint` and returned 302 to `/signout-callback-oidc`, then back to the app, which asked for sign-in again.
- Remaining: no committed test exercises logout with the real `IAntiforgery`; the reproduction test was a throwaway.

### M-02 — fixed
- Outside Development, the Hangfire dashboard is read-only for the public demo account (`Hangfire/HangfireDashboardAccess.cs`, wired through `IsReadOnlyFunc`).
  - Other super-admins keep full control.
  - When a demo account is public, a principal with no email claim also gets read-only.
- The demo login no longer replaces a session. `GET /login/demo` sends somebody who is already signed in to the app with their own account. Before, a link on another site could move them into the public demo account, where anything they entered was visible to everyone.
- Tests: `HangfireDashboardAccessTests`, 5 unit tests, and `DemoLoginEndpointTests`, 2 unit tests.
- Verified in a browser, on a local copy running outside Development with Keycloak:

  | Step | Before | Now |
  |---|---|---|
  | A signed-in user clicks a demo login link on another site | moved into the demo account | keeps their own account |
  | A signed-out visitor clicks it | demo account | demo account |
  | The demo user signs out | back to the sign-in page | back to the sign-in page |
  | The demo user opens `/admin/jobs` | no trigger or delete buttons; a trigger request gets 401 | the same |

- Accepted, because the demo is there for people to try:
  - The demo user stays a super-admin on Devtest, so visitors can read the dashboard. Super-admin opens nothing else; anything added behind it later is public on Devtest too.
  - The Devtest demo password stays in the repository, so people can sign in with it themselves.
  - The demo login stays a GET, so one link starts the demo. A link can still sign a signed-out visitor in to the demo account.

### M-04 — fixed
- A statistics period may cover at most about 400 buckets, so its longest length depends on the bucket size: 400 days for daily buckets (a little over a year), 2,800 days for weekly ones and 12,400 days for monthly ones. The dashboard's longest preset is a year of months.
  - `StatsBucket.MaxPeriod` holds the limit. `DateTimeOffsetPeriod.Create(start, end, maxLength)` checks it.
  - Both stats requests (`/booking/dashboard/stats`, `/crm/dashboard/new-customers`) apply it to the period and to the comparison period.
  - A longer period gets 400 "The period can't be longer than N days."
- `GET /appointments` stays unpaged, but its range is capped at 62 days; the calendar's month view asks for six weeks. The check moved from the handler into `GetAppointmentsRequest.ToQuery`, where the stats requests build their periods.
- The dashboard's minute counters (booked and capacity, in total and per provider) are now `long`. In the OpenAPI document they are `int64`; the generated TypeScript type is still `number`.
- Tests: the period factory (2), both stats requests (4 and 1) and the appointments request (2).
- Verified against the running API, signed in as the demo owner:
  - The dashboard's largest request (this year in months, with comparison), a 2028 leap year of days, 20 years of monthly new customers and the calendar's six weeks all returned 200.
  - These returned 400: two years of days (stats and new customers), the report's `0001`–`9999` request, a one-week period with a two-year daily comparison, and a year of appointments.
- Not changed: peak hours returns a fixed 7 × 24 grid, so it has no buckets to cap. Its cost grows only with the appointments the company actually has.

### M-03 — fixed
- ASP.NET Core rate limiting (`AppointMe.Api/RateLimiting`), with fixed one-hour windows. A rejected request gets 429 with `Retry-After` and "Too many requests. Try again in N minutes."

  | Endpoint | Limit |
  |---|---|
  | `POST /signup` | 10 per client IP, and 100 across all clients |
  | `GET /login/demo` | 60 per client IP |
  | `POST /invitations`, `POST /invitations/{id}/resend` | 30 per user, shared |
  | `POST /onboarding` | 5 per user |

  - A per-client-IP limit is declared on the endpoint with `RequireClientRateLimit`. Every other limit is a policy the module defines next to its endpoint and registers in its `Add…Module()`; the API holds no module's limits. The general parts (`ClientRateLimit`, `RateLimitPartitions`) are in `AppointMe.Shared/Endpoints`.
  - An architecture test requires every anonymous endpoint to call `RequireClientRateLimit`, `RequireRateLimiting` or `DisableRateLimiting`, so a new public endpoint can't ship without a decision. `/me` (called on every page load) and `/login` (a redirect to the identity provider) opt out.
  - **Per-IP limits run first.** The API applies every endpoint's per-IP limit as its global limiter, which ASP.NET Core runs before the endpoint's policy. So a signup rejected per IP never counts against the cap across all clients; the reverse order would let one client use up everyone's signups.
  - **The per-IP limits are only as good as the client IP.** Until M-05 was fixed, a client could choose its IP with one header. That is why signup also has the cap across all clients; the per-user limits don't depend on the IP.
  - Every demo visitor signs in as the same user, so on Devtest the per-user limits apply to all demo visitors together.
- **Resend cooldown.** `EmployeeInvitation.LastSentAt` is set on invite and on resend, with migration `AddInvitationLastSentAt`, which sets it to `InvitedAt` for existing rows. A resend within a minute gets 400 `invitation_sent_recently`.
- `ValidationExceptionHandler` now returns the exception's `code`, as `ConflictExceptionHandler` already did. This fixes the H-02 leftover, and the signup form's `invalid_email_for_idp` branch (Entra) now works; before, it never saw a code.
- Frontend:
  - Resend shows the API's message in a toast when the request is refused. Before, an expired invitation, or now a cooldown or rate limit, showed nothing.
  - The signup, invite and onboarding forms show the API's "Try again in N minutes" on a 429, instead of "Something went wrong".
- Kept as is, by decision:
  - Signup still answers 409 for a registered email (enumeration), now behind the per-IP limit and the cap.
  - Turnstile is not added: it would tie the template to Cloudflare.
- Tests:
  - the resend cooldown (3);
  - the partitions: per user, and per endpoint and client IP (5);
  - the validation error code (2).
  - anonymous endpoints choose a rate limit (architecture test).
- Verified against the running API with a throwaway script:

  | Request | Result |
  |---|---|
  | One IP, 50 signups | 10 passed, 40 got 429 |
  | 91 signups from new IPs | 90 passed, then 429 at the cap; the rejected requests above didn't count against it |
  | Demo login from one IP | 60 passed, then 429 |
  | Invite, then 30 resends | The first resend got 400 `invitation_sent_recently`; the 31st request overall got 429 |
  | Invite as the same user from another IP | 429 (the user's budget is shared) |
  | Onboarding | 5 passed, then 429 |

  In the browser, Resend showed the cooldown message, and the signup form showed "Too many requests. Try again in 60 minutes." Test data was removed afterwards.

### M-05 — fixed in code; Devtest rollout pending
- **Read once.** Bicep no longer sets `ASPNETCORE_FORWARDEDHEADERS_ENABLED`, so only the app's own middleware (`AppointMe.Api/ForwardedHeaders`) reads the headers. It takes the last `X-Forwarded-For` and `X-Forwarded-Proto` values, the ones App Service's front end added. App Service can't be reached except through that front end, so those values can't be forged.
- **Only the public host.** `X-Original-Host` is still honoured, but `ForwardedHeadersOptions.AllowedHosts` now holds only the host of `Frontend:BaseUrl`. A forged host is ignored, and the most a caller can claim is the real public host.
- `infra/README.md` ("Behind a proxy") states the contract: one proxy that appends the client's address, nothing reaching the app except through it, and `ASPNETCORE_FORWARDEDHEADERS_ENABLED` not set.
- Tests (3): the last `X-Forwarded-For` value counts, the public host is taken, a foreign host is ignored.
- Verified on the local API:
  - Twelve signups with a changing forged first `X-Forwarded-For` value got 10×400 then 429, and a different last value started a new budget.
  - The login `redirect_uri` used the public host from `X-Original-Host`, and stayed on the request's own host for `evil.example` in `X-Original-Host` or `X-Forwarded-Host`.
- **Still open: the Worker shares one IP.** App Service appends the Worker's address, so every visitor behind it arrives with Cloudflare's IP and they share the per-IP limits.
- **Still to do:**
  - Deploy, and delete `ASPNETCORE_FORWARDEDHEADERS_ENABLED` from the running App Service; Bicep only drops it on the next provisioning.
  - Decide Devtest's hosting: B1 with the custom domain on App Service, or no custom domain.
  - Then check the client IP Devtest sees, and decide on the signup cap across all clients (M-03): remove it, or make it a setting.
  - L-16 (`AllowedHosts: "*"`) is unchanged; the forwarded host now has its own allow-list.

### M-06 — fixed in Bicep; Devtest rollout pending
- **No password.** The app signs in with its managed identity (`Microsoft.Data.SqlClient.Extensions.Azure`), and a new server accepts only Microsoft Entra sign-ins. The SQL admin login and its password are gone from the Bicep.
- **Fewer rights.** The app's database user can read, write and change tables and run procedures in its own database, and nothing else on the server. `infra/README.md` creates it.
- **Smaller firewall.** `modules/sql-firewall.bicep` allows the app's outbound addresses instead of all of Azure. Other App Service customers can share those addresses; only a private endpoint (B1 and above) closes the server.
- **Audit log.** Sign-ins and changes to users, rights and tables go to Log Analytics. Queries don't, because they would carry customer data into the logs.
- Test (1): `DatabaseSignInTests`, the package that provides the sign-in is there.
- Verified on SQL Server: with those rights the app gives the same results as with `db_owner`, and can't create logins, reach other databases or raise its own rights.
- **Still to do:** roll it out on Devtest, in the order `infra/README.md` gives ("Moving an existing environment off the SQL password"). Neither the sign-in nor the new Bicep has run on Azure yet.
- Not done:
  - No separate identity for migrations. The app migrates at startup, so its user can change tables.
  - No Microsoft Defender for SQL, which costs extra. The audit log shows who did what, but nothing raises an alert on an SQL injection.

### M-07 — fixed
- **Secrets per project.** `dotnet new appointme` generates the three Keycloak client secrets and the AppHost's `UserSecretsId` (`secret*` symbols and `guids` in `.template.config/template.json`). The realm file, the app settings and the gitleaks list get the same values.
- **Passwords only from the demo client.** The demo login has its own client, `appointme-demo`, with its own secret (`Demo:Keycloak`). Password grant is off for `appointme-frontend`, `appointme-api` and Keycloak's built-in `admin-cli`, which this finding missed: it is public, so it allowed the same guessing.
- **The sign-in client is confidential.** `appointme-frontend` was public, so the secret in the app settings did nothing. It now needs the secret and S256 PKCE.
- **Exact addresses.** Sign-in returns only to `/signin-oidc`, logout only to `/signout-callback-oidc`. `appointme-api` can no longer sign anyone in; it keeps the two `/auth/login` addresses that the links in its emails lead to.
- **Brute-force protection** is on, with Keycloak's default limits.
- `infra/README.md`, `README.md` and the generated README say never to import the realm into a Keycloak that others can reach.
- Tests: `RealmTests` (5): the secrets match the settings, only the demo client accepts passwords, no wildcard addresses. The template smoke test fails if an upstream secret reaches a generated project.
- Verified with the old and the new realm in Keycloak 26.8, and the new one in 26.6 (Compose):

  | Attempt | Old realm | New realm |
  |---|---|---|
  | Password grant without a secret (`appointme-frontend`, `admin-cli`) | token | refused |
  | Sign-in without PKCE, or back to any path | login form | refused |
  | Right password after 40 wrong ones | token | refused for now |

  With the real app: form sign-in, demo login, logout from both, and sign-up through the email link to the first sign-in all work.
- **Existing local Keycloak:** a volume that already holds the realm keeps the old one. Everything works there except the demo login, which needs the new client: add it by hand, or start with a new `AppointMe-Keycloak` volume.
- Not done:
  - The demo user's password still follows from the project's name, and the SQL password is the same everywhere. Both protect only local containers.
  - The realm still has a Google sign-in with the upstream project's Google client ID and no secret, so "Continue with Google" can't work in a generated project.

### M-08 — fixed
- **Every handler checks membership.** `PrincipalPolicy` loads the principal for every handler, whatever the handler takes. When there is a company, a caller who is neither a member of it nor the system gets 403.
- **A request says which company it is for.** The `X-Company-Id` header names it, and an endpoint that needs none declares `.WithoutCompany()`. If neither says so, the command or query is refused with 403 before its handler runs.
- **The company travels on the message.** `CompanyResolutionMiddleware` puts it on the messages of the request, and what a handler sends inherits it, events included. "Needs no company" has its own value, so a forgotten company can't pass for it.
- **There is no company outside a handler.** The query filters of a `DbContext` take it from the message that the handler runs for. An endpoint that queries a `DbContext` itself, without the bus, gets 403 instead of the header's company.
- **Work without a user says so.** Jobs and the demo-seeding saga send their messages with `InvokeAsSystem` or `AsSystem`, and events that aggregates raise are sent as the system. Architecture tests allow that only in code without a user, and keep endpoints from sending events.
- **Only the system uses the queue.** The queue keeps a message's company but not its user, so a user's command that would go there is refused where it is sent (`QueuedMessageRule`).
- Tests:
  - `PrincipalBehaviorTests` (4), `PrincipalAuthorizationExtensionsTests` (5 of 9) and `PrincipalResolverTests` (2): who may act for a company.
  - `CompanyResolutionMiddlewareTests` (4), `MessageCompanyExtensionsTests` (5), `CompanyResolutionExtensionsTests` (3) and `HeaderCompanyDetectionTests` (2): which company, and the refusal when nobody said.
  - `CrmDbContextTests` (1), `BookingDbContextTests` (3) and `OrganizationsDbContextTests` (4): the company filter follows the message.
  - `QueryFilterTests` (2, architecture): every entity with a company has that filter.
  - `IdentityBehaviorTests` (2), `MessageBusExtensionsTests` (2), `CascadingMessageExtensionsTests` (5) and `QueuedMessageRuleTests` (4): running as the system, and what can go on the queue.
  - `MessagingTests` (4, architecture): who may send as the system, no events from endpoints, and every handler policy and envelope rule is registered.
- Verified with throwaway tests, through the real app and SQL Server:
  - A signed-in user asked for another company's customer count through an endpoint whose handler takes only `CompanyId`, and through one that queries the `DbContext` itself. Both returned the count before the fix, and 403 after it.
  - The app's own requests, the five recurring jobs and demo seeding (150 customers, 450 appointments) gave the same results as before.
- **Still open:**
  - An endpoint or a handler that uses `IgnoreQueryFilters` or its own SQL still has to check the company itself.
  - On Azure Service Bus, whoever can write to the queues can name any company and act as the system.
- **At the next deploy:** messages already in the queue that name no company are refused once and end up in the dead letters.

### M-09 — fixed
- **Packing has its own job.** `pack` in `.github/workflows/template.yml` makes the nupkg and its SHA-256. It restores no packages and uses no cache, so only the .NET SDK and GitHub's own actions run there.
- **`verify` tests that file.** `templates/smoke-test.sh` takes a finished package through `NUPKG`, and still packs its own in a local run.
- **`publish` checks the hash** that `pack` reported before it asks for the nuget.org key. The hash travels as a job output, which `verify` can't change.
- The smoke test installs npm packages with `--ignore-scripts`.
- Verified by running the workflow's own scripts: an untouched package passes; a changed one, a missing hash, a wrong tag and a second package are refused.
- **Not yet run on GitHub:** `pack` and `verify` run with the next push or PR, `publish` only with the next release tag.
- The actions were still pinned by tag here; L-11 pinned them by SHA.

### L-02 — fixed
- **The app requires a verified email address.** `HttpIdentityResolver` refuses a sign-in whose token doesn't say `email_verified: true`, with a 403. It runs for every request of a signed-in user, so it also stops accounts from before this fix.
- **Entra's tokens don't have that claim.** External ID creates an account only with a verified address, so our Entra code adds it (`EntraExternalIdClaimsTransformer.cs`).
- **The login name is no longer used as the email address** when Entra sends none. `infra/README.md` says how to include the address in the token.
- Not done, on purpose: super-admins are still listed by email address, not by subject or role. That way they can be named before they have ever signed in, and the address has to be verified now.
- Verified against Keycloak with email verification turned off. Before the fix, a stranger could register somebody else's address, accept their invitation and read the company's data, or become super-admin. Now both get a 403, and the sign-in works once the address is confirmed.
- **Not tested with a real Entra tenant.** After the next Devtest deploy, check one normal sign-in.

### L-03 — fixed
- **Only Owners and Managers can invite people or change roles.** `employees:invite` and `employees:update_roles` are fixed permissions now (`SystemPermission`): the permissions page doesn't offer them, and the API refuses to change them.
- **A saved change to a fixed permission is ignored** (`PermissionResolver.cs`), so a grant from before this fix no longer works.
- **Only an Owner can change their own roles** (`UpdateEmployeeRoles.cs`). A Manager needs another member to do it.
- **Unknown role names are refused** with a 400, and so is `null`. An unknown role that is already in the database is an error too.
- Not done, on purpose: roles are not compared by their permissions. Roles are different jobs, so a Manager may assign Staff even when Staff can do something that Managers can't. A Manager could therefore get such a permission through a second account of their own.

### L-04 — fixed
- **A permission change now reaches every node.** The node that handles `CompanyPermissionsChanged` broadcasts `ClearPermissionsCacheCommand` with Wolverine's `BroadcastToAllNodesAsync`, and each node clears its own cache. It doesn't need a broker: without one, the nodes talk to each other through the database.
- **A cached entry lives for 5 minutes instead of an hour**, because delivery to the other nodes isn't guaranteed.
- Accepted: a node can use the old permissions for up to 5 minutes if it misses the broadcast, or if the change lands while it is reading them from the database.
- Verified with two copies of the app on one database. Before the fix, the second copy still allowed a forbidden request after 25 seconds; now it refuses within about a second. **Not tested with Azure Service Bus.**

### L-05 — fixed
- **The content security policy is enforced** (`SecurityHeadersMiddleware.cs`). It also no longer allows fonts from `data:` addresses or a `<base>` tag, which nothing uses.
- **Zod doesn't try `eval` any more** (`configure-zod.ts`). It was the only thing of ours that the policy would have blocked.
- **`Cross-Origin-Opener-Policy: same-origin` is sent too.**
- Not done, on purpose: `Permissions-Policy`, because the app embeds nothing from other sites; and collecting violation reports, because that needs another public endpoint. Inline styles stay allowed for the charts.
- Verified in Chrome with the built frontend: every main page, Hangfire, sign-in and sign-out work without a violation. A planted script could run, load code from another site and send data there with `fetch` before; now all of that is blocked. A policy doesn't stop everything: a script that did run could still send the browser to another address.
- **Not checked on Devtest.** If Cloudflare adds its analytics script to the page, the policy blocks that script.

### L-06 — fixed
- **Switching company forgets the previous company's answers** (`current-company-context.tsx`). Only the signed-in user stays cached. Every page also starts afresh, so page numbers, ticked rows and open dialogs don't carry over.
- **It was worse than described:** the previous company's customers stayed on screen for good when the new company refused the request, or when the previous company's answer was still on its way during the switch.
- Verified in a browser with two companies and delayed answers, before and after the fix. The frontend has no automated tests.

### L-07 — fixed
- **The generated API client encodes every id in an address** (`urlEncodeParameters` in `orval.config.ts`), so new endpoints are covered too. `../login/demo` now stays inside `/api/v1/customers/…` and gets a 404.
- Verified in a browser, with the app served as when it's deployed. Before the fix, the link from this report with a `/` at the end replaced the session; now it shows "not found".

### L-08 — fixed
- **The CSRF token only goes to our own origin.** `withXSRFToken: true` is gone from `lib/axios.ts`, and without it axios checks the origin itself.
- Verified in a browser, before and after the fix: saving and signing out still work, and a call to another origin no longer carries the token.

### L-09 — fixed
- **An unknown `/api` address gets a 404** instead of `index.html` with a 200 (`Frontend/FrontendExtensions.cs`). A signed-out caller is asked to sign in, as for any other API address. `/customers/abc` in the browser now shows "not found"; before, it showed an empty customer profile.
- **Files in `/assets` are cached for a year** as `immutable`, and other static files get `no-cache` (same file).
- **The missing cache headers were partly wrong in this report.** Over HTTPS, pages and API answers to a GET already had `no-cache, no-store`, because `AntiforgeryMiddleware` issues a token with them. Only a direct request for `/index.html` had no header.
- A known address called with the wrong method now also gets a 404; before, it was a 405.

### Signed-out API calls (Info) — fixed
- **A signed-out caller of `/api` gets a 401** instead of a redirect to the identity provider (`DisableCookieRedirect` on the API group and on the fallback for unknown addresses). The frontend already opens the login page on a 401, but it never got one.
- **What people saw when their session ended:** "Network Error" and an empty table, with no way to sign in except reloading the page.
- The Hangfire page still redirects to sign-in, now through `/api/v1/login`.
- Verified in a browser: the session ends, the next click opens the sign-in page, and signing in leads back to the app.

### L-10 — fixed in Bicep and code; Devtest rollout pending
- **The app's cookie keys are encrypted** with a key in Key Vault (`DataProtectionExtensions.cs`). The app reaches the key and the file with its managed identity, so the `DataProtectionStorage` secret is gone.
- **The storage account no longer accepts its account key** (`allowSharedKeyAccess: false`). The app has a role on the one container it uses, and on the one key that encrypts the file.
- **The keys start afresh, in a new file.** The unencrypted keys in the old one stop working, and everyone signs in again once.
- **Kudu and FTP accept no password.** Deployments don't use one.
- **The fallback to local keys was not silent:** ASP.NET Core logs a warning when it keeps keys in the container, and another one when they aren't encrypted. Now an incomplete setting stops the app at startup.
- **The setup guide lacked the Microsoft Graph permissions** that the app needs to invite people. They are in `infra/README.md`.
- Not done, on purpose:
  - Purge protection is off. It can't be turned off again, and a deleted environment couldn't be set up under the same name for 7 days. Everything in the vault can be recreated.
  - Key Vault has a public address. Closing it needs a private network, which the free plan doesn't have. Access needs a role either way.
  - Sign-in and invitations share one client secret. Both belong to the same Entra app, so a second secret would have the same rights. Two Entra apps would help little, because our app would hold both secrets.
- Verified with the app in a container, a storage emulator and a stand-in for Key Vault and the managed identity: the stored key is encrypted, and a cookie still works after a restart. While its rights are missing, the app answers with a 500, and it recovers without a restart. The roles and settings themselves can only be tested on Azure.

### L-11 — fixed
- **Every action is pinned to a commit**, with its version in a comment that Dependabot updates too.
- **Only the deploy job can request the Azure token.** `id-token: write` moved from the whole `devtest.yml` to `deploy-devtest`.
- **No checkout keeps its token** (`persist-credentials: false`).
- **CodeQL also scans the workflows** (language `actions`).
- **GitHub settings changed on 2026-12-26:**
  - Nobody can move or delete a `v*` tag.
  - Publishing to nuget.org waits for approval (`nuget` environment). Devtest deploys without one, because it's only a demo.
  - The default workflow token is read-only and can't approve pull requests.
  - Secret scanning, push protection and Dependabot security updates are on. They were off, which this report had missed.
  - Only pinned actions are allowed; a workflow with an unpinned one fails.
- **Already in place:** only `v*` tags can deploy to `nuget`, and only `main` and `v*` tags to `devtest`.
- Verified on GitHub: all four workflows pass on `main`, and the first CodeQL scan of the workflows has no findings. The deploy and publish jobs only run with a release or a manual deploy, so they haven't run yet.

### L-12 — fixed
- **The gitleaks exceptions match the whole secret now**, not the text around it (`.gitleaks.toml`). Before, a real key was missed when its setting's name contained `Password1` or `SAS_KEY_VALUE`, or when the key contained one of the local secrets.
- **The exceptions for `Password1` and `SAS_KEY_VALUE` are gone.** gitleaks doesn't report those values anyway.
- **This report was wrong about `Password123!`:** gitleaks doesn't report such weak passwords, with or without the exception.
- **The scanner's download is checked** against its published SHA-256.
- Not done, on purpose: no `CODEOWNERS` on `.gitleaks.toml`. `main` has no protection rule, so it would block nothing. GitHub's own secret scanning, on since L-11, doesn't use this file.
- Verified with the same gitleaks version on planted keys, before and after, and on the whole history: no findings.

### L-13 — fixed
- **`compose.yaml` opens its ports on `127.0.0.1` only.** Aspire already did.
- **`.dockerignore` leaves local files out**, including the exported dev certificate with its private key. For `.env` files it only skips the local ones (`.env*.local`), not `.env.*` as suggested below: `.env.development` is in git, and an image build may need a `.env.production`.
- **Found on the way:** `compose.yaml` still used Keycloak 26.6 while Aspire had moved to 26.8. Both use 26.8 now.
- Not done, on purpose: base images are not pinned by digest. Microsoft puts the monthly security fixes behind tags such as `aspnet:11.0`, and every release picks them up. Pinned, an image would stay old until somebody merges an update. So Dependabot doesn't watch them either.
- Verified with a copy of the Compose services: the ports answer on this machine and not on its network address, and `appointme-api` can use the admin API after an update from 26.6. An image build gets the same files from git as before.

### L-14 — fixed
- **An appointment lasts 24 hours at most** (`Appointment.MaxDuration`), when it's scheduled and when it's rescheduled. A longer one gets a 400.
- **The dashboard's counters didn't overflow any more:** M-04 had made them `long`. A very long appointment still made the booked time meaningless.
- Not done, on purpose:
  - Appointments in the past are allowed, because people enter a walk-in or a forgotten visit afterwards.
  - Overlapping appointments of one provider are allowed. Some businesses want them, such as for group sessions, and the demo data has them. A rule against them would also have to handle two people booking the same slot at once.
- Verified against a running API: exactly 24 hours is accepted, one second more is refused, and a refused change leaves the appointment as it was.

### L-15 — fixed
- **Refused requests are no longer logged as errors.** The handlers for 400, 404 and 409 log at `Debug`, which is off by default. A refused access (403) is still a warning, and an unexpected failure (500) is still an error.
- **Wolverine logged each of them as an error too**, which this report had missed. Its failure level is `Debug` now (`MessageFailureLogLevel`), because the failure is logged where it ends up: by the API's error handler, by Hangfire for a job, or by Wolverine when a queued message goes to the error queue. A failed attempt that succeeds on a retry is no longer visible.
- **A huge page number returns an empty page** instead of a 500. `PaginationFilter` limits the page to 21,474,836, the last one whose offset fits an `int`.
- Not done, on purpose:
  - `RecordException` stays on. The same SQL error text is in the error log, where it's needed to find the cause, so switching it off would remove only one of several copies.
  - `/health` still asks the database on every request. That took about 1 ms, less than the anonymous `/api/v1/me`.
- Verified against a running API with a table missing: the failed request, the failed queued message and the failed job were all logged with their exception.

### L-16 — closed, no code change
- **`AllowedHosts` stays `*`.** A forged host name does no harm: Keycloak refuses it as a return address, the redirect from http to https only reaches whoever sent it, and the links in emails use `Frontend:BaseUrl`. An attacker can't make somebody else's browser send one.
- **A strict list would break things.** With only the public name allowed, the app refuses every request from the Cloudflare Worker, which calls it by its `azurewebsites.net` name, and a health check that calls it by IP address.
- **`infra/README.md` says when the list is needed:** when the proxy in front of the app passes on any host name. App Service only passes on the app's own.
- Verified against a running API, with both settings.

### L-17 — fixed
- **Cloudflare's cache file is out of git**, and `.wrangler/` is ignored. An old design document in `docs/superpowers` had the same account id and email address; they are gone from there too.
- **Both values stay in the git history**, on purpose. They have been public since August, and removing them would change every commit and release tag. An account id is not a credential.
- **The Worker's origin is a setting in `wrangler.jsonc`** (`ORIGIN_HOST`), next to the route. The public host comes from the request, so there is nothing to edit in `index.js`.
- **The template case was different from what this report says.** A generated project didn't get our origin but a renamed one, such as `app-contoso-booking-devtest-ze5tkm.azurewebsites.net`, which nobody owns and anybody could register. It gets `your-app-service.example` now, and the smoke test checks that.
- **The root `.gitignore` has `.claude/settings.local.json`.**
- Verified by running the old and the new Worker code on the same requests: both send on the same address, headers and body. The live Worker changes only with the next `wrangler deploy`.

### L-18 — closed, branch deleted
- The finding was only about unfinished work on `feature/app-status`, which was never merged. `main` has none of that code.

### Other notes (Info) — closed
- **Search finds `%`, `_` and `[` as ordinary characters** (`SqlBuilderExtensions.WhereSearch`). Before, `%` and `_` matched every customer and team member, and `[` matched none.
- **The email address is no longer in the page address after sign-up.** The verify-email page gets it from the browser's navigation state, so it can't end up in server logs. It survives a reload; opened directly, the page leaves the address out.
- **Projection updates in Booking still don't compare the company**, on purpose. The ids are GUIDs that the server generates, so an id can't belong to two companies.
- Verified with the app in a browser and against SQL Server.

---

## High

### H-01 — Anonymous signup links a victim's email to the attacker's Keycloak account
Three of the five reviewers found this independently.

**Evidence**
- `Identity/AppointMe.Identity/Signup/SignupEndpoint.cs:11` is `AllowAnonymous`.
- On a 409 (the email already exists), `Identity/AppointMe.Identity/Keycloak/KeycloakIdentityProvider.cs:49-56` calls `GetUsersAsync(realm, email: email)` without `exact: true` and takes `FirstOrDefault()`. `ResendInvitationEmail` at line 66 does pass `exact: true`.
- `SignupCommandHandler.cs:26-41` saves a `User` that pairs the returned provider ID with the email from the request.
- `Users.Email` has no unique index; only `IdentityProviderUserId` is unique (`UserTypeConfiguration.cs:26`).
- `UserIdentityRegistry.cs:15-22` finds the row by token subject but returns the **stored** email.
- That stored email decides:
  - pending invitations (`GetPendingInvitationsQueryHandler.cs:22`);
  - invitation acceptance (`AcceptInvitationCommandHandler.cs:18`);
  - super-admin (`SuperAdminAuthorizationHandler.cs:16`).
- Every invited email exists in Keycloak, because `EmployeeInvitedHandler` creates the account at invite time.

**Reproduced.** In Keycloak 26.8, with `bob@corp.com` and `0bob@corp.com.evil.io` both present:
- `GET /users?email=bob@corp.com` returned `0bob@corp.com.evil.io` first: a substring match, ordered by username.
- With `&exact=true`, it returned only bob.

**Attack**
1. Company X invites `bob@corp.com`.
2. The attacker gets a Keycloak account `0bob@corp.com.evil.io` and verifies it on their own domain. Two ways:
   - self-registration, which the template realm allows (`registrationAllowed: true`);
   - inviting that address from a company they created after an anonymous signup.

   They don't touch the API, so no local row exists for that account yet.
3. `POST /api/v1/signup {"name":"x","email":"bob@corp.com"}`: Keycloak returns 409, and the attacker's ID is saved with `Email = bob@corp.com`.
4. The attacker logs in, calls `GET /invitations/pending`, then `POST /invitations/{id}/accept`. They are now an employee of Company X with the invited roles, which can include Owner. If bob's address is listed in `Authentication:SuperAdmins`, they also pass the super-admin check.

**Lesser variants**
- Any visitor can create the local row early for an invited user who hasn't logged in yet, and choose the display name.
- Signing up with an already-registered email returns 500 (unique-index violation) instead of 200, which reveals which emails have accounts.

**Scope**
- Keycloak is the template's default provider.
- Devtest runs Entra: logins key on `sub` while signup stores the Graph object ID, so signup rows go unused (see L-01).

**Fix**
- Signup must never adopt an existing IdP account. On 409, return the same 200 and write no local row.
- Better still, drop the local insert from signup and let `GetOrRegister` create the row from verified token claims at first login.
- Use `exact: true` and check that the returned user's email equals the requested one.
- Add a unique index on `Users.Email`.
- Match invitations on a verified token email (see L-02).

### H-02 — A Manager can remove Owners, including the primary owner
**Evidence**
- `Organizations/.../Employees/DeleteEmployee/DeleteEmployeeCommandHandler.cs:11-19` checks only `employees:remove` and "not yourself".
- `Manager` holds `employees:remove` by default (`EmployeeRolesGrants.cs:16-21`).
- The role-update path does enforce `LockedRolesFor` and `canManageSystemRoles` (`UpdateEmployeeRolesCommandHandler.cs:20-23`). This is the same class of bug as the fixed 2026-07 H1, reached through a different endpoint.

**Attack**
1. The Manager calls `GET /api/v1/team` and reads the Owners' employee IDs.
2. They call `DELETE /api/v1/employees/{ownerId}` for each Owner.
3. Each removed Owner's next request fails in `UserPrincipalFactory` with 403, because soft-deleted rows are filtered out.
4. Only Owners can grant Owner, and `AssignPrimaryOwner` refuses a second assignment. Recovering needs direct database access.

A non-primary Owner can also remove the primary owner. The UI offers the action (`actions-cell.tsx:129` disables only the current user's row).

**Fix**
- Add a `Delete(lockedRoles, canManageSystemRoles)` domain operation that mirrors `UpdateRoles`. It should refuse when the target is the primary owner, and refuse when the target holds a system role and the caller lacks `employees:manage_owners`.
- Add domain tests like the existing `UpdateEmployeeRolesTests`.
- Hide the action in the UI.

## Medium

### M-01 — UI logout fails with 400, so the session stays alive
**Evidence**
- `src/AppointMe.Frontend/src/lib/logout.ts:1-7` posts an empty form to `/api/v1/logout`.
- `src/AppointMe.Api/Antiforgery/AntiforgeryMiddleware.cs:35-46,60-61` validates every unsafe `/api` request that has no Bearer header. The form sends neither `X-XSRF-TOKEN` nor `__RequestVerificationToken`.

**Reproduced.** A throwaway test with the real `IAntiforgery`:
- the request as shipped got **400**;
- the same request with a hidden `__RequestVerificationToken` field got **302**.

**History.** `logout.ts` was changed to a POST on 2026-07-24 (`ebe8c7b`, the fix for the 2026-07 L3 finding). CSRF protection landed the next day (`1976483`). The existing tests use a fake `IAntiforgery`, so this path was never exercised.

**Impact.** On a shared machine, clicking Log out shows an error page. The 7-day sliding cookie and the IdP session both stay valid.

**Fix**
- Add a hidden `__RequestVerificationToken` input to the form, holding `decodeURIComponent` of the `XSRF-TOKEN` cookie.
- Keep an integration test that uses the real antiforgery service.
- When CSP is enforced (L-05), `form-action` must allow the IdP origin, because the logout response redirects there.

### M-02 — Devtest: anyone becomes super-admin through demo login
**Evidence**
- `appsettings.Devtest.json:15` sets `SuperAdmins: ["demo@appointme.dev"]`, and `:29-35` enables demo mode for that same user.
- `DemoLoginEndpoint.cs:23-26` exposes `GET /api/v1/login/demo` anonymously.
- `HangfireExtensions.cs:42-43`: the dashboard has no `IsReadOnlyFunc`.

**Impact.** Any visitor can trigger, delete or requeue jobs and read job failure details. For example, they can loop the demo top-up jobs until the 2 GB database fills, or delete the reconciliation jobs. This undoes the 2026-07 H2 fix for the live demo. `appsettings.Devtest.json` is excluded from the template package, so adopters are not affected. `appsettings.Development.json` does the same locally.

**Still open from 2026-07 M1:** demo login is a GET, which allows login CSRF, and the real Entra demo password is committed (`appsettings.Devtest.json:33`).

**Fix**
- Use a separate operator email for `SuperAdmins`, or have `SuperAdminAuthorizationHandler` reject identities whose authentication type is `DemoLogin`.
- Set `IsReadOnlyFunc` when demo mode is on.
- Make demo login a POST that carries the antiforgery token.

### M-03 — No rate limiting anywhere
There is no `AddRateLimiter` in `src`. Where it matters:
- **Signup** (anonymous) sends an IdP email to any address:
  - Keycloak sends verify and set-password mail.
  - Entra sends a Microsoft-branded B2B invitation and creates a guest user in the tenant.
- **Enumeration:** signup returns 200 for a new email and 500 for one that already has a local user (H-01).
- **Resend invitation:** `POST /invitations/{id}/resend` (`ResendInvitation.cs:9-21`) has no cooldown. Anyone can sign up, onboard a company and email-bomb any address from the product's domain.
- **Onboarding:** `POST /onboarding` has no per-user cap. With demo mode on, every company seeds about 150 customers and 450 appointments through a shared queue that processes one message at a time.
- **Demo login:** each anonymous `GET /login/demo` makes one to three outbound IdP calls, and the Keycloak provider builds a fresh `HttpClient` and token for every call.

**Fix**
- Per-IP limits on anonymous endpoints. Fix M-05 first, or `X-Forwarded-For` can be spoofed.
- Per-user and per-company limits on invite, resend and onboarding.
- A `LastSentAt` cooldown on invitations.
- Turnstile on signup; Cloudflare already fronts Devtest.
- Identical responses for new and existing emails.

### M-04 — Statistics endpoints accept any date range
**Evidence**
- `AppointMe.Shared/Domain/Common/DateTimeOffsetPeriod.cs:9-21` only checks UTC and start before end.
- `StatsBucketing.cs:17-42` walks every bucket in the range.
- `DashboardStatsCalculator.cs:93` and `NewCustomerStatsCalculator` materialize each bucket into a list.

**Attack.** Request `GET /api/v1/booking/dashboard/stats?from=0001-01-01T00:00:00Z&to=9999-12-30T00:00:00Z&bucket=day&…`, plus a compare period. That is about 3.65 million buckets per period, hundreds of MB of JSON. Any Owner can do it, and anyone can become one through signup and onboarding, or through demo login on Devtest.

**Related**
- `/crm/dashboard/new-customers` behaves the same way.
- `GET /appointments` returns every appointment in the requested range, unpaged (`AppointmentsRepository.cs:52-78`).
- Over long ranges, the int counters overflow (`DashboardStatsCalculator.cs:61-64`).

**Fix**
- Cap the range per bucket size: for example, day up to 1 year, week up to 5 years, month up to 20 years.
- Cap the `/appointments` range.
- Use `long` for the minute counters.

### M-05 — Forwarded headers trusted from any peer, now including Host (2026-07 M3, still open and wider)
**Evidence**
- `src/AppointMe.Api/Program.cs:75-84` honours `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Original-Host` as the forwarded host, and clears `KnownIPNetworks` and `KnownProxies`.
- `infra/modules/app-service.bicep:76-79` also sets `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. That adds a second forwarded-headers middleware, so the headers are processed twice.
- The azurewebsites origin has no access restrictions, and the Worker (`infra/cloudflare-worker/src/index.js`) adds no secret the origin could check.

**Attack.** Anyone can reach the origin directly with forged Host, client IP and scheme. Impact today is limited, because:
- links, redirects and emails come from `Frontend:BaseUrl`;
- the IdP rejects forged `redirect_uri` values;
- there is no IP-based control yet.

Any feature an adopter adds that builds URLs from `Request.Host` or limits by IP is silently forgeable. That includes the rate limiter M-03 needs.

**Fix**
- Set `ForwardedHeadersOptions.AllowedHosts` to the public hosts.
- Restrict `KnownIPNetworks` to Cloudflare's ranges, or add App Service access restrictions plus a Worker-set secret header.
- Keep only one of the app setting and the explicit `UseForwardedHeaders()`.

### M-06 — SQL Server reachable from all of Azure, and the app connects as server admin (2026-07 M4, still open)
**Evidence**
- `infra/modules/sql.bicep:34` sets `publicNetworkAccess: 'Enabled'`.
- `:53-60` adds the `0.0.0.0` firewall rule, which admits any Azure customer's IPs, not just yours.
- There is no Entra admin, no Entra-only authentication, no auditing and no Defender.
- The app's connection string uses the server admin login (`infra/README.md:112`).

**Impact.** Any future SQL injection gets server-admin rights, and nothing detects it.

**Fix**
- Entra-only authentication, with the App Service managed identity as a least-privilege contained user (a separate identity for migrations).
- Replace the firewall rule with the app's outbound IPs, or use a private endpoint on B1 and above.
- Send auditing to Log Analytics.

### M-07 — Every generated project ships the same Keycloak realm and secrets
**Evidence**
- `src/AppointMe.Aspire/appointme-realm.json`: the `appointme-api` service account holds `manage-users` (`:476-482`), and its secret is committed (`:689`).
- Password grant is enabled on `appointme-api` (`:701`) and on the public `appointme-frontend` client (`:784-786`).
- `bruteForceProtected: false` (`:38`).
- PKCE is not enforced, and redirect URIs use `/*` wildcards (`:691,:770`).
- The client secrets are repeated in `appsettings.Development.json:17,25`.
- `.template.config/template.json` regenerates no secret or GUID per project. Every AppHost shares the same `UserSecretsId`.

**Impact.** If an adopter imports this realm into a reachable Keycloak, the known secret alone yields `manage-users`. That means taking over any account, including through H-01-style email changes. Public client plus password grant plus no brute-force protection also allows unlimited password guessing. `README.md:176` does warn against reusing the secrets.

**Fix**
- Generate the client secrets per project (template symbols, or Aspire secret parameters at AppHost start).
- Enable brute-force protection, enforce S256 PKCE, and use exact `/signin-oidc` redirects.
- Disable password grant on both clients; move demo password login to a dedicated client.
- Add a "never import into a hosted Keycloak" note to `infra/README.md`.

### M-08 — Company membership is checked only when a handler opts in (2026-07 L13 and the open design task, still open)
Not exploitable today. Inventory: 32 endpoints, 49 handler methods.

**Evidence**
- `CompanyContextBehavior.cs:8-14` trusts the `X-Company-Id` header.
- Membership is checked only by `UserPrincipalFactory`, which runs only when a handler declares `Principal`.
- The tenant stamp is applied only when a handler declares `CompanyId`.

**Today**
- `UpdateCustomer`, `DeleteCustomer` and `GetCurrentUserAccess` declare `Principal` only. They are safe; only the tenant stamp on `CustomerUpdated`/`CustomerDeleted` is missing, and those messages' consumers use the payload's `CompanyId`.
- The handlers that declare `CompanyId` only (SeedDemo*, TopUp*, Reconcile*) are reached only from jobs and the saga.

**Latent hole.** A future HTTP-reachable handler that declares `CompanyId` but not `Principal` gets no membership check, so any registered user could act on any company. An adopter copying a job handler as a starting point would create exactly that.

**Fix.** Fail closed. Resolve membership for every authenticated, company-scoped request in the middleware. At minimum, add an architecture test that every message sent from an `IEndpoint` has a handler declaring both `Principal` and `CompanyId`. This is the high-priority design task recorded on 2026-12-13.

### M-09 — Release job packs the template and runs dependency code before publishing it
**Evidence**
- `templates/smoke-test.sh:68` packs the nupkg.
- The same job then runs third-party code: `dotnet new install`, a restore/build/test of the generated solution, and `npm ci` with install scripts.
- The package path travels through `$GITHUB_ENV` (`:88`).
- `.github/workflows/template.yml:98-103` uploads that file, and `:127-174` publishes it after checking only its filename and version.

**Impact.** A compromised npm or NuGet dependency at release time could swap the package, and every adopter would install the tampered template.

**Fix**
- A separate pack job that runs no dependency code, uploads the nupkg and outputs its sha256.
- `verify` tests that artifact; `publish` re-checks the hash.
- `npm ci --ignore-scripts` in the smoke test.

## Low

- **L-01 — Entra: OData filter injection.** `EntraIdentityProvider.cs:71` builds the filter as `$"mail eq '{email}'"`, and `Email.Create` accepts quoted local parts. An address like `o'brien@x.com` gives a 500. Today it can't bind identities, because logins key on `sub`, not the object ID. That stops holding if the `oid` fallback in `EntraExternalIdClaimsTransformer` is used. Fix: escape `'` as `''`, plus the H-01 fixes.
- **L-02 — `email_verified` is never checked.** The email is copied once at first login (`ClaimsPrincipalExtensions.cs:19`). Entra falls back to the mutable `preferred_username` (`EntraExternalIdClaimsTransformer.cs:25`). Invitations and super-admin rest on that email. It's safe as shipped (`verifyEmail: true`; Google is the only trusted-email IdP) and becomes High if an adopter disables verification. Fix: require `email_verified`, drop the `preferred_username` fallback, and key super-admin on subject or a role.
- **L-03 — Role assignment has no ceiling.** Anyone with `employees:update_roles` or `employees:invite` can assign any non-system role, including to themselves, and arbitrary role names up to 50 characters. With default grants this gains nothing; it becomes self-promotion if an Owner delegates either permission. Fix: assignable roles limited to a subset of the caller's permissions, and no editing your own roles.
- **L-04 — Permission-override cache is per instance (2026-07 M5).** `HybridCache` has no L2 or backplane, so a deny override can take up to an hour to apply on other instances. Low on one instance, Medium when scaled out.
- **L-05 — CSP is still report-only** (`SecurityHeadersMiddleware.cs`) and has no `report-to`, so nobody receives the violations. Zod probes `new Function`, which an enforced `script-src` reports. (Logout no longer posts a form that redirects to the IdP, so `form-action 'self'` doesn't block it.) A working policy:

  `default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'none'`

  Also call `z.config({ jitless: true })`, and add `Cross-Origin-Opener-Policy` and `Permissions-Policy`.
- **L-06 — Switching company shows the previous company's cached data.** `current-company-context.tsx:22-30` only invalidates queries, and query keys lack the company. Fix: `queryClient.clear()` on switch, or put the company in the keys.
- **L-07 — Client-side path traversal.** `/customers/..%2Flogin%2Fdemo` turns into a same-origin `GET /api/v1/login/demo` (`customer-profile.tsx:19-25`, `client.ts:1784`). The only GET with a side effect is demo login. Fix: validate the GUID route parameter, or `encodeURIComponent` path parameters.
- **L-08 — CSRF token sent to any origin.** axios `withXSRFToken: true` (`lib/axios.ts:9`) skips the same-origin check. Fix: remove the option.
- **L-09 — SPA hosting.** Unknown `/api` GETs return `index.html` with 200 (`Program.cs:127`). `index.html` has no `Cache-Control`, so a stale shell can survive a deploy. Fix: an `/api/{**rest}` fallback returning 404; `no-cache` on `index.html` and `immutable` on `/assets/*`; consider `no-store` on API responses.
- **L-10 — Azure hardening (includes 2026-07 L10).**
  - Key Vault: purge protection off, 7-day soft delete, public network access.
  - Storage: shared-key access on.
  - Data Protection keys are not encrypted at rest (`DataProtectionExtensions.cs:16-24`, no `ProtectKeysWithAzureKeyVault`), so blob read access means forged cookies for any user. The app also silently falls back to the local key ring when storage isn't configured.
  - Kudu basic auth is not disabled.
  - One secret serves as both the OIDC client secret and the Graph credential.
- **L-11 — CI hygiene.**
  - Actions are pinned by tag, not SHA.
  - `id-token: write` is granted to the whole `devtest.yml` workflow, including the PR test job.
  - `persist-credentials` is left at its default.
  - `v*` tag and environment protections live only in GitHub settings, so verify they exist.
  - Fix: pin actions by SHA (Dependabot already tracks actions), move `id-token: write` to the deploy job, add a tag ruleset and required reviewers on the `devtest` and `nuget` environments, and add the `actions` language to CodeQL.
- **L-12 — gitleaks configuration.** The `Password1` allowlist pattern is unanchored with `regexTarget = "match"`, so it hides e.g. `Password123!`. The `SAS_KEY_VALUE` entry is stale. The binary is downloaded without a checksum. The config can be edited by the same PR it scans. Fix: anchored patterns with `regexTarget = "secret"`, checksum verification, and CODEOWNERS on `.gitleaks.toml`. (The 2026-08 licence question for gitleaks-action is moot: the workflow downloads the CLI.)
- **L-13 — Containers and local dev.** Base images are pinned by tag only, and Dependabot has no docker ecosystem. `.dockerignore` misses `**/.env.*`, `*.local.json`, `*.pfx` and `docker/keycloak/certs/`. `compose.yaml` publishes SQL (`sa`/`Password1`), Keycloak (`admin`/`admin`) and Mailpit on all interfaces; bind them to `127.0.0.1`.
- **L-14 — Booking invariants.** There is no maximum duration, no past-date rule and no overlap check per provider. An appointment from 0001 to 9999 matches every calendar query in the tenant and overflows the dashboard counters.
- **L-15 — Logs and errors.**
  - Validation and conflict errors are logged at Error level with stack traces and user input, so anonymous requests can generate Error logs.
  - SqlClient `RecordException = true` sends SQL error text, which can include values, to telemetry.
  - `page=2147483647` overflows the offset and returns 500 (`PaginationFilter.cs:18`).
  - Anonymous `/health` opens a database connection on every request with no caching.
- **L-16 — `AllowedHosts: "*"` (2026-07 L9).** Still open. It wouldn't constrain the forwarded host anyway (M-05).
- **L-17 — Committed identifiers.**
  - `infra/cloudflare-worker/.wrangler/cache/wrangler-account.json` is tracked: it holds the Cloudflare account ID and an account name containing an email. `.wrangler/` is not in `.gitignore`.
  - The Worker's `index.js` hard-codes the `-ze5tkm` origin, which an adopter deploying it unedited would proxy to.
  - The root `.gitignore` lacks `.claude/settings.local.json`.
- **L-18 — WIP branch `9e6cbfc` (correctness).**
  - `AppointmentStatusColumns.ToStatus()` throws for a `Cancelled` row whose `CancelledAt` is NULL. Old instances cancelling during a rolling deploy can create such rows, which then fail to load with a 500. Add a CHECK constraint, or tolerate NULL.
  - Rows from before the migration get `ScheduledBy = NULL`, which reads as `SystemActor`, so past bookings look system-made. Use an "unknown" actor.

**Info.** LIKE wildcards are not escaped in search; this is not injection. Cookie-session XHRs get a 302 to the IdP instead of a 401, so the SPA's 401 handler never fires. The verify-email page puts the email in the URL path. Projection upserts don't re-check `CompanyId`; safe because IDs are server-generated GUIDs.

---

## Status of the 2026-07 register

| Item | Status |
|---|---|
| H1 (Manager grants Owner) | Fixed, no regression. **H-02 is a new path to the same takeover.** |
| H2 (Hangfire dashboard unauthenticated) | Fixed in code. **Re-exposed on Devtest by configuration (M-02)**; now read-only for the demo account. |
| L3 (logout CSRF) | Fixed on the server. UI logout failed with 400 (M-01); fixed 2026-12-19. |
| L4 (no antiforgery) | Mostly fixed: no bypass found via Bearer header, content type, verb or route. M-01 is fixed. A demo login link can still sign in a signed-out visitor; accepted (M-02). |
| M1 (anonymous GET demo login, committed password) | Accepted for the public demo. The login no longer replaces an existing session (M-02). |
| M2 (7-day sliding cookie) | Accepted risk, unchanged. |
| M3 (forwarded headers) | Fixed in code (M-05). |
| M4 (SQL network exposure) | Fixed in Bicep (M-06). |
| M5 (permission cache) | Fixed (L-04). |
| L2 (committed secrets) | Partly fixed. `appsettings.Devtest.json` is now withheld from the package, and the local client secrets are generated per project (M-07). The local SQL and demo passwords still ship. |
| L9 (`AllowedHosts`) | Closed, no code change (L-16). |
| L10 (Key Vault) | Purge protection stays off, on purpose (L-10). |
| L13 (membership as a side effect) | Fixed (M-08). |

## Checked and clean
- **SQL:** 5 Dapper repositories and 8 queries, all values bound. No client-chosen sort or column names. No raw EF SQL in app code. Page size clamped to 1–100.
- **Tenant isolation:**
  - All 32 endpoints that touch tenant data require a server-side permission.
  - A non-member or nonexistent company returns 403 with no existence oracle.
  - IDs from another tenant return 404.
  - All 11 `IgnoreQueryFilters` uses are scoped.
  - Every company id on a message is set by the server.
  - Hangfire jobs and the demo saga take no user-chosen company.
- **Permissions:** overrides on system permissions and on the Owner role are rejected. All 15 permission codes the frontend gates on are enforced on the server.
- **Authentication:**
  - The hybrid scheme falls back safely (a junk Bearer token stays anonymous; no cookie fallback).
  - JWT validation uses framework defaults; HTTPS metadata is required outside Development and Codegen.
  - OIDC uses code flow with PKCE, nonce and state.
  - Login `returnUrl` is not an open redirect.
  - The auth cookie is Secure, HttpOnly and SameSite=Lax.
  - Invitations check expiry and pending status, and a rowversion stops double acceptance.
- **Frontend:** the only `dangerouslySetInnerHTML` is static chart CSS. No data-built links, `window.open`, `postMessage`, exports or tokens in storage. Every orval mutation sends the CSRF header. No source maps, no secrets in `VITE_*`, no CDNs.
- **Infrastructure:**
  - App Service: HTTPS-only, TLS 1.2, FTPS disabled, managed identity, Key Vault references.
  - ACR: admin user and anonymous pull off.
  - Storage: public blob access off.
  - Container: non-root and multi-stage.
  - NuGet: package source mapping and exact pins.
  - npm: lockfile with `npm ci`.
  - GitHub Actions: no `pull_request_target` and no script injection. NuGet Trusted Publishing; the OIDC subject is scoped to the environment.
- **Messaging and serialization:** System.Text.Json with no polymorphic type handling. No Wolverine HTTP surface. OpenAPI is Development-only.

## Not covered
- The deployed Devtest app was not probed. Several findings (M-02, M-05) are easy to confirm there with one request each.
- The vulnerable H-01 code was verified by reading plus a Keycloak reproduction, not by a complete attack against the running app. The attack was run against the fixed code, and the H-02 and M-01 fixes were exercised on the running stack; see [Remediation](#remediation).
- GitHub repository settings (environment protection, tag rulesets) can't be seen from the code.
