using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Contracts.Invitations.Events;

public sealed record EmployeeInvitationCancelled(Guid InvitationId, Guid CompanyId) : IDomainEvent;
