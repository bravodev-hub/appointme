using AppointMe.Api.Wolverine.HandlerContext;
using AppointMe.Shared.Companies;
using AppointMe.Shared.Domain.Errors;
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

    [Fact]
    public void should_keep_the_current_company_when_the_message_says_nothing()
    {
        _currentCompany.Change(new ResolvedCompany(Company));

        TenantContextBehavior.Apply(_currentCompany, new Envelope(new SomeCommand()));

        Assert.Equal(new ResolvedCompany(Company), _currentCompany.Resolution.Value);
    }

    [Fact]
    public void should_refuse_a_message_when_nobody_said_which_company_it_is_for()
    {
        Assert.Throws<AccessDeniedException>(() =>
            TenantContextBehavior.Apply(_currentCompany, new Envelope(new SomeCommand())));
    }

    [Fact]
    public void should_accept_a_message_when_the_request_needs_no_company()
    {
        _currentCompany.Change(new WithoutCompany());

        TenantContextBehavior.Apply(_currentCompany, new Envelope(new SomeCommand()));

        Assert.IsType<WithoutCompany>(_currentCompany.Resolution.Value);
    }

    [Fact]
    public void should_refuse_a_tenant_id_that_is_not_a_company()
    {
        var envelope = new Envelope(new SomeCommand()) { TenantId = "not-a-company" };

        Assert.Throws<FormatException>(() => TenantContextBehavior.Apply(_currentCompany, envelope));
    }

    private sealed record SomeCommand;
}
