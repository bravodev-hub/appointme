namespace AppointMe.Organizations.Settings.Permissions.UpdatePermissions;

public sealed record UpdatePermissionsRequest
{
    public required IReadOnlyList<RolePermissionGrantDto> Grants { get; init; }
}
