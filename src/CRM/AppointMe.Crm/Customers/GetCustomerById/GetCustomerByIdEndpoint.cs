namespace AppointMe.Crm.Customers.GetCustomerById;

internal sealed class GetCustomerByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/customers/{id:guid}", GetCustomerById).WithName(nameof(GetCustomerById));
    }

    internal static async Task<CustomerDto> GetCustomerById(
        Guid id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<CustomerDto>(new GetCustomerByIdQuery { CustomerId = id }, cancellationToken);
    }
}
