namespace AppointMe.Crm.Customers.TopUpDemoCustomers;

public sealed record TopUpDemoCustomersCommand
{
    public required int Count { get; init; }
}
