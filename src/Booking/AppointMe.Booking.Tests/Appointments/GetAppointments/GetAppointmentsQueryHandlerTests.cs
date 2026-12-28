using AppointMe.Booking.Appointments.GetAppointments;
using AppointMe.Shared.Authorization.Principals;

namespace AppointMe.Booking.Tests.Appointments.GetAppointments;

public class GetAppointmentsQueryHandlerTests
{
    private static readonly DateTimeOffset From = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task should_reject_a_range_longer_than_two_months()
    {
        var handler = new GetAppointmentsQueryHandler(null!);
        var query = new GetAppointmentsQuery { From = From, To = From.AddYears(1) };

        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            handler.HandleAsync(query, new CompanyId(NewId()), new SystemPrincipal(), CancellationToken.None)
        );

        Assert.Equal("The period can't be longer than 62 days.", error.Message);
    }
}
