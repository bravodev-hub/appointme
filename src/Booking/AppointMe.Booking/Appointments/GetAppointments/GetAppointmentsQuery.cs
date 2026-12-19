namespace AppointMe.Booking.Appointments.GetAppointments;

public sealed class GetAppointmentsQuery
{
    public required DateTimeOffsetPeriod Period { get; init; }
}
