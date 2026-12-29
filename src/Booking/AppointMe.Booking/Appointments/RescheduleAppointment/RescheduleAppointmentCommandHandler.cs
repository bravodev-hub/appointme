using AppointMe.Booking.Appointments.Database;
using AppointMe.Booking.Database;

namespace AppointMe.Booking.Appointments.RescheduleAppointment;

public sealed class RescheduleAppointmentCommandHandler(BookingDbContext dbContext)
{
    public async Task HandleAsync(
        RescheduleAppointmentCommand command,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.Reschedule);

        var appointment = await dbContext.Appointments.LoadAsync(command.AppointmentId, cancellationToken);

        var providerExists = await dbContext.ServiceProviders.AnyAsync(
            provider => provider.Id == command.ProviderId,
            cancellationToken
        );

        if (!providerExists)
        {
            throw new ValidationException("This service provider no longer exists.");
        }

        var timePeriod = DateTimeOffsetPeriod.Create(command.Start, command.End, Appointment.MaxDuration);
        appointment.Reschedule(command.ProviderId, timePeriod);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
