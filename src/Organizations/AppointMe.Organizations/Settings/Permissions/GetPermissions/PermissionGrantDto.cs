namespace AppointMe.Organizations.Settings.Permissions.GetPermissions;

public sealed record PermissionGrantDto
{
    public required bool IsGranted { get; init; }
    public required bool IsOverridden { get; init; }
}
