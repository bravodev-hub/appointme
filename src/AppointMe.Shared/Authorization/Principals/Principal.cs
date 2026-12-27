using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Roles;
using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Authorization.Principals;

public union Principal(AnonymousPrincipal, UserPrincipal, MemberPrincipal, SystemPrincipal)
{
    public bool HasRole(Role role) =>
        this switch
        {
            SystemPrincipal => true,
            MemberPrincipal member => member.HasRole(role),
            _ => false,
        };

    public bool HasPermission(Permission permission) =>
        this switch
        {
            SystemPrincipal => true,
            MemberPrincipal member => member.HasPermission(permission),
            _ => false,
        };

    public bool HasAccessTo(CompanyId companyId) =>
        this switch
        {
            SystemPrincipal => true,
            MemberPrincipal member => member.CompanyId == companyId,
            _ => false,
        };
}
