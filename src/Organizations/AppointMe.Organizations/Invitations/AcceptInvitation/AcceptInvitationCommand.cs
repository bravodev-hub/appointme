namespace AppointMe.Organizations.Invitations.AcceptInvitation;

public sealed record AcceptInvitationCommand
{
    public required EmployeeInvitationId InvitationId { get; init; }
}
