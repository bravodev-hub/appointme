namespace AppointMe.Booking.ServiceProviders.GetServiceProviders;

internal sealed class GetServiceProvidersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/booking/service-providers", GetServiceProviders).WithName(nameof(GetServiceProviders));
    }

    private static async Task<GetServiceProvidersResponse> GetServiceProviders(
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<GetServiceProvidersResponse>(new GetServiceProvidersQuery(), cancellationToken);
    }
}
