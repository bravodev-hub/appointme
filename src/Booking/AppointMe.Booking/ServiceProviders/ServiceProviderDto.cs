namespace AppointMe.Booking.ServiceProviders;

public sealed record ServiceProviderDto
{
    public required Guid Id { get; init; }
    public required string FirstName { get; init; }
    public string? LastName { get; init; }
    public required string FullName { get; init; }
}
