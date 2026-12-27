namespace AppointMe.Shared.Companies;

public static class CompanyResolutionExtensions
{
    extension(CompanyResolution company)
    {
        public CompanyId RequireCompanyId()
        {
            return company switch
            {
                ResolvedCompany resolved => resolved.CompanyId,
                WithoutCompany => throw new AccessDeniedException(
                    "This operation needs a company, but was called without one."
                ),
                UnresolvedCompany => throw new AccessDeniedException(
                    "This operation was called without saying which company it is for."
                ),
            };
        }
    }
}
