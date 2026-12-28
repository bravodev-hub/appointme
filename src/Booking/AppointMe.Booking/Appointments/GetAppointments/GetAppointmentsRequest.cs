namespace AppointMe.Booking.Appointments.GetAppointments;

public sealed record GetAppointmentsRequest
{
    public required DateTimeOffset From { get; init; }
    public required DateTimeOffset To { get; init; }
}

public static class GetAppointmentsRequestExtensions
{
    // The response is unpaged, so the range is capped instead. The calendar's month view asks for six weeks.
    private static readonly TimeSpan MaxRange = TimeSpan.FromDays(62);

    extension(GetAppointmentsRequest request)
    {
        public GetAppointmentsQuery ToQuery()
        {
            return new GetAppointmentsQuery
            {
                Period = DateTimeOffsetPeriod.Create(request.From, request.To, MaxRange),
            };
        }
    }
}
