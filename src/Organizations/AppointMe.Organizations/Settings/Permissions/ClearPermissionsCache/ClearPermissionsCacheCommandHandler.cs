using AppointMe.Organizations.Settings.Permissions.Infrastructure;

namespace AppointMe.Organizations.Settings.Permissions.ClearPermissionsCache;

public sealed class ClearPermissionsCacheCommandHandler(RolePermissionOverridesCache cache)
{
    public ValueTask HandleAsync(
        ClearPermissionsCacheCommand _,
        CompanyId companyId,
        CancellationToken cancellationToken
    )
    {
        return cache.Invalidate(companyId, cancellationToken);
    }
}
