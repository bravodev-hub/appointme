namespace AppointMe.Organizations.Tests.Permissions.SystemRoleGrantWins;

public sealed class when_the_system_role_itself_is_denied : behaves_like_resolving_permissions
{
    protected override IOverrideConflictPolicy Policy => new SystemRoleGrantWinsPolicy(new DenyWinsPolicy());

    protected override IReadOnlySet<Role> Roles => new HashSet<Role>
    {
        Role.Owner,
        Role.Manager
    };

    protected override IEnumerable<RolePermissionOverride> Overrides =>
    [
        Create.Override.WithRole(Role.Owner).WithPermission(Read).Denied().Build()
    ];

    [Fact]
    public void should_leave_the_decision_to_the_inner_policy()
    {
        Assert.DoesNotContain(Read, Result);
    }
}
