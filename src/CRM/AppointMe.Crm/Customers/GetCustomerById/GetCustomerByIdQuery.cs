namespace AppointMe.Crm.Customers.GetCustomerById;

public sealed record GetCustomerByIdQuery
{
    public required CustomerId CustomerId { get; init; }
}
