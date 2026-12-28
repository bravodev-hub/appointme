using AppointMe.Booking.Appointments;
using AppointMe.Booking.Dashboard.Database;

namespace AppointMe.Booking.Dashboard.GetPeakHours;

public sealed class GetPeakHoursQueryHandler(DashboardRepository repository)
{
    // Every appointment of the period is read, so the period is capped. The dashboard asks for four weeks.
    private static readonly TimeSpan MaxPeriod = TimeSpan.FromDays(366);

    public async Task<GetPeakHoursResponse> HandleAsync(
        GetPeakHoursQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.ViewStatistics);

        var period = DateTimeOffsetPeriod.Create(query.From, query.To, MaxPeriod);
        var timeZone = TimeZoneInfo.Create(query.TimeZone);
        var rows = await repository.GetAppointments(period, companyId, cancellationToken);

        return PeakHoursCalculator.Calculate(rows, period, timeZone);
    }
}
