namespace AppointMe.Booking.Appointments.GetAppointments;

public sealed record GetAppointmentsResponse
{
    public required IReadOnlyList<AppointmentDto> Appointments { get; init; }
}
