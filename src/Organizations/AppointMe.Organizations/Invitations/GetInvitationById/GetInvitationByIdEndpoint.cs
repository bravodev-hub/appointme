namespace AppointMe.Organizations.Invitations.GetInvitationById;

internal sealed class GetInvitationByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/invitations/{id:guid}", GetInvitation).WithName(nameof(GetInvitation));
    }

    internal static async Task<InvitationDto> GetInvitation(
        Guid id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<InvitationDto>(
            new GetInvitationByIdQuery { InvitationId = id },
            cancellationToken
        );
    }
}
