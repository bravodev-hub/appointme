using AppointMe.Shared.Authentication;

namespace AppointMe.Shared.Authorization.Principals;

public interface ICurrentPrincipalResolver
{
    ValueTask<Principal> Resolve(Identity identity, CancellationToken cancellationToken);
}
