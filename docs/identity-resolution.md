# How does your domain know your user?

Almost every business application needs to answer a question that sounds simple: who is the current user? But "user" isn't one thing. Authorization needs to know *what you're allowed to do*. Business rules need to know *who you are*. Audit trails need to know *who did this*. These are three different questions that should not be mixed into a single "user" object.

So it helps to split the concept into two abstractions.

**Identity — who are you?**

```csharp
public union Identity(AnonymousIdentity, SystemIdentity, UserIdentity);
```

A C# 15 union is a closed set of case types: any of the three records converts implicitly to `Identity`, and the compiler knows the full set, so a `switch` over an identity needs no default arm.

It might be a registered user:

```csharp
public sealed record UserIdentity(UserId Id, PersonName Name, Email Email);
```

the system itself — a background job, or a handler reacting to an event from another bounded context:

```csharp
public sealed record SystemIdentity;
```

or anonymous:

```csharp
public sealed record AnonymousIdentity;
```

**Principal — what are you allowed to do?**

```csharp
public union Principal(AnonymousPrincipal, SystemPrincipal, MemberPrincipal, UserPrincipal)
{
    public bool HasRole(Role role) => this switch
    {
        AnonymousPrincipal anonymous => anonymous.HasRole(role),
        SystemPrincipal system => system.HasRole(role),
        MemberPrincipal member => member.HasRole(role),
        UserPrincipal => false,
        null => false,
    };

    public bool HasPermission(Permission permission) => this switch
    {
        AnonymousPrincipal anonymous => anonymous.HasPermission(permission),
        SystemPrincipal system => system.HasPermission(permission),
        MemberPrincipal member => member.HasPermission(permission),
        UserPrincipal => false,
        null => false,
    };
}
```

Like `Identity`, it is a union, and it forwards the two questions to whichever case it holds. The `null` arms cover a default, unset principal, which is denied everything.

A member of a company has roles and permissions granted within it:

```csharp
public sealed record MemberPrincipal(CompanyId CompanyId, IReadOnlySet<Role> Roles, IReadOnlySet<Permission> Permissions)
{
    public bool HasRole(Role role) => Roles.Contains(role);
    public bool HasPermission(Permission permission) => Permissions.Contains(permission);
}
```

The system can do anything:

```csharp
public sealed record SystemPrincipal
{
    public bool HasRole(Role role) => true;
    public bool HasPermission(Permission permission) => true;
}
```

and an anonymous caller can do nothing:

```csharp
public sealed record AnonymousPrincipal
{
    public bool HasRole(Role role) => false;
    public bool HasPermission(Permission permission) => false;
}
```

Neither can a user who is signed in but not acting for a company, for example during onboarding. Roles and permissions are granted within a company, so there are none to load:

```csharp
public sealed record UserPrincipal;
```

This is a simple model, but it's a powerful starting point for writing business logic. The following example is a `DeleteEmployee` command handler that uses both abstractions:

