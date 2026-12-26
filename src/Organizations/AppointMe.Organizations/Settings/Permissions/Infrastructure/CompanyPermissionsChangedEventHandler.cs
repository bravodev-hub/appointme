using AppointMe.Organizations.Contracts.Settings.Permissions.Events;

namespace AppointMe.Organizations.Settings.Permissions.Infrastructure;

public sealed class CompanyPermissionsChangedEventHandler(IMessageBus bus)
{
    public ValueTask HandleAsync(CompanyPermissionsChanged @event)
    {
        return bus.BroadcastAsSystem(new CompanyId(@event.CompanyId), new ClearPermissionsCacheCommand());
    }
}
