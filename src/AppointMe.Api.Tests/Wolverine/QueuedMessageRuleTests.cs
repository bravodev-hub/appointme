using AppointMe.Api.Wolverine.HandlerContext;
using AppointMe.Shared.Authorization.Principals;
using Wolverine;
using Wolverine.Persistence.Durability;

namespace AppointMe.Api.Tests.Wolverine;

public class QueuedMessageRuleTests
{
    private readonly QueuedMessageRule _rule = new();

    [Fact]
    public void should_refuse_a_message_that_is_not_sent_as_the_system()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => _rule.Modify(new Envelope(new SomeCommand())));

        Assert.Contains(nameof(SomeCommand), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void should_accept_a_message_sent_as_the_system()
    {
        _rule.Modify(new Envelope(new SomeCommand())
        {
            Headers =
            {
                [SystemCaller.Header] = SystemCaller.Value
            }
        });
    }

    [Fact]
    public void should_accept_a_reply()
    {
        _rule.Modify(new Envelope(new SomeReply())
        {
            IsResponse = true
        });
    }

    [Fact]
    public void should_accept_a_command_of_wolverine_itself()
    {
        _rule.Modify(new Envelope(new PersistHandled(new Envelope())));
    }

    private sealed record SomeCommand;

    private sealed record SomeReply;
}
