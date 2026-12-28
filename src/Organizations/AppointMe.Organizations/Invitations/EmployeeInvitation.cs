using AppointMe.Shared.Domain;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Invitations;

public sealed record EmployeeInvitation : AggregateRoot
{
    public static readonly TimeSpan ValidFor = TimeSpan.FromDays(7);

    public required EmployeeInvitationId Id { get; init; }
    public required CompanyId CompanyId { get; init; }
    public required Email Email { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
    public required InvitationStatus Status { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public required UserId InvitedBy { get; init; }
    public required DateTimeOffset InvitedAt { get; init; }
    public required DateTimeOffset LastSentAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
}
