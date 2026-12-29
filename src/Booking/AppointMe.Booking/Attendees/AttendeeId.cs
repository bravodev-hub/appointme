using AppointMe.Crm.Contracts.Customers;

namespace AppointMe.Booking.Attendees;

/// <summary>An attendee has the id of its customer.</summary>
public readonly record struct AttendeeId(Guid Value) : IId
{
    public static string Prefix => CustomerId.Prefix;
}
