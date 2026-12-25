using AppointMe.Api.MultiTenancy;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Companies.Detection;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Http;
using Wolverine;

namespace AppointMe.Api.Tests.MultiTenancy;

public class CompanyResolutionMiddlewareTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private readonly TestMessageContext _bus = new();

    [Fact]
    public async Task should_resolve_the_company_the_request_names()
    {
        var company = await ResolveCompany(requested: Company, endpointMetadata: []);

        Assert.Equal(new ResolvedCompany(Company), company.Value);
    }

    [Fact]
    public async Task should_need_no_company_on_an_endpoint_without_company_whatever_the_request_names()
    {
        var company = await ResolveCompany(requested: Company, endpointMetadata: [new WithoutCompanyMetadata()]);

        Assert.IsType<WithoutCompany>(company.Value);
    }

    [Fact]
    public async Task should_not_resolve_a_company_when_the_request_names_none()
    {
        var company = await ResolveCompany(requested: null, endpointMetadata: []);

        Assert.IsType<UnresolvedCompany>(company.Value);
    }

    [Fact]
    public async Task should_put_the_company_on_the_messages_of_the_request()
    {
        await ResolveCompany(requested: Company, endpointMetadata: []);

        Assert.Equal(Company.ToTenantId(), _bus.TenantId);
    }

    [Fact]
    public async Task should_say_on_the_messages_of_the_request_that_they_need_no_company()
    {
        await ResolveCompany(requested: Company, endpointMetadata: [new WithoutCompanyMetadata()]);

        Assert.Equal(TenantIds.WithoutCompany, _bus.TenantId);
    }

    [Fact]
    public async Task should_say_nothing_on_the_messages_when_the_request_names_no_company()
    {
        await ResolveCompany(requested: null, endpointMetadata: []);

        Assert.Null(_bus.TenantId);
    }

    private async Task<CompanyResolution> ResolveCompany(CompanyId? requested, object[] endpointMetadata)
    {
        var currentCompany = new CurrentCompany();
        CompanyResolution? resolved = null;
        var middleware = new CompanyResolutionMiddleware(
            _ =>
            {
                resolved = currentCompany.Resolution;
                return Task.CompletedTask;
            },
            [new FixedCompanyDetection(requested)]);

        var httpContext = new DefaultHttpContext();
        httpContext.SetEndpoint(new Endpoint(_ => Task.CompletedTask,
            new EndpointMetadataCollection(endpointMetadata), "probe"));

        await middleware.InvokeAsync(httpContext, currentCompany, _bus);

        return resolved!.Value;
    }

    private sealed class FixedCompanyDetection(CompanyId? companyId) : ICompanyDetection
    {
        public CompanyId? Detect(HttpContext httpContext) => companyId;
    }
}
