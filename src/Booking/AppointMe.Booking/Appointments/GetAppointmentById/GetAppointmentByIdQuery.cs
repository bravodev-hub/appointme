namespace AppointMe.Booking.Appointments.GetAppointmentById;

public sealed record GetAppointmentByIdQuery
{
    public required Guid AppointmentId { get; init; }
}
