namespace AppointMe.Organizations.Invitations.CancelInvitation;

public sealed record CancelInvitationCommand
{
    public required Guid InvitationId { get; init; }
}
