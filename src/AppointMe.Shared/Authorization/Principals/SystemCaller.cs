using Wolverine;

namespace AppointMe.Shared.Authorization.Principals;

/// <summary>The header that runs a message as the system. It travels with the message, through the queue too.</summary>
public static class SystemCaller
{
    public const string Header = "caller";
    public const string Value = "system";

    public static bool Sent(Envelope envelope) => envelope.TryGetHeader(Header, out var caller) && caller == Value;
}
