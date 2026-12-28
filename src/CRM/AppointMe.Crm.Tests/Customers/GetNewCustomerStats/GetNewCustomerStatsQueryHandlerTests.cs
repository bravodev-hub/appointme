using AppointMe.Crm.Customers.GetNewCustomerStats;
using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Crm.Tests.Customers.GetNewCustomerStats;

public class GetNewCustomerStatsQueryHandlerTests
{
    private static readonly DateTimeOffset From = new(2026, 5, 4, 0, 0, 0, TimeSpan.Zero);

    private readonly GetNewCustomerStatsQueryHandler _handler = new(null!);

    [Fact]
    public async Task should_deny_when_principal_lacks_view_statistics_permission()
    {
        await Assert.ThrowsAsync<MissingPermissionException>(() => Handle(Week, new AnonymousPrincipal()));
    }

    [Fact]
    public async Task should_reject_a_daily_trend_longer_than_the_bucket_limit()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            Handle(Week with { To = From.AddYears(2) }, new SystemPrincipal())
        );

        Assert.Equal("The period can't be longer than 400 days.", error.Message);
    }

    private static GetNewCustomerStatsQuery Week =>
        new()
        {
            From = From,
            To = From.AddDays(7),
            CompareFrom = null,
            CompareTo = null,
            Bucket = "day",
            TimeZone = "Europe/London",
        };

    private Task<GetNewCustomerStatsResponse> Handle(GetNewCustomerStatsQuery query, Principal principal) =>
        _handler.HandleAsync(query, new CompanyId(NewId()), principal, CancellationToken.None);
}
