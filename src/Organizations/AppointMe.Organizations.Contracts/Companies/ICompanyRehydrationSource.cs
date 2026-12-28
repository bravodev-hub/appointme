namespace AppointMe.Organizations.Contracts.Companies;

public interface ICompanyRehydrationSource
{
    Task<IReadOnlyList<CompanySnapshot>> GetAll(CancellationToken cancellationToken);
}
