using AppointMe.Api.MultiTenancy;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Companies.Detection;
using AppointMe.Shared.Domain.Errors;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Http;
using Wolverine;

namespace AppointMe.Api.Tests.MultiTenancy;

public class CompanyResolutionMiddlewareTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private readonly TestMessageContext _bus = new();

    [Fact]
    public async Task should_put_the_company_on_the_messages_of_the_request()
    {
        await HandleRequest(requested: Company, endpointMetadata: []);

        Assert.Equal(Company.ToTenantId(), _bus.TenantId);
    }

    [Fact]
    public async Task should_say_on_the_messages_of_the_request_that_they_need_no_company()
    {
        await HandleRequest(requested: Company, endpointMetadata: [new WithoutCompanyMetadata()]);

        Assert.Equal(TenantIds.WithoutCompany, _bus.TenantId);
    }

    [Fact]
    public async Task should_say_nothing_on_the_messages_when_the_request_names_no_company()
    {
        await HandleRequest(requested: null, endpointMetadata: []);

        Assert.Null(_bus.TenantId);
    }

    [Fact]
    public async Task should_not_give_the_company_to_code_outside_a_handler()
    {
        await HandleRequest(requested: Company, endpointMetadata: []);

        Assert.Throws<AccessDeniedException>(() => _bus.RequireCompanyId());
    }

    private async Task HandleRequest(CompanyId? requested, object[] endpointMetadata)
    {
        var middleware = new CompanyResolutionMiddleware(
            _ => Task.CompletedTask,
            [new FixedCompanyDetection(requested)]
        );

        var httpContext = new DefaultHttpContext();
        httpContext.SetEndpoint(
            new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(endpointMetadata), "probe")
        );

        await middleware.InvokeAsync(httpContext, _bus);
    }

    private sealed class FixedCompanyDetection(CompanyId? companyId) : ICompanyDetection
    {
        public CompanyId? Detect(HttpContext httpContext) => companyId;
    }
}
