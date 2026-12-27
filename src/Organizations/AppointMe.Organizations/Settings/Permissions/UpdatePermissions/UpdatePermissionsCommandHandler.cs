using AppointMe.Organizations.Database;
using AppointMe.Organizations.Settings.Permissions.Database;
using AppointMe.Shared.Authorization.Permissions;

namespace AppointMe.Organizations.Settings.Permissions.UpdatePermissions;

public sealed class UpdatePermissionsCommandHandler(PermissionRegistry registry, OrganizationsDbContext dbContext)
{
    public async Task HandleAsync(
        UpdatePermissionsCommand command,
        CompanyId companyId,
        Principal principal,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        principal.Require(PermissionPermissions.Manage);

        if (command.Grants.Count == 0)
        {
            return;
        }

        var policy = await dbContext.PermissionPolicies.LoadAsync(companyId, cancellationToken);

        policy.ApplyGrants(command.Grants, registry, identity.UserId);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
