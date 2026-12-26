using AppointMe.Shared.Authentication;
using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Authorization.Principals;

public interface IPrincipalResolver
{
    ValueTask<Principal> Resolve(CompanyResolution company, Identity identity, CancellationToken cancellationToken);
}
