using AppointMe.Shared.Domain;

namespace AppointMe.Crm.Contracts.Customers;

public readonly record struct CustomerId(Guid Value) : IId
{
    public static string Prefix => "cus";
}
