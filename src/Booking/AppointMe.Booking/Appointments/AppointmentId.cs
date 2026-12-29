namespace AppointMe.Booking.Appointments;

public readonly record struct AppointmentId(Guid Value) : IId
{
    public static string Prefix => "apt";
}
