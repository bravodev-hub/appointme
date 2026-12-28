using AppointMe.Booking.Appointments.Database;

namespace AppointMe.Booking.Appointments.GetAppointments;

public sealed class GetAppointmentsQueryHandler(AppointmentsRepository repository)
{
    // The response is unpaged, so the range is capped instead. The calendar's month view asks for six weeks.
    private static readonly TimeSpan MaxRange = TimeSpan.FromDays(62);

    public async Task<GetAppointmentsResponse> HandleAsync(
        GetAppointmentsQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.View);

        var period = DateTimeOffsetPeriod.Create(query.From, query.To, MaxRange);
        var appointments = await repository.GetByDateRange(period, companyId, cancellationToken);

        return new GetAppointmentsResponse
        {
            Appointments = [.. appointments.Select(appointment => appointment.Enrich())],
        };
    }
}
