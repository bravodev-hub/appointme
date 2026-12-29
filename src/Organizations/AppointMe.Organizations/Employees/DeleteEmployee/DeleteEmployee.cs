using AppointMe.Organizations.Contracts.Employees.Events;

namespace AppointMe.Organizations.Employees.DeleteEmployee;

public static class DeleteEmployee
{
    extension(Employee employee)
    {
        public void Delete(IReadOnlySet<Role> lockedRoles, bool canManageSystemRoles)
        {
            if (lockedRoles.Count > 0)
            {
                throw new ValidationException(
                    $"This team member holds the {string.Join(", ", lockedRoles.Select(role => role.Name))} role, which cannot be removed, so they cannot be removed from the company."
                );
            }

            if (!canManageSystemRoles)
            {
                var systemRoles = employee.Roles.Where(role => role is SystemRole).ToArray();
                if (systemRoles.Length > 0)
                {
                    throw new ValidationException(
                        $"Team members with the {string.Join(", ", systemRoles.Select(role => role.Name))} role can only be removed by an owner.",
                        code: EmployeeErrorCodes.SystemRoleNotAssignable
                    );
                }
            }

            employee.IsDeleted = true;
            employee.Raise(new EmployeeDeleted(employee.Id.Value, employee.CompanyId.Value));
        }
    }
}
