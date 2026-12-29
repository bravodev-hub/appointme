using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Appointments.RescheduleAppointment;

public sealed record RescheduleAppointmentRequest
{
    public required ResourceId<ServiceProviderId> ProviderId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}
