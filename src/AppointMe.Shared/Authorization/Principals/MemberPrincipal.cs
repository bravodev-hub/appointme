using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Authorization.Principals;

public sealed record MemberPrincipal(
    CompanyId CompanyId,
    IReadOnlySet<Role> Roles,
    IReadOnlySet<Permission> Permissions
)
{
    public bool HasRole(Role role) => Roles.Contains(role);

    public bool HasPermission(Permission permission) => Permissions.Contains(permission);
}
