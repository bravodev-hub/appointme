using AppointMe.Booking.Dashboard.GetDashboardStats;

namespace AppointMe.Booking.Tests.Dashboard;

public class GetDashboardStatsRequestTests
{
    private static readonly DateTimeOffset LeapYearStart = new(2028, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_accept_a_year_of_daily_buckets()
    {
        var query = Request(LeapYearStart, LeapYearStart.AddYears(1), "day").ToQuery();

        Assert.Equal(StatsBucket.Day, query.Bucket);
    }

    [Fact]
    public void should_reject_a_daily_trend_longer_than_the_bucket_limit()
    {
        var error = Assert.Throws<ValidationException>(() =>
            Request(LeapYearStart, LeapYearStart.AddYears(2), "day").ToQuery()
        );

        Assert.Equal("The period can't be longer than 400 days.", error.Message);
    }

    [Fact]
    public void should_allow_a_longer_period_with_larger_buckets()
    {
        var query = Request(LeapYearStart, LeapYearStart.AddYears(20), "month").ToQuery();

        Assert.Equal(LeapYearStart.AddYears(20), query.Period.End);
    }

    [Fact]
    public void should_apply_the_bucket_limit_to_the_compare_period()
    {
        var request = new GetDashboardStatsRequest
        {
            From = LeapYearStart,
            To = LeapYearStart.AddDays(7),
            CompareFrom = LeapYearStart.AddYears(-2),
            CompareTo = LeapYearStart,
            Bucket = "day",
            TimeZone = "Europe/London",
        };

        Assert.Throws<ValidationException>(request.ToQuery);
    }

    private static GetDashboardStatsRequest Request(DateTimeOffset from, DateTimeOffset to, string bucket) =>
        new()
        {
            From = from,
            To = to,
            Bucket = bucket,
            TimeZone = "Europe/London",
        };
}
