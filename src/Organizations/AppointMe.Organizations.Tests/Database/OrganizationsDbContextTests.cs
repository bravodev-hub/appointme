using AppointMe.Organizations.Database;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace AppointMe.Organizations.Tests.Database;

public class OrganizationsDbContextTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static readonly CompanyId OtherCompany = new(Guid.Parse("22222222-2222-2222-2222-222222222222"));

    [Fact]
    public void should_filter_employees_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.Employees);
    }

    [Fact]
    public void should_filter_invitations_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.Invitations);
    }

    [Fact]
    public void should_filter_permission_policies_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.PermissionPolicies);
    }

    [Fact]
    public void should_filter_role_permission_overrides_by_the_company_that_the_message_is_for()
    {
        AssertFollowsTheMessage(dbContext => dbContext.RolePermissionOverrides);
    }

    // Entity Framework builds the filter once and reuses it, so it must not keep the company of the first message.
    private static void AssertFollowsTheMessage<TEntity>(Func<OrganizationsDbContext, IQueryable<TEntity>> query)
    {
        Assert.Contains(Company.ToTenantId(), QueryFor(Company, query));
        Assert.Contains(OtherCompany.ToTenantId(), QueryFor(OtherCompany, query));
    }

    private static string QueryFor<TEntity>(CompanyId company, Func<OrganizationsDbContext, IQueryable<TEntity>> query)
    {
        var options = new DbContextOptionsBuilder<OrganizationsDbContext>().UseSqlServer().Options;
        var messageContext = new TestMessageContext();
        messageContext.Envelope!.TenantId = company.ToTenantId();

        using var dbContext = new OrganizationsDbContext(options, messageContext);
        return query(dbContext).ToQueryString();
    }
}
