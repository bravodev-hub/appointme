namespace AppointMe.Booking.Appointments.GetAppointmentById;

internal sealed class GetAppointmentByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/appointments/{id:guid}", GetAppointmentById).WithName(nameof(GetAppointmentById));
    }

    internal static async Task<AppointmentDto> GetAppointmentById(
        Guid id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<AppointmentDto>(
            new GetAppointmentByIdQuery { AppointmentId = id },
            cancellationToken
        );
    }
}
