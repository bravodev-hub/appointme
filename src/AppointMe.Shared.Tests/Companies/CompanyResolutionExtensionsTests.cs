using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Tests.Companies;

public class CompanyResolutionExtensionsTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void should_give_the_id_of_the_resolved_company()
    {
        CompanyResolution company = new ResolvedCompany(Company);

        Assert.Equal(Company, company.RequireCompanyId());
    }

    [Fact]
    public void should_refuse_work_that_runs_without_a_company()
    {
        CompanyResolution company = new WithoutCompany();

        Assert.Throws<AccessDeniedException>(() => company.RequireCompanyId());
    }

    [Fact]
    public void should_refuse_when_the_company_is_unresolved()
    {
        CompanyResolution company = new UnresolvedCompany();

        Assert.Throws<AccessDeniedException>(() => company.RequireCompanyId());
    }
}
