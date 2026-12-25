using AppointMe.Shared.Domain.Errors;
using JasperFx;
using Wolverine;

namespace AppointMe.Api.Wolverine.HandlerContext;

public static class TenantContextBehavior
{
    public static void Apply(ICurrentCompany currentCompany, Envelope envelope)
    {
        switch (envelope.TenantId)
        {
            case null or "" or StorageConstants.DefaultTenantId:
                throw new AccessDeniedException("This operation was called without saying which company it is for.");
            case TenantIds.WithoutCompany:
                currentCompany.Change(new WithoutCompany());
                break;
            case var tenantId when Guid.TryParse(tenantId, out var companyId):
                currentCompany.Change(new ResolvedCompany(new CompanyId(companyId)));
                break;
            default:
                throw new FormatException($"Envelope has a non-GUID TenantId '{envelope.TenantId}'.");
        }
    }
}
