using Microsoft.AspNetCore.RateLimiting;

namespace AppointMe.Organizations.Companies.Onboarding;

// Onboarding creates a company and can seed demo data.
internal static class OnboardingRateLimit
{
    public const string Policy = "organizations.onboarding";

    public static void AddPolicy(RateLimiterOptions options) =>
        options.AddPolicy(Policy, context => RateLimitPartitions.PerUser(context, permits: 5, TimeSpan.FromHours(1)));
}
