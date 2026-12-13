using AppointMe.Shared.Domain;

namespace AppointMe.Booking.Contracts.Appointments.Events;

public sealed record AppointmentCancelled(Guid AppointmentId, Guid CompanyId) : IDomainEvent;
