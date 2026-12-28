using AppointMe.Crm.Customers.Database;

namespace AppointMe.Crm.Customers.GetNewCustomerStats;

public sealed class GetNewCustomerStatsQueryHandler(CustomersRepository repository)
{
    public async Task<GetNewCustomerStatsResponse> HandleAsync(
        GetNewCustomerStatsQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(CustomerPermissions.ViewStatistics);

        var bucket = StatsBucket.Parse(query.Bucket);
        var period = DateTimeOffsetPeriod.Create(query.From, query.To, bucket.MaxPeriod);
        var comparePeriod = DateTimeOffsetPeriod.CreateOrNull(query.CompareFrom, query.CompareTo, bucket.MaxPeriod);
        var timeZone = TimeZoneInfo.Create(query.TimeZone);

        var registrations = await repository.GetRegistrationDates(period, companyId, cancellationToken);
        var compareRegistrations = comparePeriod is not null
            ? await repository.GetRegistrationDates(comparePeriod, companyId, cancellationToken)
            : null;

        return NewCustomerStatsCalculator.Calculate(
            registrations,
            compareRegistrations,
            period,
            comparePeriod,
            bucket,
            timeZone
        );
    }
}
