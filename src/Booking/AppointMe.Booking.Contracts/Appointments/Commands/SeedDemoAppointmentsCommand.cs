namespace AppointMe.Booking.Contracts.Appointments.Commands;

public sealed record SeedDemoAppointmentsCommand(Guid AttendeeId, int Count);
