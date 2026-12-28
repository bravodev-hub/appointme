namespace AppointMe.Organizations.Settings.Permissions.GetPermissions;

public sealed record RoleDefinitionDto
{
    public required Role Role { get; init; }
    public required bool AllowsPermissionOverrides { get; init; }
}
