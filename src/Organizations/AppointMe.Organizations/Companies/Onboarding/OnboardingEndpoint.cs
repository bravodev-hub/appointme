using AppointMe.Organizations.Companies.GetCompanyById;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Organizations.Companies.Onboarding;

internal sealed class OnboardingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapPost("/onboarding", Onboarding)
            .WithName(nameof(Onboarding))
            .WithoutCompany()
            .RequireRateLimiting(OnboardingRateLimit.Policy);
    }

    private static async Task<CreatedAtRoute<OnboardingResponse>> Onboarding(
        [FromBody] OnboardingRequest request,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        var result = await bus.InvokeAsync<OnboardingResponse>(
            new OnboardingCommand { Name = request.CompanyName, TimeZone = request.TimeZone },
            cancellationToken
        );
        return TypedResults.CreatedAtRoute(
            result,
            nameof(GetCompanyByIdEndpoint.GetCompanyById),
            new { id = result.Id }
        );
    }
}
