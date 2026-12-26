using AppointMe.Crm.Database;
using AppointMe.Shared.Companies;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace AppointMe.Crm.Tests.Database;

public class CrmDbContextTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static readonly CompanyId OtherCompany = new(Guid.Parse("22222222-2222-2222-2222-222222222222"));

    // Entity Framework builds the filter once and reuses it, so it must not keep the company of the first message.
    [Fact]
    public void should_filter_customers_by_the_company_that_the_message_is_for()
    {
        Assert.Contains(Company.ToTenantId(), CustomersQueryFor(Company));
        Assert.Contains(OtherCompany.ToTenantId(), CustomersQueryFor(OtherCompany));
    }

    private static string CustomersQueryFor(CompanyId company)
    {
        var options = new DbContextOptionsBuilder<CrmDbContext>().UseSqlServer().Options;
        var messageContext = new TestMessageContext();
        messageContext.Envelope!.TenantId = company.ToTenantId();

        using var dbContext = new CrmDbContext(options, messageContext);
        return dbContext.Customers.ToQueryString();
    }
}
