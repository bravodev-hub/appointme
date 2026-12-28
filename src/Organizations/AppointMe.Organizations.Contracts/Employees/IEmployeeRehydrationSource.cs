using AppointMe.Shared.Companies;

namespace AppointMe.Organizations.Contracts.Employees;

public interface IEmployeeRehydrationSource
{
    Task<IReadOnlyList<EmployeeSnapshot>> GetAllByCompany(CompanyId companyId, CancellationToken cancellationToken);
}
