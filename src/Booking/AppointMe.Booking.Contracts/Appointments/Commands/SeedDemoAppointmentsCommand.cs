namespace AppointMe.Booking.Contracts.Appointments.Commands;

public sealed record SeedDemoAppointmentsCommand
{
    public required Guid AttendeeId { get; init; }
    public required int Count { get; init; }
}
