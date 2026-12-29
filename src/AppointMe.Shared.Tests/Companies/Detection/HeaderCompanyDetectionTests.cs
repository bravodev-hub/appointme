using AppointMe.Shared.Companies;
using AppointMe.Shared.Companies.Detection;
using AppointMe.Shared.Identifiers;
using Microsoft.AspNetCore.Http;

namespace AppointMe.Shared.Tests.Companies.Detection;

public class HeaderCompanyDetectionTests
{
    private const string HeaderName = "X-Company-Id";

    [Fact]
    public void should_take_the_company_from_the_header()
    {
        var company = new CompanyId(Guid.CreateVersion7());

        Assert.Equal(company, Detect(new ResourceId<CompanyId>(company).ToString()));
    }

    [Theory]
    [InlineData("not-a-company-id")]
    [InlineData("01890a5d-ac96-774b-bcce-b302099a8057")]
    [InlineData("cus_01h455vb4pex5vsknk084sn02q")]
    public void should_find_no_company_when_the_header_is_not_a_company_id(string header)
    {
        Assert.Null(Detect(header));
    }

    private static CompanyId? Detect(string header)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HeaderName] = header;

        return new HeaderCompanyDetection(HeaderName).Detect(context);
    }
}
