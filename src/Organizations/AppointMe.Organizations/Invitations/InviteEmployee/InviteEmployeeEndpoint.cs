using AppointMe.Organizations.Invitations.GetInvitationById;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Organizations.Invitations.InviteEmployee;

internal sealed class InviteEmployeeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapPost("/invitations", InviteEmployee)
            .WithName(nameof(InviteEmployee))
            .RequireRateLimiting(InvitationRateLimit.Policy);
    }

    private static async Task<CreatedAtRoute<InviteEmployeeResponse>> InviteEmployee(
        [FromBody] InviteEmployeeRequest request,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        var result = await bus.InvokeAsync<InviteEmployeeResponse>(
            new InviteEmployeeCommand { Email = request.Email, Roles = request.Roles },
            cancellationToken
        );
        return TypedResults.CreatedAtRoute(
            result,
            nameof(GetInvitationByIdEndpoint.GetInvitationById),
            new { id = result.Id }
        );
    }
}
