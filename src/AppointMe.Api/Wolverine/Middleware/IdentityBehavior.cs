using AppointMe.Api.Authentication;
using Wolverine;

namespace AppointMe.Api.Wolverine.Middleware;

using Identity = AppointMe.Shared.Authentication.Identity;

public static class IdentityBehavior
{
    public static async Task<Identity> LoadAsync(
        Envelope envelope,
        HttpIdentityResolver httpIdentityResolver,
        CancellationToken cancellationToken
    )
    {
        return SystemCaller.Sent(envelope)
            ? new SystemIdentity()
            : await httpIdentityResolver.Resolve(cancellationToken);
    }
}
