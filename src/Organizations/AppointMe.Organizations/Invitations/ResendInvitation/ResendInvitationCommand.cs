namespace AppointMe.Organizations.Invitations.ResendInvitation;

public sealed record ResendInvitationCommand
{
    public required Guid Id { get; init; }
}
