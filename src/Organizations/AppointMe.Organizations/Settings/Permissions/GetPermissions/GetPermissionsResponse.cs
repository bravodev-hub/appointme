namespace AppointMe.Organizations.Settings.Permissions.GetPermissions;

public sealed record GetPermissionsResponse
{
    public required IReadOnlyList<RoleDefinitionDto> Roles { get; init; }
    public required IReadOnlyList<PermissionGroupDto> Groups { get; init; }
}
