using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Endpoints;

/// <summary>
/// A limit per client IP on one endpoint, declared with <c>RequireClientRateLimit</c>. The API applies these limits as
/// its global limiter, which ASP.NET Core runs before the endpoint's own policy. So a request rejected by its IP limit
/// never counts against that policy, such as a cap across all clients, and one client can't use the cap up.
/// </summary>
public sealed record ClientRateLimit(int Permits, TimeSpan Window)
{
    /// <summary>
    /// The partition for a request: one budget per endpoint and client IP, or no limit when the endpoint declares none.
    /// </summary>
    public static RateLimitPartition<string> Partition(HttpContext context) =>
        context.GetEndpoint() is { } endpoint && endpoint.Metadata.GetMetadata<ClientRateLimit>() is { } limit
            ? RateLimitPartitions.FixedWindow(
                $"{endpoint.DisplayName} {RateLimitPartitions.ClientKey(context)}",
                limit.Permits,
                limit.Window
            )
            : RateLimitPartition.GetNoLimiter(string.Empty);
}
