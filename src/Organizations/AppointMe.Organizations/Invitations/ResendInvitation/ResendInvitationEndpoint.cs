using Microsoft.AspNetCore.Http.HttpResults;

namespace AppointMe.Organizations.Invitations.ResendInvitation;

internal sealed class ResendInvitationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapPost("/invitations/{id}/resend", ResendInvitation)
            .WithName(nameof(ResendInvitation))
            .RequireRateLimiting(InvitationRateLimit.Policy);
    }

    private static async Task<NoContent> ResendInvitation(
        ResourceId<EmployeeInvitationId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        await bus.InvokeAsync(new ResendInvitationCommand { InvitationId = id }, cancellationToken);
        return TypedResults.NoContent();
    }
}