```csharp
public sealed class DeleteEmployeeCommandHandler(OrganizationsDbContext dbContext)
{
    public async Task HandleAsync(DeleteEmployeeCommand command, CompanyId companyId, Principal principal,
        Identity identity, CancellationToken cancellationToken)
    {
        principal.Require(EmployeePermissions.Remove);

        var employee = await dbContext.Employees.LoadAsync(new EmployeeId(command.Id), companyId, cancellationToken);
        if (identity is UserIdentity currentUser && employee.UserId == currentUser.Id)
        {
            throw new ValidationException("You cannot remove yourself from the company.");
        }

        employee.Delete();
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

The principal guarantees the authorization check. The identity lets us enforce a business rule the principal can't express — you can't delete yourself from the company. Two questions, two abstractions, both answered cleanly inside the handler.

Notice that the handler simply *receives* `Principal` and `Identity` as parameters. It doesn't reach into `HttpContext`, doesn't call a static accessor, doesn't know where the user came from. That's deliberate — and it's also where the hard part begins.

Because the handler takes identity and principal for granted. Something, somewhere, has to actually produce them. And in a real system, the same handler can run in any of several contexts:

- an HTTP request from a browser or API client,
- a command or query dispatched through Wolverine,
- a background job,
- an asynchronous handler reacting to a domain event from another module.

Each of these knows about "the current user" in a completely different way — or doesn't know at all.

It gets worse from there, in three specific ways.

**Some requests have no user, by design.** Public endpoints are anonymous on purpose. For those, resolving identity and principal isn't just unnecessary — it's wasted database work we want to skip entirely. So resolution has to be *lazy*: nothing should hit the database to figure out who you are unless someone actually asks.

**Some callers must run as the system, with full rights.** A background job operating on behalf of the platform isn't a user at all. We need a way to explicitly say "this runs as the system" and have it resolve to full access.

**And then there's the constraint — module boundaries.** Modules are isolated — the Booking module that needs to know the current principal can't just reach into the Organizations module's tables. Fine, we accept a query across the boundary. But if you're using Wolverine with an outbox and automatic transactions, you hit another problem: Wolverine starts the transaction automatically, and it won't know *which* `DbContext` to open it on if resolution touches a different module's context mid-handler. You *can* tell Wolverine which context to use for the transaction, but there's a cleaner way out — resolution simply *cannot* happen inside the command or query handler. It has to happen before the handler's transaction is ever opened.

That last constraint is the one that shapes everything. It means the clean handler signature you saw above — `Principal principal, Identity identity` as plain parameters — is only possible if some layer *above* the handler has already resolved them, lazily, with the right answer for whichever of the four contexts we happen to be in, and made them available without the handler knowing any of it happened.

So how do you build that layer?

That's what the next part is about: the resolvers, the two kinds of laziness that make it cheap, and the Wolverine handler policies and ASP.NET Core auth policies that wire it into every entry point — without a single handler ever knowing the difference.

---

# Part 2: Two resolvers, four entry points

In part 1 we established the shape of the problem: handlers want `Identity` and `Principal` handed to them as plain parameters, but something above the handler has to produce those — lazily, correctly, for whichever execution context we're in, and *before* any transaction opens. Let's build that layer.

## The resolvers

At the center are two resolvers with the same shape: take what was pushed in, or else work it out.

```csharp
public sealed class CurrentIdentityResolver(
    ICurrentIdentity currentIdentity,
    HttpIdentityFactory httpIdentityFactory
) : IIdentityResolver
{
    public async ValueTask<Identity> Resolve(CancellationToken cancellationToken)
    {
        return currentIdentity.Identity ?? await httpIdentityFactory.Create(cancellationToken);
    }
}
```

`ICurrentIdentity` is an *ambient* holder — a singleton backed by `AsyncLocal`, so its value flows with the current async context (an HTTP request, a background job, a message handler) rather than living in a DI scope. Its `Change` method returns an `IDisposable` that restores the previous value, which is what makes nested contexts safe. It holds an identity only when somebody pushed one in, which is how a message runs as the system. Otherwise the identity comes from the HTTP request. The principal resolver layers on top, and this is where the execution contexts converge into a single decision:

```csharp
public sealed class CurrentPrincipalResolver(
    IIdentityResolver identityResolver,
    ICurrentCompany currentCompany,
    MemberPrincipalFactory memberPrincipalFactory
) : ICurrentPrincipalResolver
{
    public async ValueTask<Principal> Resolve(CancellationToken cancellationToken)
    {
        var identity = await identityResolver.Resolve(cancellationToken);

        return identity switch
        {
            AnonymousIdentity => new AnonymousPrincipal(),
            SystemIdentity => new SystemPrincipal(),
            UserIdentity when currentCompany.Resolution is WithoutCompany => new UserPrincipal(),
            UserIdentity user => await memberPrincipalFactory.Create(user, cancellationToken),
        };
    }
}
```

Look at the `switch`. This is where the "don't waste a database query" requirement is enforced: an anonymous caller, a system caller and a user without a company get their principals constructed in memory, instantly. Only a real `UserIdentity` acting for a company triggers `memberPrincipalFactory.Create` — the one path that actually touches the database.

## Two kinds of laziness

There are actually two distinct mechanisms keeping this cheap, and it's worth separating them:

**Runtime memoization** — the user is read from the database at most once per request, no matter how many times the identity is asked for. We'll see where it is remembered in the next section. The principal isn't remembered: it is loaded once for each message, because it depends on the company the message is for.

**Bootstrap-time selectivity** — we'll see this in a moment with the Wolverine policy: a handler gets the middleware that loads its `Identity` only if it *declares* one. The principal is different: every handler gets that one, because it also checks that the caller may act for the company.

## Turning an external `ClaimsPrincipal` into an internal identity

On the HTTP path, identity is built from the incoming `ClaimsPrincipal`:

```csharp
public sealed class HttpIdentityFactory(
    IHttpContextAccessor httpContextAccessor,
    IUserIdentityRegistry userIdentityRegistry
)
{
    public async ValueTask<Identity> Create(CancellationToken cancellationToken)
    {
        if (httpContextAccessor.HttpContext is not { User: { Identity.IsAuthenticated: true } principal } httpContext)
        {
            return new AnonymousIdentity();
        }

        // Remembered per signed-in user, so a request that signs in as somebody else gets the new one.
        if (httpContext.Items[principal] is UserIdentity remembered)
        {
            return remembered;
        }

        var user = await userIdentityRegistry.GetOrRegister(principal.ToAuthenticatedUser(), cancellationToken);
        httpContext.Items[principal] = user;
        return user;
    }
}
```

Two things worth noting. `ToAuthenticatedUser()` reads the provider's normalized claims to collect the information needed to identify or create the user object. `GetOrRegister` is lazy provisioning: the first time an authenticated external user appears, they're registered in our system; thereafter they're fetched. There's no separate sign-up webhook or eager provisioning step — identity materializes on first authenticated request.

## Where the principal actually comes from

```csharp
public class MemberPrincipalFactory(
    OrganizationsDbContext dbContext,
    ICurrentCompany currentCompany,
    PermissionResolver permissionResolver,
    RolePermissionOverridesCache permissionOverridesCache)
{
    public async ValueTask<MemberPrincipal> Create(UserIdentity user, CancellationToken cancellationToken)
    {
        var companyId = currentCompany.RequireCompanyId();

        var roles = await dbContext.Employees
            .Where(employee => employee.UserId == user.Id)
            .Select(employee => employee.Roles)
            .SingleOrDefaultAsync(cancellationToken);

        if (roles is null || roles.Count == 0)
        {
            throw new AccessDeniedException("User is not authorized to access requested company.");
        }

        var permissionOverrides = await permissionOverridesCache.GetAsync(companyId, cancellationToken);

        var userRoles = roles.ToHashSet();
        return new MemberPrincipal(
            CompanyId: companyId,
            Roles: userRoles,
            Permissions: permissionResolver.Resolve(userRoles, permissionOverrides));
    }
}
```

The role-to-permission resolution and the override model (`PermissionResolver`, `RolePermissionOverridesCache`) are a topic of their own — we'll come back to them in a later article. What matters *here* is one line of dependencies: this factory queries `OrganizationsDbContext`. Principal resolution touches a specific module's database.

## Why none of this can live in the handler

If principal resolution runs a query against `OrganizationsDbContext`, and our command handler is busy mutating, say, the Booking module's data inside a Wolverine-managed automatic transaction — Wolverine has to decide which `DbContext` to open the transaction on. Resolving the principal mid-handler, against a *different* module's context, puts that decision in an impossible spot.

The way out is: **resolution must finish before the handler's transaction begins.** By the time a handler runs, identity and principal are already resolved. The handler just receives them as parameters — which is exactly the clean signature we started with in part 1.

So resolution gets wired into each entry point, *ahead* of the handler. Four contexts, four seams, one pair of resolvers behind them all.

## Seam 1 — HTTP, via an authorization handler

```csharp
public sealed class RegisteredUserAuthorizationHandler(
    IIdentityResolver identityResolver
) : AuthorizationHandler<RegisteredUserRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,
        RegisteredUserRequirement requirement)
    {
        var identity = await identityResolver.Resolve(CancellationToken.None);

        if (identity is UserIdentity)
        {
            context.Succeed(requirement);
        }
    }
}
```

This plugs straight into ASP.NET Core's authorization pipeline. Only endpoints carrying `RegisteredUserRequirement` invoke it — anonymous endpoints don't, so resolution never runs for them. When it does run, the resolver lazily builds identity from the HTTP context. This is the **pull** model: resolution happens on demand.

Note that this handler only resolves *identity*, and only to **gate** the endpoint — it answers "is this a registered user?" before the request is allowed through. The *principal* a handler later needs isn't produced here. An HTTP endpoint dispatches a command into Wolverine, and the principal is resolved there, by the policy in Seam 2. HTTP gating and principal production aren't competing entry points; they compose.

## Seam 2 — Wolverine, via a handler policy

```csharp
public class IdentityContextPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        foreach (var chain in chains.Where(chain => chain.Uses<Identity>()))
        {
            chain.Middleware.Add(
                new MethodCall(typeof(IdentityContextBehavior), nameof(IdentityContextBehavior.Load)));
        }
    }
}

