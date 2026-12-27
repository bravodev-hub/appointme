namespace AppointMe.Organizations.Settings.Permissions;

public static class PermissionErrorCodes
{
    public static readonly ErrorCode TooManyGrants = new("too_many_grants");
    public static readonly ErrorCode UnknownPermission = new("unknown_permission");
    public static readonly ErrorCode SystemManagedPermission = new("system_managed_permission");
    public static readonly ErrorCode RolePermissionsImmutable = new("role_permissions_immutable");
}
