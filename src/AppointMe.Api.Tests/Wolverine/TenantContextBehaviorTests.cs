using AppointMe.Api.Wolverine.HandlerContext;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain.Errors;
using JasperFx;
using Wolverine;

namespace AppointMe.Api.Tests.Wolverine;

public class TenantContextBehaviorTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private readonly CurrentCompany _currentCompany = new();

    [Fact]
    public void should_take_the_company_from_the_message()
    {
        TenantContextBehavior.Apply(_currentCompany, new Envelope(new SomeCommand())
        {
            TenantId = Company.ToTenantId()
        });

        Assert.Equal(new ResolvedCompany(Company), _currentCompany.Resolution.Value);
    }

    [Fact]
    public void should_run_without_a_company_when_the_message_says_so()
    {
        TenantContextBehavior.Apply(_currentCompany, new Envelope(new SomeCommand())
        {
            TenantId = TenantIds.WithoutCompany
        });

        Assert.IsType<WithoutCompany>(_currentCompany.Resolution.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(StorageConstants.DefaultTenantId)]
    public void should_refuse_a_message_that_does_not_say_which_company_it_is_for(string? tenantId)
    {
        _currentCompany.Change(new ResolvedCompany(Company));

        Assert.Throws<AccessDeniedException>(() =>
            TenantContextBehavior.Apply(_currentCompany, new Envelope(new SomeCommand()) { TenantId = tenantId }));
    }

    [Fact]
    public void should_refuse_a_tenant_id_that_is_not_a_company()
    {
        var envelope = new Envelope(new SomeCommand()) { TenantId = "not-a-company" };

        Assert.Throws<FormatException>(() => TenantContextBehavior.Apply(_currentCompany, envelope));
    }

    private sealed record SomeCommand;
}
