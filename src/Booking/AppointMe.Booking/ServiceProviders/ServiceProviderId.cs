using AppointMe.Organizations.Contracts.Employees;

namespace AppointMe.Booking.ServiceProviders;

/// <summary>A service provider has the id of its employee.</summary>
public readonly record struct ServiceProviderId(Guid Value) : IId
{
    public static string Prefix => EmployeeId.Prefix;
}
