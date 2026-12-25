using AppointMe.Api.Wolverine.HandlerContext;
using AppointMe.Shared.Authentication;
using AppointMe.Shared.Authorization.Principals;
using Wolverine;

namespace AppointMe.Api.Tests.Wolverine;

public class SystemContextBehaviorTests
{
    private readonly CurrentIdentity _currentIdentity = new();
    private readonly CurrentPrincipal _currentPrincipal = new();

    [Fact]
    public void should_run_as_the_system_when_the_sender_asked_for_it()
    {
        var envelope = new Envelope(new SomeCommand())
        {
            Headers =
            {
                [SystemCaller.Header] = SystemCaller.Value
            }
        };

        SystemContextBehavior.Apply(envelope, _currentIdentity, _currentPrincipal);

        Assert.IsType<SystemIdentity>(_currentIdentity.Identity?.Value);
        Assert.IsType<SystemPrincipal>(_currentPrincipal.Principal?.Value);
    }

    [Fact]
    public void should_not_run_as_the_system_when_nobody_asked_for_it()
    {
        SystemContextBehavior.Apply(new Envelope(new SomeCommand()), _currentIdentity, _currentPrincipal);

        Assert.Null(_currentIdentity.Identity);
        Assert.Null(_currentPrincipal.Principal);
    }

    private sealed record SomeCommand;
}
