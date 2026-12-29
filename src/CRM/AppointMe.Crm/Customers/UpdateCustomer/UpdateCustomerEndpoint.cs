using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Crm.Customers.UpdateCustomer;

internal sealed class UpdateCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPut("/customers/{id}", UpdateCustomer).WithName(nameof(UpdateCustomer));
    }

    private static async Task<NoContent> UpdateCustomer(
        ResourceId<CustomerId> id,
        [FromBody] UpdateCustomerRequest request,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(
            new UpdateCustomerCommand
            {
                CustomerId = id,
                FirstName = request.FirstName,
                LastName = request.LastName,
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender,
                Email = request.Email,
            },
            cancellationToken
        );
        return TypedResults.NoContent();
    }
}
