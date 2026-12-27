namespace AppointMe.Organizations.Infrastructure;

public sealed class PrincipalResolver(MemberPrincipalFactory memberPrincipalFactory) : IPrincipalResolver
{
    public async ValueTask<Principal> Resolve(
        CompanyResolution company,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        return identity switch
        {
            AnonymousIdentity => new AnonymousPrincipal(),
            SystemIdentity => new SystemPrincipal(),
            UserIdentity user when company is ResolvedCompany resolved => await memberPrincipalFactory.Create(
                user,
                resolved.CompanyId,
                cancellationToken
            ),
            UserIdentity => new UserPrincipal(),
        };
    }
}
