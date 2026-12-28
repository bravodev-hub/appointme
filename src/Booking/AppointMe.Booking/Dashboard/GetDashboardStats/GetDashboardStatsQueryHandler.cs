using AppointMe.Booking.Appointments;
using AppointMe.Booking.Dashboard.Database;
using AppointMe.Booking.ServiceProviders.Database;

namespace AppointMe.Booking.Dashboard.GetDashboardStats;

public sealed class GetDashboardStatsQueryHandler(
    DashboardRepository repository,
    ServiceProvidersRepository providersRepository
)
{
    public async Task<GetDashboardStatsResponse> HandleAsync(
        GetDashboardStatsQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.ViewStatistics);

        var bucket = StatsBucket.Parse(query.Bucket);
        var period = DateTimeOffsetPeriod.Create(query.From, query.To, bucket.MaxPeriod);
        var comparePeriod = DateTimeOffsetPeriod.CreateOrNull(query.CompareFrom, query.CompareTo, bucket.MaxPeriod);
        var timeZone = TimeZoneInfo.Create(query.TimeZone);

        var rows = await repository.GetAppointmentRows(period, companyId, cancellationToken);
        var compareRows = comparePeriod is not null
            ? await repository.GetAppointmentRows(comparePeriod, companyId, cancellationToken)
            : null;
        var providers = await providersRepository.GetAll(companyId, cancellationToken);

        return DashboardStatsCalculator.Calculate(
            rows,
            compareRows,
            providers,
            period,
            comparePeriod,
            bucket,
            timeZone
        );
    }
}
