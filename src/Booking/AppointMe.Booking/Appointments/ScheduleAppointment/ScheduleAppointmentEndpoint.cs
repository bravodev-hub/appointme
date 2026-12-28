using AppointMe.Booking.Appointments.GetAppointmentById;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace AppointMe.Booking.Appointments.ScheduleAppointment;

internal sealed class ScheduleAppointmentEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapPost("/appointments", ScheduleAppointment).WithName(nameof(ScheduleAppointment));
    }

    private static async Task<CreatedAtRoute<ScheduleAppointmentResponse>> ScheduleAppointment(
        [FromBody] ScheduleAppointmentRequest request,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        var result = await bus.InvokeAsync<ScheduleAppointmentResponse>(
            new ScheduleAppointmentCommand
            {
                ProviderId = request.ProviderId,
                AttendeeId = request.AttendeeId,
                Start = request.Start,
                End = request.End,
                Notes = request.Notes,
            },
            cancellationToken
        );
        return TypedResults.CreatedAtRoute(
            result,
            nameof(GetAppointmentByIdEndpoint.GetAppointmentById),
            new { id = result.Id }
        );
    }
}
