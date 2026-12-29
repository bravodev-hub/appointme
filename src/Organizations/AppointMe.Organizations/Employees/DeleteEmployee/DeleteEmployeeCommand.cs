namespace AppointMe.Organizations.Employees.DeleteEmployee;

public sealed record DeleteEmployeeCommand
{
    public required EmployeeId EmployeeId { get; init; }
}
