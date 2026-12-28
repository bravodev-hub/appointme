namespace AppointMe.Organizations.Invitations.GetInvitationById;

public sealed record GetInvitationByIdQuery
{
    public required Guid InvitationId { get; init; }
}
