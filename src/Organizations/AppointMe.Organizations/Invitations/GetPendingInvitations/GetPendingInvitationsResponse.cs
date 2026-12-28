namespace AppointMe.Organizations.Invitations.GetPendingInvitations;

public sealed record GetPendingInvitationsResponse
{
    public required IReadOnlyList<PendingInvitationDto> Invitations { get; init; }
}
