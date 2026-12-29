namespace AppointMe.Booking.Appointments.ScheduleAppointment;

public sealed record ScheduleAppointmentResponse
{
    public required ResourceId<AppointmentId> Id { get; init; }
}
