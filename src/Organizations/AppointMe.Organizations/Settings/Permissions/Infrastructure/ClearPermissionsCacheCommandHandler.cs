namespace AppointMe.Organizations.Settings.Permissions.Infrastructure;

public sealed class ClearPermissionsCacheCommandHandler(RolePermissionOverridesCache cache)
{
    public ValueTask HandleAsync(
        ClearPermissionsCacheCommand _,
        CompanyId companyId,
        CancellationToken cancellationToken
    )
    {
        return cache.InvalidateAsync(companyId, cancellationToken);
    }
}
