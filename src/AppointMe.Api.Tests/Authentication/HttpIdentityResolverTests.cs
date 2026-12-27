using System.Security.Claims;
using AppointMe.Api.Authentication;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Domain.Errors;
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

    [Fact]
    public async Task should_refuse_a_user_whose_email_is_not_verified()
    {
        _httpContext.User = SignedInAs("anna@example.test", new Claim("email_verified", "false"));

        await Assert.ThrowsAsync<AccessDeniedException>(Resolve);
        Assert.Equal(0, _registry.Lookups);
    }

    [Fact]
    public async Task should_refuse_a_user_when_the_provider_does_not_say_whether_the_email_is_verified()
    {
        _httpContext.User = SignedInAs("anna@example.test");

        await Assert.ThrowsAsync<AccessDeniedException>(Resolve);
        Assert.Equal(0, _registry.Lookups);
    }

    private static ClaimsPrincipal SignedInAs(string email, params Claim[] claims) =>
        new(
            new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, email),
                    new Claim(ClaimTypes.Name, "Anna"),
                    new Claim(ClaimTypes.Email, email),
                    .. claims,
                ],
                authenticationType: "TestAuth"
            )
        );

    private async Task<Identity> Resolve() =>
        await new HttpIdentityResolver(new HttpContextAccessor { HttpContext = _httpContext }, _registry).Resolve(
            CancellationToken.None
        );
}
