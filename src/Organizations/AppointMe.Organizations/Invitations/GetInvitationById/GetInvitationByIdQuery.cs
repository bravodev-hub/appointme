namespace AppointMe.Organizations.Invitations.GetInvitationById;

public sealed record GetInvitationByIdQuery
{
    public required EmployeeInvitationId InvitationId { get; init; }
}
