namespace AppointMe.Shared.Companies;

public static class CurrentCompanyExtensions
{
    extension(ICurrentCompany currentCompany)
    {
        public CompanyId RequireCompanyId()
        {
            return currentCompany.Resolution switch
            {
                ResolvedCompany company => company.CompanyId,
                WithoutCompany or UnresolvedCompany =>
                    throw new AccessDeniedException("This operation needs a company, but was called without one."),
            };
        }
    }
}
