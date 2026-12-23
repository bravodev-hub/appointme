using Wolverine;

namespace AppointMe.Api.Wolverine.HandlerContext;

public static class CompanyContextBehavior
{
    public static CompanyId Load(
        ICurrentCompany currentCompany,
        IMessageContext messageContext)
    {
        var companyId = currentCompany.RequireCompanyId();
        messageContext.TenantId = companyId.Value.ToString();
        return companyId;
    }
}
