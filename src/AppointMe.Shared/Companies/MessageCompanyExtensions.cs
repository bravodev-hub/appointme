using JasperFx;
using Wolverine;

namespace AppointMe.Shared.Companies;

/// <summary>Reads which company a message is for. Outside a handler there is no message, so there is no company.</summary>
public static class MessageCompanyExtensions
{
    extension(Envelope? envelope)
    {
        public CompanyResolution ResolveCompany()
        {
            return envelope?.TenantId switch
            {
                null or "" or StorageConstants.DefaultTenantId => new UnresolvedCompany(),
                TenantIds.WithoutCompany => new WithoutCompany(),
                var tenantId when Guid.TryParse(tenantId, out var companyId) => new ResolvedCompany(
                    new CompanyId(companyId)
                ),
                var tenantId => throw new FormatException($"Envelope has a non-GUID TenantId '{tenantId}'."),
            };
        }
    }

    extension(IMessageContext messageContext)
    {
        public CompanyId RequireCompanyId() => messageContext.Envelope.ResolveCompany().RequireCompanyId();
    }
}
