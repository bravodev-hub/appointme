using AppointMe.Api.Wolverine.Middleware;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.Tests.Wolverine;

using Identity = AppointMe.Shared.Authentication.Identity;

public class PrincipalBehaviorTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public async Task should_load_a_member_of_the_company()
    {
        var member = new MemberPrincipal(Company, new HashSet<Role>(), new HashSet<Permission>());

        Assert.Same(member, (await Load(new ResolvedCompany(Company), member)).Value);
    }

    [Fact]
    public async Task should_refuse_a_caller_without_access_to_the_company()
    {
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            Load(new ResolvedCompany(Company), new AnonymousPrincipal())
        );
    }

    [Fact]
    public async Task should_load_any_caller_when_no_company_is_needed()
    {
        Assert.IsType<AnonymousPrincipal>((await Load(new WithoutCompany(), new AnonymousPrincipal())).Value);
    }

    [Fact]
    public async Task should_refuse_every_caller_when_nobody_said_which_company()
    {
        await Assert.ThrowsAsync<AccessDeniedException>(() => Load(new UnresolvedCompany(), new SystemPrincipal()));
    }

    private static Task<Principal> Load(CompanyResolution company, Principal caller) =>
        PrincipalBehavior.LoadAsync(
            company,
            new AnonymousIdentity(),
            new StubPrincipalResolver(caller),
            CancellationToken.None
        );

    private sealed class StubPrincipalResolver(Principal caller) : IPrincipalResolver
    {
        public ValueTask<Principal> Resolve(
            CompanyResolution company,
            Identity identity,
            CancellationToken cancellationToken
        ) => ValueTask.FromResult(caller);
    }
}
