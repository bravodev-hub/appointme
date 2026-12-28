namespace AppointMe.Organizations.Employees.UpdateEmployeeRoles;

public sealed record UpdateEmployeeRolesRequest
{
    public required IReadOnlyList<Role> Roles { get; init; }
}
