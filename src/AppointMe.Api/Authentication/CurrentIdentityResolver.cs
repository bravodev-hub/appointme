namespace AppointMe.Api.Authentication;

using Identity = AppointMe.Shared.Authentication.Identity;

public sealed class CurrentIdentityResolver(
    ICurrentIdentity currentIdentity,
    HttpIdentityFactory httpIdentityFactory
) : IIdentityResolver
{
    public async ValueTask<Identity> Resolve(CancellationToken cancellationToken)
    {
        return currentIdentity.Identity ?? await httpIdentityFactory.Create(cancellationToken);
    }
}
