using Wolverine;

namespace AppointMe.Api.Wolverine.HandlerContext;

using Identity = AppointMe.Shared.Authentication.Identity;

public static class IdentityContextBehavior
{
    public static async Task<Identity> Load(Envelope envelope, IIdentityResolver identityResolver,
        CancellationToken cancellationToken)
    {
        return SystemCaller.Sent(envelope)
            ? new SystemIdentity()
            : await identityResolver.Resolve(cancellationToken);
    }
}
