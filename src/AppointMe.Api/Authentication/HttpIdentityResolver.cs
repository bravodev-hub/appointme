using AppointMe.Identity.Contracts.Identity;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Api.Authentication;

using Identity = AppointMe.Shared.Authentication.Identity;

public sealed class HttpIdentityResolver(
    IHttpContextAccessor httpContextAccessor,
    IUserIdentityRegistry userIdentityRegistry
)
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

        var authenticatedUser = principal.ToAuthenticatedUser();

        // Invitations and super-admin rights go by the address, so it has to belong to the user.
        if (!authenticatedUser.IsEmailVerified)
        {
            throw new AccessDeniedException("The email address isn't verified");
        }

        var user = await userIdentityRegistry.GetOrRegister(authenticatedUser, cancellationToken);
        httpContext.Items[principal] = user;
        return user;
    }
}
