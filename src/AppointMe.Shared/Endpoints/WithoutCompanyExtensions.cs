using Microsoft.AspNetCore.Builder;

namespace AppointMe.Shared.Endpoints;

public static class WithoutCompanyExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        // Runs this endpoint with no active company, whatever company the request names
        public TBuilder WithoutCompany() => builder.WithMetadata(new WithoutCompanyMetadata());
    }
}
