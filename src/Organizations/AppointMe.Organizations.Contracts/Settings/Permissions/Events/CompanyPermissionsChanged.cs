using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Contracts.Settings.Permissions.Events;

public sealed record CompanyPermissionsChanged(Guid CompanyId, Guid? ChangedByUserId) : IDomainEvent;
