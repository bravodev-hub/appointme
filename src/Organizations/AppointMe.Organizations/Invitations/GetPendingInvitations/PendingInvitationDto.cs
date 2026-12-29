namespace AppointMe.Organizations.Invitations.GetPendingInvitations;

public sealed record PendingInvitationDto
{
    public required ResourceId<EmployeeInvitationId> Id { get; init; }
    public required ResourceId<CompanyId> CompanyId { get; init; }
    public required string CompanyName { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
