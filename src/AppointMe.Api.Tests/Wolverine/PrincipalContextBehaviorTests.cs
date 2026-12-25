using AppointMe.Api.Wolverine.HandlerContext;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.Tests.Wolverine;

using Identity = AppointMe.Shared.Authentication.Identity;

public class PrincipalContextBehaviorTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private readonly CurrentCompany _currentCompany = new();

    [Fact]
    public async Task should_load_a_member_of_the_company()
    {
        var member = new MemberPrincipal(Company, new HashSet<Role>(), new HashSet<Permission>());

        using (_currentCompany.Change(new ResolvedCompany(Company)))
        {
            Assert.Same(member, (await Load(member)).Value);
        }
    }

    [Fact]
    public async Task should_refuse_a_caller_without_access_to_the_company()
    {
        using (_currentCompany.Change(new ResolvedCompany(Company)))
        {
            await Assert.ThrowsAsync<AccessDeniedException>(() => Load(new AnonymousPrincipal()));
        }
    }

    [Fact]
    public async Task should_load_any_caller_when_no_company_is_needed()
    {
        using (_currentCompany.Change(new WithoutCompany()))
        {
            Assert.IsType<AnonymousPrincipal>((await Load(new AnonymousPrincipal())).Value);
        }
    }

    [Fact]
    public async Task should_refuse_every_caller_when_nobody_said_which_company()
    {
        using (_currentCompany.Change(new UnresolvedCompany()))
        {
            await Assert.ThrowsAsync<AccessDeniedException>(() => Load(new SystemPrincipal()));
        }
    }

    private Task<Principal> Load(Principal caller) =>
        PrincipalContextBehavior.LoadAsync(new AnonymousIdentity(), _currentCompany, new StubPrincipalResolver(caller),
            CancellationToken.None);

    private sealed class StubPrincipalResolver(Principal caller) : ICurrentPrincipalResolver
    {
        public ValueTask<Principal> Resolve(Identity identity, CancellationToken cancellationToken) =>
            ValueTask.FromResult(caller);
    }
}
