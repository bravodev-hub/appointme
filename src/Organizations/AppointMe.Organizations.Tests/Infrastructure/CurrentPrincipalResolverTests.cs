using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Infrastructure;

public class CurrentPrincipalResolverTests
{
    [Fact]
    public async Task should_not_look_for_a_member_when_no_company_is_needed()
    {
        var currentCompany = new CurrentCompany();
        var user = new UserIdentity(new UserId(Guid.NewGuid()), PersonName.Create("Anna", "Owner"), Email.Create("anna@example.test"));
        var resolver = new CurrentPrincipalResolver(new StubIdentityResolver(user), currentCompany,
            memberPrincipalFactory: null!);

        using (currentCompany.Change(new WithoutCompany()))
        {
            var principal = await resolver.Resolve(CancellationToken.None);

            Assert.IsType<UserPrincipal>(principal.Value);
        }
    }

    [Fact]
    public async Task should_be_the_system_when_the_message_runs_as_the_system()
    {
        var currentCompany = new CurrentCompany();
        var resolver = new CurrentPrincipalResolver(new StubIdentityResolver(new SystemIdentity()), currentCompany,
            memberPrincipalFactory: null!);

        using (currentCompany.Change(new ResolvedCompany(new CompanyId(Guid.NewGuid()))))
        {
            var principal = await resolver.Resolve(CancellationToken.None);

            Assert.IsType<SystemPrincipal>(principal.Value);
        }
    }

    private sealed class StubIdentityResolver(Identity identity) : IIdentityResolver
    {
        public ValueTask<Identity> Resolve(CancellationToken cancellationToken) => ValueTask.FromResult(identity);
    }
}
