using AppointMe.Organizations.Database;
using AppointMe.Organizations.Settings.Permissions.Infrastructure;

namespace AppointMe.Organizations.Infrastructure;

public sealed class MemberPrincipalFactory(
    OrganizationsDbContext dbContext,
    PermissionResolver permissionResolver,
    RolePermissionOverridesCache permissionOverridesCache
)
{
    public async ValueTask<MemberPrincipal> Create(
        UserIdentity user,
        CompanyId companyId,
        CancellationToken cancellationToken
    )
    {
        var roles = await dbContext
            .Employees.Where(employee => employee.UserId == user.Id && employee.CompanyId == companyId)
            .Select(employee => employee.Roles)
            .SingleOrDefaultAsync(cancellationToken);

        if (roles is null || roles.Count == 0)
        {
            throw new AccessDeniedException("You don't have access to this company.");
        }

        var permissionOverrides = await permissionOverridesCache.GetAsync(companyId, cancellationToken);

        var userRoles = roles.ToHashSet();
        return new MemberPrincipal(
            CompanyId: companyId,
            Roles: userRoles,
            Permissions: permissionResolver.Resolve(userRoles, permissionOverrides)
        );
    }
}
