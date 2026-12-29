namespace AppointMe.Organizations.Me.GetCurrentUser;

public sealed record CompanyMembershipDto
{
    public required ResourceId<CompanyId> CompanyId { get; init; }
    public required string CompanyName { get; init; }
    public required string TimeZone { get; init; }
}
