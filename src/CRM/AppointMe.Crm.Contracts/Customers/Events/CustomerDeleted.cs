using AppointMe.Shared.Domain;

namespace AppointMe.Crm.Contracts.Customers.Events;

public sealed record CustomerDeleted(Guid CustomerId, Guid CompanyId) : IDomainEvent;
