namespace AppointMe.Booking.Appointments.GetAppointmentById;

public sealed record GetAppointmentByIdQuery
{
    public required AppointmentId AppointmentId { get; init; }
}
