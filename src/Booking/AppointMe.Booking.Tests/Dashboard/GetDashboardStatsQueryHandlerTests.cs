using AppointMe.Booking.Dashboard.GetDashboardStats;
using AppointMe.Shared.Authorization.Permissions;
using AppointMe.Shared.Authorization.Principals;

namespace AppointMe.Booking.Tests.Dashboard;

public class GetDashboardStatsQueryHandlerTests
{
    private static readonly DateTimeOffset From = new(2026, 5, 4, 0, 0, 0, TimeSpan.Zero);

    // Repositories are passed as null! on purpose: the permission check and the
    // validation must throw before any dependency is touched.
    private readonly GetDashboardStatsQueryHandler _handler = new(null!, null!);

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

    [Fact]
    public async Task should_apply_the_bucket_limit_to_the_compare_period()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(() =>
            Handle(Week with { CompareFrom = From.AddYears(-2), CompareTo = From }, new SystemPrincipal())
        );

        Assert.Equal("The period can't be longer than 400 days.", error.Message);
    }

    private static GetDashboardStatsQuery Week =>
        new()
        {
            From = From,
            To = From.AddDays(7),
            CompareFrom = null,
            CompareTo = null,
            Bucket = "day",
            TimeZone = "Europe/London",
        };

    private Task<GetDashboardStatsResponse> Handle(GetDashboardStatsQuery query, Principal principal) =>
        _handler.HandleAsync(query, new CompanyId(NewId()), principal, CancellationToken.None);
}
