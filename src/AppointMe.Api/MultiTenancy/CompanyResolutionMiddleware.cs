using AppointMe.Shared.Companies.Detection;
using AppointMe.Shared.Endpoints;
using Wolverine;

namespace AppointMe.Api.MultiTenancy;

public sealed class CompanyResolutionMiddleware(RequestDelegate next, IEnumerable<ICompanyDetection> strategies)
{
    public async Task InvokeAsync(HttpContext context, IMessageBus bus)
    {
        bus.TenantId = ResolveCompany(context) switch
        {
            ResolvedCompany resolved => resolved.CompanyId.ToTenantId(),
            WithoutCompany => TenantIds.WithoutCompany,
            UnresolvedCompany => null,
        };

        await next(context);
    }

    private CompanyResolution ResolveCompany(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<WithoutCompanyMetadata>() is not null)
        {
            return new WithoutCompany();
        }

        var detected = strategies
            .Select(strategy => strategy.Detect(context))
            .FirstOrDefault(detected => detected is not null);

        return detected is { } companyId ? new ResolvedCompany(companyId) : new UnresolvedCompany();
    }
}
