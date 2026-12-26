using AppointMe.Booking.Database;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace AppointMe.Booking.Tests.Database;

public class BookingDbContextTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static readonly CompanyId OtherCompany = new(Guid.Parse("22222222-2222-2222-2222-222222222222"));

    [Fact]
    public void should_filter_appointments_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.Appointments);
    }

    [Fact]
    public void should_filter_attendees_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.Attendees);
    }

    [Fact]
    public void should_filter_service_providers_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.ServiceProviders);
    }

    // Entity Framework builds the filter once and reuses it, so it must not keep the company of the first message.
    private static void AssertFollowsTheMessage<TEntity>(Func<BookingDbContext, IQueryable<TEntity>> query)
    {
        Assert.Contains(Company.ToTenantId(), QueryFor(Company, query));
        Assert.Contains(OtherCompany.ToTenantId(), QueryFor(OtherCompany, query));
    }

    private static string QueryFor<TEntity>(CompanyId company, Func<BookingDbContext, IQueryable<TEntity>> query)
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>().UseSqlServer().Options;
        var messageContext = new TestMessageContext();
        messageContext.Envelope!.TenantId = company.ToTenantId();

        using var dbContext = new BookingDbContext(options, messageContext);
        return query(dbContext).ToQueryString();
    }
}
