using AppointMe.Api.Authentication;
using AppointMe.Api.Tests.Authentication;
using AppointMe.Api.Wolverine.Middleware;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Principals;
using Microsoft.AspNetCore.Http;
using Wolverine;

namespace AppointMe.Api.Tests.Wolverine;

using Identity = AppointMe.Shared.Authentication.Identity;

public class IdentityBehaviorTests
{
    [Fact]
    public async Task should_run_as_the_system_when_the_sender_asked_for_it()
    {
        var envelope = new Envelope(new SomeCommand())
        {
            Headers =
            {
                [SystemCaller.Header] = SystemCaller.Value
            }
        };

        Assert.IsType<SystemIdentity>((await Load(envelope)).Value);
    }

    [Fact]
    public async Task should_run_as_the_user_of_the_request_when_nobody_asked_for_the_system()
    {
        Assert.IsType<UserIdentity>((await Load(new Envelope(new SomeCommand()))).Value);
    }

    private static Task<Identity> Load(Envelope envelope)
    {
        var httpContext = new DefaultHttpContext { User = SignedInUser.WithEmail("anna@example.test") };
        var httpIdentityResolver = new HttpIdentityResolver(
            new HttpContextAccessor { HttpContext = httpContext }, new StubUserIdentityRegistry());

        return IdentityBehavior.LoadAsync(envelope, httpIdentityResolver, CancellationToken.None);
    }

    private sealed record SomeCommand;
}
