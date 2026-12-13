using AppointMe.Shared.Domain;

namespace AppointMe.Organizations.Contracts.Employees.Events;

public sealed record EmployeeDeleted(Guid EmployeeId, Guid CompanyId) : IDomainEvent;
