using AppointMe.Shared.Companies.Detection;
using AppointMe.Shared.Endpoints;

namespace AppointMe.Api.MultiTenancy;

public class CompanyResolutionMiddleware(RequestDelegate next, IEnumerable<ICompanyDetection> strategies)
{
    public async Task InvokeAsync(HttpContext context, ICurrentCompany currentCompany)
    {
        using (currentCompany.Change(ResolveCompany(context)))
        {
            await next(context);
        }
    }

    private CompanyResolution ResolveCompany(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<WithoutCompanyMetadata>() is not null)
        {
            return new WithoutCompany();
        }

        foreach (var strategy in strategies)
        {
            if (strategy.Detect(context) is { } companyId)
            {
                return new ResolvedCompany(companyId);
            }
        }

        return new UnresolvedCompany();
    }
}
