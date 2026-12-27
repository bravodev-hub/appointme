using AppointMe.Crm.Customers.GetNewCustomerStats;
using AppointMe.Shared.Domain.Errors;

namespace AppointMe.Crm.Tests.Customers.GetNewCustomerStats;

public class GetNewCustomerStatsRequestTests
{
    private static readonly DateTimeOffset From = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_reject_a_daily_trend_longer_than_the_bucket_limit()
    {
        var request = new GetNewCustomerStatsRequest
        {
            From = From,
            To = From.AddYears(2),
            Bucket = "day",
            TimeZone = "Europe/London",
        };

        var error = Assert.Throws<ValidationException>(request.ToQuery);

        Assert.Equal("The period can't be longer than 400 days.", error.Message);
    }
}
