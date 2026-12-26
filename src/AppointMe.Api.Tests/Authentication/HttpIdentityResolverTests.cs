using AppointMe.Api.Authentication;
using AppointMe.Shared.Authentication;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Api.Tests.Authentication;

using Identity = AppointMe.Shared.Authentication.Identity;

public class HttpIdentityResolverTests
{
    private readonly DefaultHttpContext _httpContext = new();
    private readonly StubUserIdentityRegistry _registry = new();

    [Fact]
    public async Task should_look_the_user_up_once_per_request()
    {
        _httpContext.User = SignedInUser.WithEmail("anna@example.test");

        var first = await Resolve();
        var second = await Resolve();

        Assert.Equal(first.Value, second.Value);
        Assert.Equal(1, _registry.Lookups);
    }

    [Fact]
    public async Task should_look_up_the_new_user_when_the_request_gets_another_one()
    {
        _httpContext.User = SignedInUser.WithEmail("anna@example.test");
        await Resolve();

        _httpContext.User = SignedInUser.WithEmail("bob@example.test");
        var identity = await Resolve();

        Assert.Equal("bob@example.test", Assert.IsType<UserIdentity>(identity.Value).Email.Value);
    }

    private async Task<Identity> Resolve() =>
        await new HttpIdentityResolver(new HttpContextAccessor { HttpContext = _httpContext }, _registry)
            .Resolve(CancellationToken.None);
}
