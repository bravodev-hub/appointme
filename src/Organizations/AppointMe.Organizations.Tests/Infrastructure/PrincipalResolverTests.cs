using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Domain.Common;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Infrastructure;

public class PrincipalResolverTests
{
    private readonly PrincipalResolver _resolver = new(memberPrincipalFactory: null!);

    [Fact]
    public async Task should_not_look_for_a_member_when_no_company_is_needed()
    {
        var user = new UserIdentity(
            new UserId(Guid.NewGuid()),
            PersonName.Create("Anna", "Owner"),
            Email.Create("anna@example.test")
        );

        var principal = await _resolver.Resolve(new WithoutCompany(), user, CancellationToken.None);

        Assert.IsType<UserPrincipal>(principal.Value);
    }

    [Fact]
    public async Task should_be_the_system_when_the_message_runs_as_the_system()
    {
        var company = new ResolvedCompany(new CompanyId(Guid.NewGuid()));

        var principal = await _resolver.Resolve(company, new SystemIdentity(), CancellationToken.None);

        Assert.IsType<SystemPrincipal>(principal.Value);
    }
}
