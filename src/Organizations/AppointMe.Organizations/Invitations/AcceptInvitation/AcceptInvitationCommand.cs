namespace AppointMe.Organizations.Invitations.AcceptInvitation;

public sealed record AcceptInvitationCommand
{
    public required Guid Id { get; init; }
}
