using AppointMe.Booking.Dashboard.GetPeakHours;
using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Principals;

namespace AppointMe.Booking.Tests.Dashboard;

public class GetPeakHoursQueryHandlerTests
{
    [Fact]
    public async Task should_deny_when_principal_lacks_view_statistics_permission()
    {
        var handler = new GetPeakHoursQueryHandler(null!);
        var query = new GetPeakHoursQuery
        {
            From = new DateTimeOffset(2026, 4, 13, 0, 0, 0, TimeSpan.Zero),
            To = new DateTimeOffset(2026, 5, 11, 0, 0, 0, TimeSpan.Zero),
            TimeZone = "Europe/London",
        };

        await Assert.ThrowsAsync<MissingPermissionException>(() =>
            handler.HandleAsync(query, new CompanyId(NewId()), new AnonymousPrincipal(), CancellationToken.None)
        );
    }
}
