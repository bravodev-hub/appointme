using AppointMe.Shared.Domain.Errors;
using Wolverine;

namespace AppointMe.Api.Wolverine.HandlerContext;

public static class TenantContextBehavior
{
    public static void Apply(ICurrentCompany currentCompany, Envelope envelope)
    {
        if (string.IsNullOrEmpty(envelope.TenantId))
        {
            if (currentCompany.Resolution is UnresolvedCompany)
            {
                throw new AccessDeniedException("This operation was called without saying which company it is for.");
            }

            return;
        }

        if (envelope.TenantId == TenantIds.WithoutCompany)
        {
            currentCompany.Change(new WithoutCompany());
            return;
        }

        if (!Guid.TryParse(envelope.TenantId, out var tenantId))
        {
            throw new FormatException($"Envelope has a non-GUID TenantId '{envelope.TenantId}'.");
        }

        currentCompany.Change(new ResolvedCompany(new CompanyId(tenantId)));
    }
}
