namespace AppointMe.Organizations.Tests.Permissions.OverrideFiltering;

public class when_an_override_denies_a_system_permission : behaves_like_resolving_permissions
{
    protected override IReadOnlySet<Role> Roles => new HashSet<Role> { Role.Receptionist };

    protected override IEnumerable<RolePermissionOverride> Overrides =>
    [
        Create.Override.WithRole(Role.Receptionist).WithPermission(Administer).Denied().Build()
    ];

    [Fact]
    public void should_keep_the_default() => Assert.Equivalent(new[] { Administer }, Result, strict: true);
}
