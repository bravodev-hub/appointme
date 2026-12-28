using AppointMe.Organizations.Companies.Database;
using AppointMe.Organizations.Database;
using AppointMe.Organizations.Employees.Database;

namespace AppointMe.Organizations.Companies.GetCompanyById;

public sealed class GetCompanyByIdQueryHandler(OrganizationsDbContext dbContext)
{
    public async Task<CompanyDto> HandleAsync(
        GetCompanyByIdQuery query,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        if (identity is not UserIdentity user)
        {
            throw new AccessDeniedException("User is not authenticated");
        }

        // Only a company that the user is a member of; any other one is not found.
        var company = await dbContext
            .Employees.AsNoTracking()
            .IgnoreQueryFilters([EmployeeFilters.CompanyId])
            .Where(employee => employee.UserId == user.Id)
            .Join(dbContext.Companies, employee => employee.CompanyId, company => company.Id, (_, company) => company)
            .LoadAsync(new CompanyId(query.CompanyId), cancellationToken);

        return new CompanyDto
        {
            Id = company.Id.Value,
            Name = company.Name.Value,
            TimeZone = company.TimeZone.Id,
        };
    }
}
