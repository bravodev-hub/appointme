namespace AppointMe.Booking.Dashboard.GetPeakHours;

public sealed record GetPeakHoursRequest
{
    public required DateTimeOffset From { get; init; }
    public required DateTimeOffset To { get; init; }
    public required string TimeZone { get; init; }
}
