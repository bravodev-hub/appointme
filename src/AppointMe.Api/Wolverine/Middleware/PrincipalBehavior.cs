using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.Wolverine.Middleware;

using Identity = AppointMe.Shared.Authentication.Identity;

public static class PrincipalBehavior
{
    public static async Task<Principal> LoadAsync(
        CompanyResolution company,
        Identity identity,
        IPrincipalResolver principalResolver,
        CancellationToken cancellationToken
    )
    {
        var principal = await principalResolver.Resolve(company, identity, cancellationToken);

        switch (company)
        {
            case ResolvedCompany resolved:
                principal.RequireAccessTo(resolved.CompanyId);
                break;
            case WithoutCompany:
                break;
            case UnresolvedCompany:
                throw new AccessDeniedException("This operation was called without saying which company it is for.");
        }

        return principal;
    }
}
