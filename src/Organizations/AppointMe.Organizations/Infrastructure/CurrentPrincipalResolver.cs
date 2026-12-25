namespace AppointMe.Organizations.Infrastructure;

public sealed class CurrentPrincipalResolver(
    IIdentityResolver identityResolver,
    ICurrentCompany currentCompany,
    MemberPrincipalFactory memberPrincipalFactory
) : ICurrentPrincipalResolver
{
    public async ValueTask<Principal> Resolve(CancellationToken cancellationToken)
    {
        var identity = await identityResolver.Resolve(cancellationToken);

        return identity switch
        {
            AnonymousIdentity => new AnonymousPrincipal(),
            SystemIdentity => new SystemPrincipal(),
            UserIdentity when currentCompany.Resolution is WithoutCompany => new UserPrincipal(),
            UserIdentity user => await memberPrincipalFactory.Create(user, cancellationToken),
        };
    }
}
