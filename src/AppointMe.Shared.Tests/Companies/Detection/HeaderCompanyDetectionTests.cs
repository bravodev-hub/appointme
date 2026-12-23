using AppointMe.Shared.Companies;
using AppointMe.Shared.Companies.Detection;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Tests.Companies.Detection;

public class HeaderCompanyDetectionTests
{
    private const string HeaderName = "X-Company-Id";

    [Fact]
    public void should_take_the_company_from_the_header()
    {
        var company = new CompanyId(Guid.CreateVersion7());

        Assert.Equal(company, Detect(company.Value.ToString()));
    }

    [Fact]
    public void should_find_no_company_when_the_header_is_not_a_company_id()
    {
        Assert.Null(Detect("not-a-company-id"));
    }

    private static CompanyId? Detect(string header)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = header;

        return new HeaderCompanyDetection(HeaderName).Detect(context);
    }
}
