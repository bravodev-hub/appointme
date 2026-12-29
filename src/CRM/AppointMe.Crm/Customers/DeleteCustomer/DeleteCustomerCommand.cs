namespace AppointMe.Crm.Customers.DeleteCustomer;

public sealed record DeleteCustomerCommand
{
    public required CustomerId CustomerId { get; init; }
}
