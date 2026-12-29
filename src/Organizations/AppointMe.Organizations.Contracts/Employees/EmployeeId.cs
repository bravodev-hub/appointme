using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Contracts.Employees;

public readonly record struct EmployeeId(Guid Value) : IId
{
    public static string Prefix => "emp";
}
