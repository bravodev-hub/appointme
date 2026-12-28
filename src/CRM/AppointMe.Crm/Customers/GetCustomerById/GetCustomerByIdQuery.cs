namespace AppointMe.Crm.Customers.GetCustomerById;

public sealed record GetCustomerByIdQuery
{
    public required Guid CustomerId { get; init; }
}
