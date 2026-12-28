namespace AppointMe.Organizations.Me.GetCurrentUserAccess;

public sealed record GetCurrentUserAccessResponse
{
    public required Guid CompanyId { get; init; }
    public required IReadOnlyList<string> Roles { get; init; }
    public required IReadOnlyList<string> Permissions { get; init; }
}
