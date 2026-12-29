namespace AppointMe.Crm.Customers.GetCustomerById;

internal sealed class GetCustomerByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/customers/{id}", GetCustomerById).WithName(nameof(GetCustomerById));
    }

    internal static async Task<CustomerDto> GetCustomerById(
        ResourceId<CustomerId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<CustomerDto>(new GetCustomerByIdQuery { CustomerId = id }, cancellationToken);
    }
}
