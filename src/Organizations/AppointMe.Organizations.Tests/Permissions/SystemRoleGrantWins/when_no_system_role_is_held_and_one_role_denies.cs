namespace AppointMe.Organizations.Tests.Permissions.SystemRoleGrantWins;

public sealed class when_no_system_role_is_held_and_one_role_denies : behaves_like_resolving_permissions
{
    protected override IOverrideConflictPolicy Policy => new SystemRoleGrantWinsPolicy(new DenyWinsPolicy());

    protected override IReadOnlySet<Role> Roles => new HashSet<Role>
    {
        Role.Manager,
        Role.Staff
    };

    protected override IEnumerable<RolePermissionOverride> Overrides =>
    [
        Create.Override.WithRole(Role.Staff).WithPermission(Read).Denied().Build()
    ];

    [Fact]
    public void should_leave_the_decision_to_the_inner_policy()
    {
        Assert.DoesNotContain(Read, Result);
    }
}
