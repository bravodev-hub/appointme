using Microsoft.AspNetCore.Http.HttpResults;

namespace AppointMe.Crm.Customers.DeleteCustomer;

internal sealed class DeleteCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapDelete("/customers/{id}", DeleteCustomer).WithName(nameof(DeleteCustomer));
    }

    private static async Task<NoContent> DeleteCustomer(
        ResourceId<CustomerId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(new DeleteCustomerCommand { CustomerId = id }, cancellationToken);
        return TypedResults.NoContent();
    }
}
