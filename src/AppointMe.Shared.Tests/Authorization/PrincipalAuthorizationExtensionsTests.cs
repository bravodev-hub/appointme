using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Tests.Authorization;

public class PrincipalAuthorizationExtensionsTests
{
    private static readonly Permission Read = new("Customers", "Read");
    private static readonly Permission Write = new("Customers", "Write");
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void should_not_throw_when_principal_has_all_required_permissions()
    {
        var principal = PrincipalWith(Read, Write);

        principal.Require(Read, Write);
    }

    [Fact]
    public void should_throw_when_any_required_permission_is_missing()
    {
        var principal = PrincipalWith(Read);

        var error = Assert.Throws<AccessDeniedException>(() => principal.Require(Read, Write));

        Assert.Contains(Write.Code, error.Message);
    }

    [Fact]
    public void should_list_all_required_permission_codes_in_message_when_denied()
    {
        var principal = PrincipalWith();

        var error = Assert.Throws<AccessDeniedException>(() => principal.Require(Read, Write));

        Assert.Contains(Read.Code, error.Message);
        Assert.Contains(Write.Code, error.Message);
    }

    [Fact]
    public void should_throw_when_no_permissions_specified()
    {
        var principal = PrincipalWith();

        Assert.Throws<ArgumentException>(() => principal.Require());
    }

    [Fact]
    public void should_give_a_member_access_to_the_company()
    {
        Principal principal = MemberOf(Company);

        principal.RequireAccessTo(Company);
    }

    [Fact]
    public void should_give_the_system_access_to_the_company()
    {
        Principal principal = new SystemPrincipal();

        principal.RequireAccessTo(Company);
    }

    [Fact]
    public void should_deny_a_member_of_another_company_access()
    {
        Principal principal = MemberOf(new CompanyId(Guid.NewGuid()));

        Assert.Throws<AccessDeniedException>(() => principal.RequireAccessTo(Company));
    }

    [Fact]
    public void should_deny_an_anonymous_caller_access()
    {
        Principal principal = new AnonymousPrincipal();

        Assert.Throws<AccessDeniedException>(() => principal.RequireAccessTo(Company));
    }

    [Fact]
    public void should_deny_a_user_without_a_company_access()
    {
        Principal principal = new UserWithoutCompanyPrincipal();

        Assert.Throws<AccessDeniedException>(() => principal.RequireAccessTo(Company));
    }

    private static UserPrincipal MemberOf(CompanyId companyId) =>
        new(companyId, new HashSet<Role>(), new HashSet<Permission>());

    private static Principal PrincipalWith(params Permission[] granted) =>
        new UserPrincipal(new CompanyId(Guid.NewGuid()), new HashSet<Role>(), granted.ToHashSet());
}
