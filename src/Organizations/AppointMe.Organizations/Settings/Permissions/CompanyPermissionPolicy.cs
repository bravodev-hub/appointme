using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Settings.Permissions;

public sealed record CompanyPermissionPolicy : AggregateRoot
{
    public required CompanyId CompanyId { get; init; }
    public List<RolePermissionOverride> Overrides { get; } = [];
}
