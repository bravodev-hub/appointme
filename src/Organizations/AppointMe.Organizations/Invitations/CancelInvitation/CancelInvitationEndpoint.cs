using Microsoft.AspNetCore.Http.HttpResults;

namespace AppointMe.Organizations.Invitations.CancelInvitation;

internal sealed class CancelInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapDelete("/invitations/{id}", CancelInvitation).WithName(nameof(CancelInvitation));
    }

    private static async Task<NoContent> CancelInvitation(
        ResourceId<EmployeeInvitationId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(new CancelInvitationCommand { InvitationId = id }, cancellationToken);
        return TypedResults.NoContent();
    }
}
