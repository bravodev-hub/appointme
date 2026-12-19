using AppointMe.Booking.Appointments.GetAppointments;

namespace AppointMe.Booking.Tests.Appointments.GetAppointments;

public class GetAppointmentsRequestTests
{
    private static readonly DateTimeOffset From = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_accept_the_six_weeks_of_the_calendar_month_view()
    {
        var query = new GetAppointmentsRequest { From = From, To = From.AddDays(42) }.ToQuery();

        Assert.Equal(From.AddDays(42), query.Period.End);
    }

    [Fact]
    public void should_reject_a_range_longer_than_two_months()
    {
        var request = new GetAppointmentsRequest { From = From, To = From.AddYears(1) };

        var error = Assert.Throws<ValidationException>(request.ToQuery);

        Assert.Equal("The period can't be longer than 62 days.", error.Message);
    }
}