public static class IdentityContextBehavior
{
    public static async Task<Identity> Load(IIdentityResolver identityResolver,
        CancellationToken cancellationToken)
    {
        return await identityResolver.Resolve(cancellationToken);
    }
}
```

This is the bootstrap-time selectivity from earlier. At code-generation time, Wolverine inspects every handler chain; only the ones whose handler actually *uses* `Identity` get the `Load` middleware attached. Wolverine threads the middleware's return value down the chain, so the handler can take `Identity` as a parameter and it's simply there. Handlers that don't take `Identity` don't get this step. Like HTTP, this is **pull**: the middleware calls the resolver on demand.

Identity is only half of what `DeleteEmployeeCommandHandler` asked for back in part 1 — it also takes `Principal`. That's wired by a second policy:

```csharp
public class PrincipalContextPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        foreach (var chain in chains)
        {
            chain.Middleware.Add(new MethodCall(typeof(PrincipalContextBehavior),
                nameof(PrincipalContextBehavior.LoadAsync)));
        }
    }
}

public static class PrincipalContextBehavior
{
    public static async Task<Principal> LoadAsync(ICurrentCompany currentCompany,
        ICurrentPrincipalResolver principalResolver, CancellationToken cancellationToken)
    {
        var principal = await principalResolver.Resolve(cancellationToken);

        switch (currentCompany.Resolution)
        {
            case ResolvedCompany company:
                principal.RequireAccessTo(company.CompanyId);
                break;
            case WithoutCompany:
                break;
            case UnresolvedCompany:
                throw new AccessDeniedException("This operation was called without saying which company it is for.");
        }

        return principal;
    }
}
```

The shape is similar, with one important difference: there is no `Where`. Every handler gets this middleware, whether or not it takes a `Principal`, because it also checks that the caller may act for the company. If only the handlers that take a `Principal` were checked, one that takes just a `CompanyId` would trust whatever company the request names.

The behavior delegates to the `CurrentPrincipalResolver` we built at the start of this part — which is what finally gives that resolver its entry point. And because principal resolution calls into identity resolution underneath (the `switch` we saw earlier), the two compose: resolving the principal resolves the identity too.

This is the "magic" part of Wolverine in both good and bad senses.

## Seam 3 — background jobs, by saying so

A job has no user and no `HttpContext`, so there is nothing to pull. Instead it says that it acts as the system, and for which company, every time it sends a message:

```csharp
public sealed class AttendeeReconciliationJob(BookingDbContext dbContext, IMessageBus bus)
{
    public async Task Run(CancellationToken cancellationToken)
    {
        var companies = await dbContext.BookingCompanies.ToListAsync(cancellationToken);
        foreach (var company in companies)
        {
            await bus.InvokeAsSystem(company.Id, new ReconcileAttendeesCommand(), cancellationToken);
        }
    }
}
```

`InvokeAsSystem` puts two things on the message's envelope: the company, as its tenant id, and a `caller: system` header. A job whose command covers all companies at once calls `InvokeAsSystemWithoutCompany`. The next seam turns the header into a `SystemIdentity` before the handler runs. The resolvers find it in the ambient holder and make a `SystemPrincipal` from it: they never touch `HttpIdentityFactory` and never hit the database.

A Hangfire filter could make every job the system in one place. But then the rights would come from the scheduler, out of sight of the job's own code. Here you can read them in the line that uses them.

## Seam 4 — domain event handlers, via a handler policy

There's a fourth context hiding in the async path. When a handler reacts to a domain event raised by *another* module, there's no user behind it — the originating action already happened, possibly in a different request. These handlers should run as the system.

The same Wolverine policy mechanism from Seam 2 applies, but with a different selection rule and the opposite strategy. Instead of selecting handlers that *use* `Identity`, we put a step in front of every handler and let the message decide: it runs as the system when it says so. Instead of pulling, we push:

```csharp
public class SystemContextPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        foreach (var chain in chains)
        {
            chain.Middleware.Insert(0, new MethodCall(typeof(SystemContextBehavior),
                nameof(SystemContextBehavior.Apply)));
        }
    }
}
```

`Apply` pushes the system context only when the envelope's `caller` header says `system`. Domain events get that header in the one line that publishes what the aggregates raised:

```csharp
options.PublishDomainEventsFromEntityFrameworkCore<AggregateRoot>(root =>
    root.Events.Select(domainEvent => domainEvent.AsSystem()));
