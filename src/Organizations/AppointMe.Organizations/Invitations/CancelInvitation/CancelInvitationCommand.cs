namespace AppointMe.Organizations.Invitations.CancelInvitation;

public sealed record CancelInvitationCommand
{
    public required EmployeeInvitationId InvitationId { get; init; }
}
