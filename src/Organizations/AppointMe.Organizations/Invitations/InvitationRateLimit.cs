using Microsoft.AspNetCore.RateLimiting;

namespace AppointMe.Organizations.Invitations;

// Inviting an employee and resending an invitation each email the invitee, so they share one budget per user.
internal static class InvitationRateLimit
{
    public const string Policy = "organizations.invitation-emails";

    public static void AddPolicy(RateLimiterOptions options) =>
        options.AddPolicy(Policy, context => RateLimitPartitions.PerUser(context, permits: 30, TimeSpan.FromHours(1)));
}
