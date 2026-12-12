namespace AppointMe.Organizations.Tests.Permissions.SystemRoleGrantWins;

public sealed class when_a_system_role_grants_and_another_held_role_denies : behaves_like_resolving_permissions
{
    protected override IOverrideConflictPolicy Policy => new SystemRoleGrantWinsPolicy(new DenyWinsPolicy());

    protected override IReadOnlySet<Role> Roles => new HashSet<Role>
    {
        Role.Owner,
        Role.Staff
    };

    protected override IEnumerable<RolePermissionOverride> Overrides =>
    [
        Create.Override.WithRole(Role.Staff).WithPermission(Write).Denied().Build()
    ];

    [Fact]
    public void should_keep_the_permission_the_system_role_grants()
    {
        Assert.Contains(Write, Result);
    }
}
