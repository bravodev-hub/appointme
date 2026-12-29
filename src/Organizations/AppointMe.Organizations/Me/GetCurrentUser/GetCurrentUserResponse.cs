using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Me.GetCurrentUser;

public sealed record GetCurrentUserResponse
{
    public required bool IsAuthenticated { get; init; }
    public ResourceId<UserId>? UserId { get; init; }
    public string? Name { get; init; }
    public string? Initials { get; init; }
    public string? Email { get; init; }
    public bool HasPendingInvitations { get; init; }
    public IReadOnlyList<CompanyMembershipDto>? Companies { get; init; }
    public bool HasMembership { get; init; }
    public bool IsSuperAdmin { get; init; }
}
