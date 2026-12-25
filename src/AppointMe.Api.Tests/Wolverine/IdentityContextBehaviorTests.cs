using AppointMe.Api.Wolverine.HandlerContext;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Principals;
using Wolverine;

namespace AppointMe.Api.Tests.Wolverine;

using Identity = AppointMe.Shared.Authentication.Identity;

public class IdentityContextBehaviorTests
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
    public async Task should_run_as_the_caller_when_nobody_asked_for_the_system()
    {
        Assert.IsType<AnonymousIdentity>((await Load(new Envelope(new SomeCommand()))).Value);
    }

    private static Task<Identity> Load(Envelope envelope) =>
        IdentityContextBehavior.Load(envelope, new StubIdentityResolver(new AnonymousIdentity()), CancellationToken.None);

    private sealed record SomeCommand;

    private sealed class StubIdentityResolver(Identity caller) : IIdentityResolver
    {
        public ValueTask<Identity> Resolve(CancellationToken cancellationToken) => ValueTask.FromResult(caller);
    }
}
