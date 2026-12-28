namespace AppointMe.Organizations.Employees.UpdateEmployeeRoles;

public sealed record UpdateEmployeeRolesCommand
{
    public required Guid Id { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
}
