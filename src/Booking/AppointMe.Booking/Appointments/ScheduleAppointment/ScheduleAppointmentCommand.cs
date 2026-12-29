using AppointMe.Booking.Attendees;
using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Appointments.ScheduleAppointment;

public sealed record ScheduleAppointmentCommand
{
    public required ServiceProviderId ProviderId { get; init; }
    public required AttendeeId AttendeeId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public string? Notes { get; init; }
}
