using AppointMe.Organizations.Contracts.Settings.Permissions.Events;
using AppointMe.Organizations.Settings.Permissions.ClearPermissionsCache;
using Wolverine;

namespace AppointMe.Organizations.Tests.Permissions;

public class CompanyPermissionsChangedEventHandlerTests
{
    [Fact]
    public async Task should_clear_the_cache_of_the_company_on_every_node()
    {
        var companyId = new CompanyId(Guid.CreateVersion7());
        var bus = new TestMessageContext();

        await new CompanyPermissionsChangedEventHandler(bus).HandleAsync(
            new CompanyPermissionsChanged(companyId.Value, ChangedByUserId: null)
        );

        var envelope = bus.BroadcastToAllNodes.ShouldHaveEnvelopeForMessageType<ClearPermissionsCacheCommand>();
        Assert.Equal(companyId.ToTenantId(), envelope.TenantId);
    }
}
