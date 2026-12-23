using AppointMe.Shared.Companies;

namespace AppointMe.Shared.Tests.Companies;

public class CurrentCompanyTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private readonly CurrentCompany _currentCompany = new();

    [Fact]
    public void should_not_be_resolved_until_someone_says_which_company()
    {
        Assert.IsType<UnresolvedCompany>(_currentCompany.Resolution.Value);
    }

    [Fact]
    public void should_return_to_the_previous_resolution()
    {
        using (_currentCompany.Change(new ResolvedCompany(Company)))
        {
            using (_currentCompany.Change(new WithoutCompany()))
            {
                Assert.IsType<WithoutCompany>(_currentCompany.Resolution.Value);
            }

            Assert.Equal(new ResolvedCompany(Company), _currentCompany.Resolution.Value);
        }

        Assert.IsType<UnresolvedCompany>(_currentCompany.Resolution.Value);
    }
}
