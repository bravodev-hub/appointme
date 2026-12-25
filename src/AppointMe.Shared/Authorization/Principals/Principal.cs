using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Authorization.Principals;

public union Principal(AnonymousPrincipal, SystemPrincipal, UserPrincipal, UserWithoutCompanyPrincipal)
{
    public bool HasRole(Role role) => this switch
    {
        SystemPrincipal => true,
        UserPrincipal user => user.HasRole(role),
        _ => false,
    };

    public bool HasPermission(Permission permission) => this switch
    {
        SystemPrincipal => true,
        UserPrincipal user => user.HasPermission(permission),
        _ => false,
    };

    public bool HasAccessTo(CompanyId companyId) => this switch
    {
        SystemPrincipal => true,
        UserPrincipal user => user.CompanyId == companyId,
        _ => false,
    };
}
