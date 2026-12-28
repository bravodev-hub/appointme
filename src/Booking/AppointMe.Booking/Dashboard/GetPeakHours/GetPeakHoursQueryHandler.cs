using AppointMe.Booking.Appointments;
using AppointMe.Booking.Dashboard.Database;

namespace AppointMe.Booking.Dashboard.GetPeakHours;

public sealed class GetPeakHoursQueryHandler(DashboardRepository repository)
{
    public async Task<GetPeakHoursResponse> HandleAsync(
        GetPeakHoursQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.ViewStatistics);

        var period = DateTimeOffsetPeriod.Create(query.From, query.To);
        var timeZone = TimeZoneInfo.Create(query.TimeZone);
        var rows = await repository.GetAppointmentRows(period, companyId, cancellationToken);

        return PeakHoursCalculator.Calculate(rows, period, timeZone);
    }
}
