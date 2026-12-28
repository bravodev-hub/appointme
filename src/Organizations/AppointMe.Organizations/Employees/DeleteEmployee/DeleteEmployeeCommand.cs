namespace AppointMe.Organizations.Employees.DeleteEmployee;

public sealed record DeleteEmployeeCommand
{
    public required Guid EmployeeId { get; init; }
}
