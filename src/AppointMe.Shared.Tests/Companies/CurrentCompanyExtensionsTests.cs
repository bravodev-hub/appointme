using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Tests.Companies;

public class CurrentCompanyExtensionsTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private readonly CurrentCompany _currentCompany = new();

    [Fact]
    public void should_give_the_id_of_the_resolved_company()
    {
        using var _ = _currentCompany.Change(new ResolvedCompany(Company));

        Assert.Equal(Company, _currentCompany.RequireCompanyId());
    }

    [Fact]
    public void should_refuse_work_that_runs_without_a_company()
    {
        using var _ = _currentCompany.Change(new WithoutCompany());

        Assert.Throws<AccessDeniedException>(() => _currentCompany.RequireCompanyId());
    }

    [Fact]
    public void should_refuse_when_the_company_is_unresolved()
    {
        using var _ = _currentCompany.Change(new UnresolvedCompany());

        Assert.Throws<AccessDeniedException>(() => _currentCompany.RequireCompanyId());
    }
}
