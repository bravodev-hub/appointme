using AppointMe.Booking.Attendees;
using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Appointments;

public sealed record AppointmentDto
{
    public required ResourceId<AppointmentId> Id { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public required AppointmentStatus Status { get; init; }
    public required ResourceId<ServiceProviderId> ProviderId { get; init; }
    public required string ProviderFirstName { get; init; }
    public string? ProviderLastName { get; init; }
    public required string ProviderName { get; init; }
    public required string ProviderInitials { get; init; }
    public required ResourceId<AttendeeId> AttendeeId { get; init; }
    public required string AttendeeFirstName { get; init; }
    public string? AttendeeLastName { get; init; }
    public required string AttendeeName { get; init; }
    public required string AttendeeInitials { get; init; }
    public string? Notes { get; init; }
    public required DateTimeOffset ScheduledAt { get; init; }
}
