using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AppointMe.Api.HealthChecks;

public static class HealthCheckExtensions
{
    private const string ReadinessPath = "/health";

    private const string LivenessPath = "/alive";

    private const string LiveTag = "live";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppointMeHealthChecks()
        {
            services
                .AddHealthChecks()
                .AddCheck("self", () => HealthCheckResult.Healthy(), tags: [LiveTag])
                .AddCheck<DatabaseHealthCheck>("database", timeout: TimeSpan.FromSeconds(5));

            return services;
        }
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        public IEndpointRouteBuilder MapAppointMeHealthChecks()
        {
            endpoints.MapHealthChecks(ReadinessPath).AllowAnonymous();
            endpoints
                .MapHealthChecks(
                    LivenessPath,
                    new HealthCheckOptions { Predicate = registration => registration.Tags.Contains(LiveTag) }
                )
                .AllowAnonymous();

            return endpoints;
        }
    }

    public static bool IsHealthCheckPath(PathString path)
    {
        return path.StartsWithSegments(ReadinessPath) || path.StartsWithSegments(LivenessPath);
    }
}
