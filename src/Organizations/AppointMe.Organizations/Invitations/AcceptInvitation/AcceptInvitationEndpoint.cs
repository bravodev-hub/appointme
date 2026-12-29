using Microsoft.AspNetCore.Http.HttpResults;

namespace AppointMe.Organizations.Invitations.AcceptInvitation;

internal sealed class AcceptInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapPost("/invitations/{id}/accept", AcceptInvitation)
            .WithName(nameof(AcceptInvitation))
            .WithoutCompany()
            .RequireAuthorization();
    }

    private static async Task<NoContent> AcceptInvitation(
        ResourceId<EmployeeInvitationId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(new AcceptInvitationCommand { InvitationId = id }, cancellationToken);
        return TypedResults.NoContent();
    }
}
