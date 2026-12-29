using AppointMe.Booking.Attendees;

namespace AppointMe.Booking.Appointments.ScheduleAppointment;

public sealed record ScheduleAppointmentCommand
{
    public required Guid ProviderId { get; init; }
    public required AttendeeId AttendeeId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public string? Notes { get; init; }
}
