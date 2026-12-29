namespace AppointMe.Organizations.Employees.UpdateEmployeeRoles;

public sealed record UpdateEmployeeRolesCommand
{
    public required EmployeeId EmployeeId { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
}
