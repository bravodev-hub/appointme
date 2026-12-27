using AppointMe.Organizations.Contracts.Settings.Permissions.Events;
using AppointMe.Organizations.Settings.Permissions.ResetPermissions;
using AppointMe.Organizations.Settings.Permissions.UpdatePermissions;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Tests.Permissions;

public class CompanyPermissionPolicyTests
{
    private static readonly CompanyId CompanyId = new(Guid.NewGuid());
    private static readonly UserId ChangedBy = new(Guid.NewGuid());
    private static readonly Permission View = new("test", "view");
    private static readonly Permission Delete = new("test", "delete");

    private static readonly PermissionRegistry Registry = new(
        permissions: [View, Delete],
        grantPolicies: [new ManagersCanView()]
    );

    private readonly CompanyPermissionPolicy _policy = new() { CompanyId = CompanyId };

    private void ApplyGrant(Permission permission, bool isGranted) =>
        _policy.ApplyGrants(
            [
                new RolePermissionGrantDto
                {
                    Role = Role.Manager,
                    PermissionKey = permission.Code,
                    IsGranted = isGranted,
                },
            ],
            Registry,
            ChangedBy
        );

    [Fact]
    public void should_override_a_grant_that_differs_from_the_default()
    {
        ApplyGrant(View, isGranted: false);

        var permissionOverride = Assert.Single(_policy.Overrides);
        Assert.Equal(CompanyId, permissionOverride.CompanyId);
        Assert.Equal(View.Code, permissionOverride.PermissionCode);
        Assert.False(permissionOverride.IsGranted);
        Assert.Equal([new CompanyPermissionsChanged(CompanyId.Value, ChangedBy.Value)], _policy.Events);
    }

    [Fact]
    public void should_remove_the_override_when_the_grant_is_back_to_the_default()
    {
        _policy.Overrides.Add(Create.Override.WithRole(Role.Manager).WithPermission(View).Denied().Build());

        ApplyGrant(View, isGranted: true);

        Assert.Empty(_policy.Overrides);
        Assert.IsType<CompanyPermissionsChanged>(Assert.Single(_policy.Events));
    }

    [Fact]
    public void should_raise_nothing_when_no_grant_changes()
    {
        ApplyGrant(View, isGranted: true);

        Assert.Empty(_policy.Overrides);
        Assert.Empty(_policy.Events);
    }

    [Fact]
    public void should_remove_every_override_on_reset()
    {
        _policy.Overrides.Add(Create.Override.WithRole(Role.Manager).WithPermission(View).Denied().Build());
        _policy.Overrides.Add(Create.Override.WithRole(Role.Manager).WithPermission(Delete).Build());

        _policy.Reset(ChangedBy);

        Assert.Empty(_policy.Overrides);
        Assert.Equal([new CompanyPermissionsChanged(CompanyId.Value, ChangedBy.Value)], _policy.Events);
    }

    [Fact]
    public void should_raise_nothing_on_reset_without_overrides()
    {
        _policy.Reset(ChangedBy);

        Assert.Empty(_policy.Events);
    }

    private sealed class ManagersCanView : IDefaultGrantPolicy
    {
        public IReadOnlyCollection<RolePermissionGrant> DefaultGrants => [new(Role.Manager, View)];
    }
}
