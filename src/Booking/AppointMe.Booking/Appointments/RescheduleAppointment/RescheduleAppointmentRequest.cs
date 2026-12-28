namespace AppointMe.Booking.Appointments.RescheduleAppointment;

public sealed record RescheduleAppointmentRequest
{
    public required Guid ProviderId { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}
