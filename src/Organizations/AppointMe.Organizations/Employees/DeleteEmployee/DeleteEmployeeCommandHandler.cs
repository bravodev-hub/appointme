using AppointMe.Organizations.Companies;
using AppointMe.Organizations.Companies.Database;
using AppointMe.Organizations.Database;
using AppointMe.Organizations.Employees.Database;

namespace AppointMe.Organizations.Employees.DeleteEmployee;

public sealed class DeleteEmployeeCommandHandler(OrganizationsDbContext dbContext)
{
    public async Task HandleAsync(
        DeleteEmployeeCommand command,
        CompanyId companyId,
        Principal principal,
        Identity identity,
        CancellationToken cancellationToken
    )
    {
        principal.Require(EmployeePermissions.Remove);

        var employee = await dbContext.Employees.LoadAsync(
            new EmployeeId(command.EmployeeId),
            companyId,
            cancellationToken
        );
        if (identity is UserIdentity currentUser && employee.UserId == currentUser.Id)
        {
            throw new ValidationException("You cannot remove yourself from the company.");
        }

        var company = await dbContext.Companies.LoadAsync(companyId, cancellationToken);

        employee.Delete(
            company.LockedRolesFor(employee.Id).ToHashSet(),
            canManageSystemRoles: principal.HasPermission(EmployeePermissions.ManageOwners)
        );

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
