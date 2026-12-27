using AppointMe.Organizations.Database;
using AppointMe.Organizations.Settings.Permissions.Database;

namespace AppointMe.Organizations.Settings.Permissions.ResetPermissions;

public sealed class ResetPermissionsCommandHandler(OrganizationsDbContext dbContext)
{
    public async Task HandleAsync(
        ResetPermissionsCommand command,
        CompanyId companyId,
        Principal principal,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        principal.Require(PermissionPermissions.Manage);

        var policy = await dbContext.PermissionPolicies.LoadAsync(companyId, cancellationToken);

        policy.Reset(identity.UserId);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
