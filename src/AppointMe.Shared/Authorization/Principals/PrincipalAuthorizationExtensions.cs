using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Authorization.Principals;

public static class PrincipalAuthorizationExtensions
{
    extension(Principal principal)
    {
        public void Require(params Permission[] permissions)
        {
            if (permissions.Length == 0)
            {
                throw new ArgumentException("At least one permission must be specified.", nameof(permissions));
            }

            if (!permissions.All(principal.HasPermission))
            {
                throw new AccessDeniedException(
                    $"The following permissions are required: {string.Join(", ", permissions.Select(permission => permission.Code))}.");
            }
        }

        public void RequireAccessTo(CompanyId companyId)
        {
            if (!principal.HasAccessTo(companyId))
            {
                throw new AccessDeniedException("The caller does not have access to this company.");
            }
        }
    }
}
