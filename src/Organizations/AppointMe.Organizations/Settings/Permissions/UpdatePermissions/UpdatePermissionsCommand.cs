namespace AppointMe.Organizations.Settings.Permissions.UpdatePermissions;

public sealed record UpdatePermissionsCommand
{
    public required IReadOnlyList<RolePermissionGrantDto> Grants { get; init; }
}
