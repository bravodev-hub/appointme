using AppointMe.Identity.Contracts.Identity;

namespace AppointMe.Api.Authentication;

using Identity = AppointMe.Shared.Authentication.Identity;

public sealed class HttpIdentityResolver(
    IHttpContextAccessor httpContextAccessor,
    IUserIdentityRegistry userIdentityRegistry
) : IIdentityResolver
{
    public async ValueTask<Identity> Resolve(CancellationToken cancellationToken)
    {
        if (httpContextAccessor.HttpContext is not { User: { Identity.IsAuthenticated: true } principal } httpContext)
        {
            return new AnonymousIdentity();
        }

        // Remembered per signed-in user, so a request that signs in as somebody else gets the new one.
        if (httpContext.Items[principal] is UserIdentity remembered)
        {
            return remembered;
        }

        var user = await userIdentityRegistry.GetOrRegister(principal.ToAuthenticatedUser(), cancellationToken);
        httpContext.Items[principal] = user;
        return user;
    }
}
