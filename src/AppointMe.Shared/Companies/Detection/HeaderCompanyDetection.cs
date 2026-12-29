using AppointMe.Shared.Identifiers;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Companies.Detection;

public sealed class HeaderCompanyDetection(string headerName) : ICompanyDetection
{
    public CompanyId? Detect(HttpContext httpContext)
    {
        if (!httpContext.Request.Headers.TryGetValue(headerName, out var values))
        {
            return null;
        }

        var header = values.FirstOrDefault();
        return ResourceId<CompanyId>.TryParse(header, out var companyId) ? companyId.Value : null;
    }
}
