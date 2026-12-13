using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Contracts.Invitations.Events;

public sealed record EmployeeInvitationResent(Guid InvitationId, Guid CompanyId, string Email) : IDomainEvent;
