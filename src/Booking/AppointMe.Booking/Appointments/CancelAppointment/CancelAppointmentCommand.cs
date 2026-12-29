namespace AppointMe.Booking.Appointments.CancelAppointment;

public sealed record CancelAppointmentCommand
{
    public required AppointmentId AppointmentId { get; init; }
}
