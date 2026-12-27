using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Endpoints;

/// <summary>
/// Partitions for the rate-limiting policies a module registers. A limit per client IP is not a policy: declare it on
/// the endpoint with <c>RequireClientRateLimit</c>, so that it runs first (see <see cref="ClientRateLimit"/>).
/// </summary>
public static class RateLimitPartitions
{
    /// <summary>One budget per signed-in user. A request without a user is limited by its client IP.</summary>
    public static RateLimitPartition<string> PerUser(HttpContext context, int permits, TimeSpan window) =>
        FixedWindow(
            context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value is { Length: > 0 } userId
                ? $"user:{userId}"
                : ClientKey(context),
            permits,
            window
        );

    /// <summary>One budget shared by every caller.</summary>
    public static RateLimitPartition<string> AllClients(int permits, TimeSpan window) =>
        FixedWindow("all", permits, window);

    // The client IP after the forwarded-headers middleware. It is trusted from any peer (audit M-05), so a client
    // that reaches the origin directly can choose it; per-user limits don't have that weakness.
    internal static string ClientKey(HttpContext context) => $"ip:{context.Connection.RemoteIpAddress}";

    internal static RateLimitPartition<string> FixedWindow(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });
}
