namespace AppointMe.Organizations.Invitations.InviteEmployee;

public sealed record InviteEmployeeResponse
{
    public required ResourceId<EmployeeInvitationId> Id { get; init; }
}
