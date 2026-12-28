namespace AppointMe.Booking.Appointments.TopUpDemoAppointments;

public sealed record TopUpDemoAppointmentsCommand
{
    public required int Count { get; init; }
}
