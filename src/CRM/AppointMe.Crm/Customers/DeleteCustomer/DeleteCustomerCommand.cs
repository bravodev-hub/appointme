namespace AppointMe.Crm.Customers.DeleteCustomer;

public sealed record DeleteCustomerCommand
{
    public required Guid CustomerId { get; init; }
}
