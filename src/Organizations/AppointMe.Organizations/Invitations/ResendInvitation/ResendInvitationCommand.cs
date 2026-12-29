namespace AppointMe.Organizations.Invitations.ResendInvitation;

public sealed record ResendInvitationCommand
{
    public required EmployeeInvitationId InvitationId { get; init; }
}
