using AppointMe.Organizations.Contracts.Settings.Permissions.Events;
using AppointMe.Shared.Users;

namespace AppointMe.Organizations.Settings.Permissions.ResetPermissions;

public static class ResetPermissions
{
    extension(CompanyPermissionPolicy policy)
    {
        public void Reset(UserId? changedBy)
        {
            if (policy.Overrides.Count == 0)
            {
                return;
            }

            policy.Overrides.Clear();
            policy.Raise(new CompanyPermissionsChanged(policy.CompanyId.Value, changedBy?.Value));
        }
    }
}
