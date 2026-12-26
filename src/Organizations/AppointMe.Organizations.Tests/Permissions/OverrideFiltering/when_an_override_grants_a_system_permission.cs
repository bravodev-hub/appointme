namespace AppointMe.Organizations.Tests.Permissions.OverrideFiltering;

public class when_an_override_grants_a_system_permission : behaves_like_resolving_permissions
{
    protected override IReadOnlySet<Role> Roles => new HashSet<Role> { Role.Staff };

    protected override IEnumerable<RolePermissionOverride> Overrides =>
    [
        Create.Override.WithRole(Role.Staff).WithPermission(Administer).Build()
    ];

    [Fact]
    public void should_not_grant_it() => Assert.Empty(Result);
}
