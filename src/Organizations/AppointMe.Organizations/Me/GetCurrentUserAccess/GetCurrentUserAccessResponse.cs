namespace AppointMe.Organizations.Me.GetCurrentUserAccess;

public sealed record GetCurrentUserAccessResponse
{
    public required ResourceId<CompanyId> CompanyId { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
    public required IReadOnlyList<string> Permissions { get; init; }
}
