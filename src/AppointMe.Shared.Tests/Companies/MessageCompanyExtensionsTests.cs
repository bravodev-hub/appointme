using AppointMe.Shared.Companies;
using JasperFx;
using Wolverine;

namespace AppointMe.Shared.Tests.Companies;

public class MessageCompanyExtensionsTests
{
    private static readonly CompanyId Company = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void should_take_the_company_from_the_message()
    {
        Assert.Equal(new ResolvedCompany(Company), MessageFor(Company.ToTenantId()).ResolveCompany().Value);
    }

    [Fact]
    public void should_need_no_company_when_the_message_says_so()
    {
        Assert.IsType<WithoutCompany>(MessageFor(TenantIds.WithoutCompany).ResolveCompany().Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(StorageConstants.DefaultTenantId)]
    public void should_be_unresolved_when_the_message_does_not_say_which_company_it_is_for(string? tenantId)
    {
        Assert.IsType<UnresolvedCompany>(MessageFor(tenantId).ResolveCompany().Value);
    }

    [Fact]
    public void should_be_unresolved_when_there_is_no_message()
    {
        Envelope? noMessage = null;

        Assert.IsType<UnresolvedCompany>(noMessage.ResolveCompany().Value);
    }

    [Fact]
    public void should_refuse_a_tenant_id_that_is_not_a_company()
    {
        Assert.Throws<FormatException>(() => MessageFor("not-a-company").ResolveCompany());
    }

    private static Envelope MessageFor(string? tenantId) => new(new object()) { TenantId = tenantId };
}
