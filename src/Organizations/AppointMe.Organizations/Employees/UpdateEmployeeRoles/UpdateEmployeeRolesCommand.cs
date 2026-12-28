namespace AppointMe.Organizations.Employees.UpdateEmployeeRoles;

public sealed record UpdateEmployeeRolesCommand
{
    public required Guid EmployeeId { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
}
