using AppointMe.Booking.Attendees;
using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Appointments.Database;

internal sealed record AppointmentRecord
{
    public required Guid Id { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public required AppointmentStatus Status { get; init; }
    public required Guid ProviderId { get; init; }
    public required string ProviderFirstName { get; init; }
    public string? ProviderLastName { get; init; }
    public required Guid AttendeeId { get; init; }
    public required string AttendeeFirstName { get; init; }
    public string? AttendeeLastName { get; init; }
    public string? Notes { get; init; }
    public required DateTimeOffset ScheduledAt { get; init; }
}

internal static class AppointmentRecordExtensions
{
    extension(AppointmentRecord record)
    {
        internal AppointmentDto ToDto()
        {
            var providerName = new PersonName(record.ProviderFirstName, record.ProviderLastName);
            var attendeeName = new PersonName(record.AttendeeFirstName, record.AttendeeLastName);
            return new AppointmentDto
            {
                Id = new AppointmentId(record.Id),
                Start = record.Start,
                End = record.End,
                Status = record.Status,
                ProviderId = new ServiceProviderId(record.ProviderId),
                ProviderFirstName = providerName.FirstName,
                ProviderLastName = providerName.LastName,
                ProviderName = providerName.FullName,
                ProviderInitials = providerName.Initials,
                AttendeeId = new AttendeeId(record.AttendeeId),
                AttendeeFirstName = attendeeName.FirstName,
                AttendeeLastName = attendeeName.LastName,
                AttendeeName = attendeeName.FullName,
                AttendeeInitials = attendeeName.Initials,
                Notes = record.Notes,
                ScheduledAt = record.ScheduledAt,
            };
        }
    }
}
