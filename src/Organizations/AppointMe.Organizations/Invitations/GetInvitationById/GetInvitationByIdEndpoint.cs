namespace AppointMe.Organizations.Invitations.GetInvitationById;

internal sealed class GetInvitationByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/invitations/{id}", GetInvitationById).WithName(nameof(GetInvitationById));
    }

    internal static async Task<InvitationDto> GetInvitationById(
        ResourceId<EmployeeInvitationId> id,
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