```

A job or a saga that acts for a company sets it explicitly: `bus.InvokeAsSystem(companyId, message)` for an inline call, `message.AsSystem(companyId)` for a message the saga cascades. The header matters because of the durable queue. A cascaded message is written to the outbox and picked up later by a listener that has no HTTP context and none of the sender's ambient holders, so without the header it would run as anonymous. The header travels with the envelope, as the tenant id does, and survives that hop. A message without it is refused before it reaches the queue (`QueuedMessageRule`), so a user's command can't end up there and lose its user.

Note `Insert(0, ...)` rather than `Add`: the system context is pushed in at the very front of the chain, so the handler — and any other middleware — sees the system identity already in place. That is what makes it a **push**: a domain-event handler runs as `SystemIdentity` / `SystemPrincipal`, with no database hit.

One detail of housekeeping: `Change` hands back an `IDisposable` that restores the previous value, and `SystemContextBehavior.Apply` ignores it. It pushes the system context and walks away, relying on the message's async context ending with the handler.

So the same Wolverine mechanism serves three of our contexts, in opposite ways. Command handlers that declare `Identity` get the resolver wired in and **pull** lazily. Domain events, and messages sent as the system, get the system context **pushed** in up front. The selection criterion — "uses `Identity`" versus "carries `caller: system`" — decides which.

## The shape of the whole thing

Step back and the design is one idea: **one pair of resolvers that every context feeds differently.** HTTP requests and command handlers *pull* — resolution happens lazily, on demand, when a handler or an authorization requirement asks. Background jobs and domain-event handlers *push* — the system context is put in the ambient holder up front, because there's no user to resolve, and the resolvers find it there. The handler can't tell the difference; only *who provides the answer, and when* changes.

The handler, at the end of all this, knows none of it. It declares `Principal` and `Identity` as parameters and trusts that they're correct — whether the caller was a browser, an API client, an event from another module, or a 3 a.m. cron job.

## The hard feeling

The design is clean, but it has one real cost, and it's the same constraint that created it: resolution lives *outside* the handler because of the Wolverine auto-transaction / cross-module `DbContext` problem. That means the rule "resolve before the transaction opens" is enforced by convention and by the four seams being wired correctly — not by the compiler. Add a fifth entry point and forget to wire the seam, and a handler could run with an unresolved principal. There's no type-level guarantee; there's discipline and tests.

Which raises a question I've been circling the whole time I've worked on this: what if the handler just took the current user as an explicit argument that the *caller* had to supply — no ambient holder, no middleware, no seams at all? That's a genuinely different philosophy, with a different set of tradeoffs, and I've built systems both ways. It's also the approach I'm planning to use for AppointMe's upcoming billing module — so the same codebase will soon demonstrate both. That's where this goes next.
