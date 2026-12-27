namespace AppointMe.Shared.Authorization.Permissions;

public sealed class MissingPermissionException(IEnumerable<Permission> required)
    : AccessDeniedException(
        $"The following permissions are required: {string.Join(", ", required.Select(permission => permission.Code))}."
    )
{
    public override string UserMessage => "You don't have permission to do this.";
}
