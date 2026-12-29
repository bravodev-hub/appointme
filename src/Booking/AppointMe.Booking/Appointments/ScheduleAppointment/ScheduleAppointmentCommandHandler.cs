using AppointMe.Booking.Database;

namespace AppointMe.Booking.Appointments.ScheduleAppointment;

public sealed class ScheduleAppointmentCommandHandler(BookingDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<ScheduleAppointmentResponse> HandleAsync(
        ScheduleAppointmentCommand command,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.Schedule);

        var providerExists = await dbContext.ServiceProviders.AnyAsync(
            provider => provider.Id == command.ProviderId,
            cancellationToken
        );

        if (!providerExists)
        {
            throw new ValidationException("This service provider no longer exists.");
        }

        var attendeeExists = await dbContext.Attendees.AnyAsync(
            attendee => attendee.Id == command.AttendeeId,
            cancellationToken
        );

        if (!attendeeExists)
        {
            throw new ValidationException("This customer no longer exists.");
        }

        var appointment = Appointment.Schedule(
            companyId: companyId,
            providerId: command.ProviderId,
            attendeeId: command.AttendeeId,
            period: DateTimeOffsetPeriod.Create(command.Start, command.End, Appointment.MaxDuration),
            notes: LongString.CreateOrNull(command.Notes),
            scheduledAt: timeProvider.GetUtcNow()
        );

        dbContext.Appointments.Add(appointment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ScheduleAppointmentResponse { Id = appointment.Id };
    }
}
