using Microsoft.AspNetCore.Builder;

namespace AppointMe.Shared.Endpoints;

public static class ClientRateLimitExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        /// Limits each client IP to <paramref name="permits"/> requests to this endpoint per <paramref name="window"/>.
        /// The limit runs before the endpoint's rate-limiting policy, if it has one (see <see cref="ClientRateLimit"/>).
        /// </summary>
        public TBuilder RequireClientRateLimit(int permits, TimeSpan window) =>
            builder.WithMetadata(new ClientRateLimit(permits, window));
    }
}
