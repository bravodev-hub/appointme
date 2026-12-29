using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Appointments.RescheduleAppointment;

public sealed record RescheduleAppointmentCommand
{
    public required AppointmentId AppointmentId { get; init; }
    public required ServiceProviderId ProviderId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}
