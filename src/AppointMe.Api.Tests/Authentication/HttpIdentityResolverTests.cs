using System.Security.Claims;
using AppointMe.Api.Authentication;
using AppointMe.Identity.Contracts.Identity;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Users;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Api.Tests.Authentication;

using Identity = AppointMe.Shared.Authentication.Identity;

public class HttpIdentityResolverTests
{
    private readonly DefaultHttpContext _httpContext = new();
    private readonly CountingRegistry _registry = new();

    [Fact]
    public async Task should_look_the_user_up_once_per_request()
    {
        _httpContext.User = SignedIn("anna");

        var first = await Resolve();
        var second = await Resolve();

        Assert.Equal(first.Value, second.Value);
        Assert.Equal(1, _registry.Lookups);
    }

    [Fact]
    public async Task should_look_up_the_new_user_when_the_request_gets_another_one()
    {
        _httpContext.User = SignedIn("anna");
        await Resolve();

        _httpContext.User = SignedIn("bob");
        var identity = await Resolve();

        Assert.Equal("bob@example.test", Assert.IsType<UserIdentity>(identity.Value).Email.Value);
    }

    private async Task<Identity> Resolve() =>
        await new HttpIdentityResolver(new HttpContextAccessor { HttpContext = _httpContext }, _registry)
            .Resolve(CancellationToken.None);

    private static ClaimsPrincipal SignedIn(string name) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, name),
        new Claim(ClaimTypes.Name, name),
        new Claim(ClaimTypes.Email, $"{name}@example.test"),
    ], authenticationType: "TestAuth"));

    private sealed class CountingRegistry : IUserIdentityRegistry
    {
        public int Lookups { get; private set; }

        public Task<UserIdentity> GetOrRegister(AuthenticatedUser authenticatedUser, CancellationToken cancellationToken)
        {
            Lookups++;
            return Task.FromResult(new UserIdentity(new UserId(Guid.NewGuid()), authenticatedUser.Name, authenticatedUser.Email));
        }
    }
}
