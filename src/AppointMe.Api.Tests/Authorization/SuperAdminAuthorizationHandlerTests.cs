using System.Security.Claims;
using AppointMe.Api.Authentication;
using AppointMe.Api.Authorization;
using AppointMe.Api.Tests.Authentication;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Configuration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Api.Tests.Authorization;

public class SuperAdminAuthorizationHandlerTests
{
    private static readonly SuperAdminRegistry Registry = new(["demo@appointme.dev"], new DemoOptions());

    private static async Task<bool> Evaluate(ClaimsPrincipal user)
    {
        var httpContext = new DefaultHttpContext { User = user };
        var httpIdentityResolver = new HttpIdentityResolver(
            new HttpContextAccessor { HttpContext = httpContext },
            new StubUserIdentityRegistry()
        );

        var handler = new SuperAdminAuthorizationHandler(httpIdentityResolver, Registry);
        var context = new AuthorizationHandlerContext([new SuperAdminRequirement()], user, resource: null);

        await handler.HandleAsync(context);

        return context.HasSucceeded;
    }

    [Fact]
    public async Task should_succeed_when_user_email_is_super_admin()
    {
        Assert.True(await Evaluate(SignedInUser.WithEmail("demo@appointme.dev")));
    }

    [Fact]
    public async Task should_not_succeed_when_user_email_is_not_super_admin()
    {
        Assert.False(await Evaluate(SignedInUser.WithEmail("someone-else@appointme.dev")));
    }

    [Fact]
    public async Task should_not_succeed_when_nobody_is_signed_in()
    {
        Assert.False(await Evaluate(new ClaimsPrincipal()));
    }
}
