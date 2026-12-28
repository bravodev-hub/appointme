namespace AppointMe.Organizations.Settings.Permissions.GetPermissions;

public sealed record GetPermissionsResponse
{
    public required IReadOnlyList<RoleDefinitionDto> Roles { get; init; }
    public required IReadOnlyList<PermissionGroupDto> Groups { get; init; }
}

public sealed record RoleDefinitionDto
{
    public required Role Role { get; init; }
    public required bool AllowsPermissionOverrides { get; init; }
}

public sealed record PermissionGroupDto
{
    public required string Name { get; init; }
    public required IReadOnlyList<PermissionDto> Permissions { get; init; }
}

public sealed record PermissionDto
{
    public required string Key { get; init; }

    public required IReadOnlyDictionary<Role, PermissionGrantDto> Grants { get; init; }
}

public sealed record PermissionGrantDto
{
    public required bool IsGranted { get; init; }
    public required bool IsOverridden { get; init; }
}
