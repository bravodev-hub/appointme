namespace AppointMe.Crm.Contracts.Customers.Commands;

public sealed record SeedDemoCustomersCommand
{
    public required int Count { get; init; }
}
