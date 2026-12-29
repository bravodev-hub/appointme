using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Organizations.Employees.UpdateEmployeeRoles;

internal sealed class UpdateEmployeeRolesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPut("/employees/{id}/roles", UpdateEmployeeRoles).WithName(nameof(UpdateEmployeeRoles));
    }

    private static async Task<NoContent> UpdateEmployeeRoles(
        ResourceId<EmployeeId> id,
        [FromBody] UpdateEmployeeRolesRequest request,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(
            new UpdateEmployeeRolesCommand { EmployeeId = id, Roles = request.Roles },
            cancellationToken
        );
        return TypedResults.NoContent();
    }
}
