namespace AppointMe.Booking.Dashboard.GetDashboardStats;

public sealed record GetDashboardStatsQuery
{
    public required DateTimeOffset From { get; init; }
    public required DateTimeOffset To { get; init; }
    public required DateTimeOffset? CompareFrom { get; init; }
    public required DateTimeOffset? CompareTo { get; init; }
    public required string Bucket { get; init; }
    public required string TimeZone { get; init; }
}
