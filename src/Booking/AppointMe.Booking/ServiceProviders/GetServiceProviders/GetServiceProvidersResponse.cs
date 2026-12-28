namespace AppointMe.Booking.ServiceProviders.GetServiceProviders;

public sealed record GetServiceProvidersResponse
{
    public required IReadOnlyList<ServiceProviderDto> ServiceProviders { get; init; }
}
