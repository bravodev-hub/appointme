namespace AppointMe.Booking.Dashboard.GetDashboardStats;

public sealed record GetDashboardStatsRequest
{
    public required DateTimeOffset From { get; init; }
    public required DateTimeOffset To { get; init; }
    public DateTimeOffset? CompareFrom { get; init; }
    public DateTimeOffset? CompareTo { get; init; }
    public required string Bucket { get; init; }
    public required string TimeZone { get; init; }
}
