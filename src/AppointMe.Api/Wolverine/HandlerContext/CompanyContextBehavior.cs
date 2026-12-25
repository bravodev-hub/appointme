namespace AppointMe.Api.Wolverine.HandlerContext;

public static class CompanyContextBehavior
{
    public static CompanyId Load(ICurrentCompany currentCompany)
    {
        return currentCompany.RequireCompanyId();
    }
}
