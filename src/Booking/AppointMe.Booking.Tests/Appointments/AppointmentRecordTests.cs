using AppointMe.Booking.Appointments.Database;

namespace AppointMe.Booking.Tests.Appointments;

public class AppointmentRecordTests
{
    [Fact]
    public void should_name_the_provider_and_the_attendee()
    {
        var appointment = NewRecord().ToDto();

        Assert.Equal("Alex Stone", appointment.ProviderName);
        Assert.Equal("AS", appointment.ProviderInitials);
        Assert.Equal("Jane Doe", appointment.AttendeeName);
        Assert.Equal("JD", appointment.AttendeeInitials);
    }

    [Fact]
    public void should_name_a_person_without_a_last_name()
    {
        var record = NewRecord() with { AttendeeLastName = null };

        var appointment = record.ToDto();

        Assert.Equal("Jane", appointment.AttendeeName);
        Assert.Equal("J", appointment.AttendeeInitials);
        Assert.Null(appointment.AttendeeLastName);
    }

    private static AppointmentRecord NewRecord() =>
        new()
        {
            Id = NewId(),
            Start = DateTimeOffset.UtcNow,
            End = DateTimeOffset.UtcNow.AddHours(1),
            Status = AppointmentStatus.Scheduled,
            ProviderId = NewId(),
            ProviderFirstName = "Alex",
            ProviderLastName = "Stone",
            AttendeeId = NewId(),
            AttendeeFirstName = "Jane",
            AttendeeLastName = "Doe",
            ScheduledAt = DateTimeOffset.UtcNow,
        };
}
