using Wolverine;

namespace AppointMe.Api.Wolverine.Middleware;

public static class CompanyBehavior
{
    public static CompanyResolution Resolve(Envelope envelope)
    {
        return envelope.ResolveCompany();
    }

    public static CompanyId Require(CompanyResolution company)
    {
        return company.RequireCompanyId();
    }
}
