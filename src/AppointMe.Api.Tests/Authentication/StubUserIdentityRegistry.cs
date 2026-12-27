using AppointMe.Identity.Contracts.Identity;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Users;

namespace AppointMe.Api.Tests.Authentication;

public sealed class StubUserIdentityRegistry : IUserIdentityRegistry
{
    public int Lookups { get; private set; }

    public Task<UserIdentity> GetOrRegister(AuthenticatedUser authenticatedUser, CancellationToken cancellationToken)
    {
        Lookups++;
        return Task.FromResult(
            new UserIdentity(new UserId(Guid.NewGuid()), authenticatedUser.Name, authenticatedUser.Email)
        );
    }
}
