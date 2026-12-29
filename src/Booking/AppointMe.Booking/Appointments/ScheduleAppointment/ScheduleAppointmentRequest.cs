using AppointMe.Booking.Attendees;
using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Appointments.ScheduleAppointment;

public sealed record ScheduleAppointmentRequest
{
    public required ResourceId<ServiceProviderId> ProviderId { get; init; }
    public required ResourceId<AttendeeId> AttendeeId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public string? Notes { get; init; }
}
