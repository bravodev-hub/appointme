namespace AppointMe.Crm.Customers.RegisterCustomer;

public sealed record RegisterCustomerCommand
{
    public required string FirstName { get; init; }
    public string? LastName { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string? Gender { get; init; }
    public string? Email { get; init; }
}
