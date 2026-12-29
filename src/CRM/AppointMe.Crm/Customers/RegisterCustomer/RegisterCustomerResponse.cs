namespace AppointMe.Crm.Customers.RegisterCustomer;

public sealed record RegisterCustomerResponse
{
    public required ResourceId<CustomerId> Id { get; init; }
}
