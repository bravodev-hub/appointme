namespace AppointMe.Organizations.Settings.Permissions.GetPermissions;

public sealed record PermissionDto
{
    public required string Key { get; init; }

    public required IReadOnlyDictionary<Role, PermissionGrantDto> Grants { get; init; }
}
