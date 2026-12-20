using Microsoft.AspNetCore.RateLimiting;

namespace AppointMe.Identity.Signup;

// Signup makes the identity provider email any address. Each client IP gets its own limit on the endpoint, but a client
// can set its own IP (see RateLimitPartitions), so this policy also caps signups across all clients.
internal static class SignupRateLimit
{
    public const string Policy = "identity.signup";

    public static void AddPolicy(RateLimiterOptions options) =>
        options.AddPolicy(Policy, _ => RateLimitPartitions.AllClients(permits: 100, TimeSpan.FromHours(1)));
}
