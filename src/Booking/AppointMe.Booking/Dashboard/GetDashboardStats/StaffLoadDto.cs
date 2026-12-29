using AppointMe.Booking.ServiceProviders;

namespace AppointMe.Booking.Dashboard.GetDashboardStats;

public sealed record StaffLoadDto
{
    public required ResourceId<ServiceProviderId> ProviderId { get; init; }
    public required string Name { get; init; }
    public required int Bookings { get; init; }
    public required long BookedMinutes { get; init; }
    public required long CapacityMinutes { get; init; }
}
