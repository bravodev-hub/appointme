using Wolverine;

namespace AppointMe.Api.Wolverine.HandlerContext;

public static class SystemContextBehavior
{
    public static void Apply(Envelope envelope, ICurrentIdentity currentIdentity, ICurrentPrincipal currentPrincipal)
    {
        if (!SystemCaller.Sent(envelope))
        {
            return;
        }

        currentIdentity.Change(new SystemIdentity());
        currentPrincipal.Change(new SystemPrincipal());
    }
}
