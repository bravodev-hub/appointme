namespace AppointMe.Organizations.Settings.Permissions.UpdatePermissions;

public sealed record UpdatePermissionsRequest
{
    public required IReadOnlyList<RolePermissionGrantDto> Grants { get; init; }
}

public sealed record RolePermissionGrantDto
{
    public required string PermissionKey { get; init; }
    public required Role Role { get; init; }
    public required bool IsGranted { get; init; }
}
