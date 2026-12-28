namespace AppointMe.Organizations.Settings.Permissions.GetPermissions;

public sealed record PermissionGroupDto
{
    public required string Name { get; init; }
    public required IReadOnlyList<PermissionDto> Permissions { get; init; }
}
