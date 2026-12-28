namespace AppointMe.Booking.Appointments.GetAppointments;

public sealed record GetAppointmentsRequest
{
    public required DateTimeOffset From { get; init; }
    public required DateTimeOffset To { get; init; }
}
