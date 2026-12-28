namespace AppointMe.Organizations.Invitations;

public sealed record InvitationDto
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required IReadOnlyList<Role> Roles { get; init; }
    public required InvitationStatus Status { get; init; }
    public required DateTimeOffset InvitedAt { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}
