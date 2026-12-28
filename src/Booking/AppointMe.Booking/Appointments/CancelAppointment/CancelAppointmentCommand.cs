namespace AppointMe.Booking.Appointments.CancelAppointment;

public sealed record CancelAppointmentCommand
{
    public required Guid AppointmentId { get; init; }
}
