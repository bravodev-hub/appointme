namespace AppointMe.Booking.Appointments.GetAppointments;

public sealed record GetAppointmentsQuery
{
    public required DateTimeOffsetPeriod Period { get; init; }
}
