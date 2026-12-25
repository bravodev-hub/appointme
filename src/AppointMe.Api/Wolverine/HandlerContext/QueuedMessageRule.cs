using Wolverine;
using Wolverine.Runtime.Agents;

namespace AppointMe.Api.Wolverine.HandlerContext;

/// <summary>
/// The queue keeps the company of a message, but not its user. So only a message sent as the system can go there, and a
/// user's command is refused where it is sent. A command run with <c>InvokeAsync</c> isn't queued, so it never gets here.
/// </summary>
public sealed class QueuedMessageRule : IEnvelopeRule
{
    public void Modify(Envelope envelope)
    {
        if (SystemCaller.Sent(envelope) || IsWolverinesOwn(envelope))
        {
            return;
        }

        throw new InvalidOperationException(
            $"{envelope.MessageType} can't be queued, because the queue doesn't keep its user. Run it with InvokeAsync, " +
            "or raise an event. Code without a user sends it with AsSystem.");
    }

    // The nodes of a cluster send each other commands, and reply to them.
    private static bool IsWolverinesOwn(Envelope envelope) => envelope.Message is IAgentCommand || envelope.IsResponse;
}
