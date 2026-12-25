using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.Wolverine.HandlerContext;

public static class PrincipalContextBehavior
{
    public static async Task<Principal> LoadAsync(ICurrentCompany currentCompany,
        ICurrentPrincipalResolver principalResolver, CancellationToken cancellationToken)
    {
        var principal = await principalResolver.Resolve(cancellationToken);

        switch (currentCompany.Resolution)
        {
            case ResolvedCompany company:
                principal.RequireAccessTo(company.CompanyId);
                break;
            case WithoutCompany:
                break;
            case UnresolvedCompany:
                throw new AccessDeniedException("This operation was called without saying which company it is for.");
        }

        return principal;
    }
}
