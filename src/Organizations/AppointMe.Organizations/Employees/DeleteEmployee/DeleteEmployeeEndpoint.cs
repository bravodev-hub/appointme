using Microsoft.AspNetCore.Http.HttpResults;

namespace AppointMe.Organizations.Employees.DeleteEmployee;

internal sealed class DeleteEmployeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapDelete("/employees/{id}", DeleteEmployee).WithName(nameof(DeleteEmployee));
    }

    private static async Task<NoContent> DeleteEmployee(
        ResourceId<EmployeeId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(new DeleteEmployeeCommand { EmployeeId = id }, cancellationToken);
        return TypedResults.NoContent();
    }
}
