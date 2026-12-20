using System.Globalization;
using System.Threading.RateLimiting;
using AppointMe.Shared.Endpoints;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AppointMe.Api.RateLimiting;

internal static class RateLimitingExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppointMeRateLimiting()
        {
            return services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = (context, _) => WriteRejectionAsync(context);

                // Modules register their endpoints' policies. The per-client-IP limits that endpoints declare run here,
                // as the global limiter, so they are applied before any policy (see ClientRateLimit).
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ClientRateLimit.Partition);
            });
        }
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context)
    {
        var message = "Too many requests. Try again later.";
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            var minutes = (int)Math.Ceiling(retryAfter.TotalMinutes);
            message = minutes <= 1
                ? "Too many requests. Try again in a minute."
                : $"Too many requests. Try again in {minutes} minutes.";
        }

        var problemDetails = new ProblemDetails
        {
            Title = "Too Many Requests",
            Detail = "The request was rate limited",
            Status = StatusCodes.Status429TooManyRequests,
            Extensions =
            {
                ["error"] = message
            }
        };

        var problemDetailsService = context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails = problemDetails
        });
    }
}
