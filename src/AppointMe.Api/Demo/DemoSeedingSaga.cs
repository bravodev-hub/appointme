using AppointMe.Booking.Contracts.Appointments.Commands;
using AppointMe.Booking.Contracts.Attendees.Events;
using AppointMe.Booking.Contracts.ServiceProviders.Events;
using AppointMe.Crm.Contracts.Customers.Commands;
using AppointMe.Organizations.Contracts.Companies.Events;
using Wolverine;
using Wolverine.Persistence.Sagas;

namespace AppointMe.Api.Demo;

/// <summary>
/// Fills a new company with demo data. It waits until the company is registered and its owner is a service
/// provider, in any order, then creates the customers, and appointments for each of them.
/// </summary>
public sealed class DemoSeedingSaga : Saga
{
    // CustomerCount x AppointmentsPerAttendee = ~450 appointments over the -21..+21 day seed window,
    // roughly 80% chair utilization for a single provider.
    private const int CustomerCount = 150;
    private const int AppointmentsPerAttendee = 3;

    public Guid Id { get; set; }
    public bool HasCompany { get; set; }
    public bool HasServiceProvider { get; set; }
    public bool CustomerSeedingTriggered { get; set; }
    public int AttendeesSeeded { get; set; }

    public object? StartOrHandle(
        [SagaIdentityFrom(nameof(CompanyRegistered.CompanyId))] CompanyRegistered @event,
        IConfiguration configuration
    )
    {
        HasCompany = true;
        return SeedCustomersWhenReady(@event.CompanyId, configuration);
    }

    public object? StartOrHandle(
        [SagaIdentityFrom(nameof(ServiceProviderProjected.CompanyId))] ServiceProviderProjected @event,
        IConfiguration configuration
    )
    {
        HasServiceProvider = true;
        return SeedCustomersWhenReady(@event.CompanyId, configuration);
    }

    public object? Handle([SagaIdentityFrom(nameof(AttendeeProjected.CompanyId))] AttendeeProjected @event)
    {
        // A new service provider of an existing company starts a saga too, but that company's customers are real.
        if (!CustomerSeedingTriggered)
        {
            return null;
        }

        AttendeesSeeded++;
        if (AttendeesSeeded >= CustomerCount)
        {
            MarkCompleted();
        }

        var command = new SeedDemoAppointmentsCommand
        {
            AttendeeId = @event.AttendeeId,
            Count = AppointmentsPerAttendee,
        };
        return command.AsSystem(@event.CompanyId);
    }

    // Attendees keep being projected for as long as a company lives, while its saga exists only during the
    // initial seeding (and never when demo mode is off). Wolverine calls this for an event whose saga is
    // gone; without it every such event fails with UnknownSagaException.
    public static void NotFound(AttendeeProjected @event) { }

    private DeliveryMessage<SeedDemoCustomersCommand>? SeedCustomersWhenReady(
        Guid companyId,
        IConfiguration configuration
    )
    {
        Id = companyId;

        if (!configuration.GetValue<bool>("Demo:Enabled"))
        {
            // Wolverine doesn't store a new saga that is already completed.
            MarkCompleted();
            return null;
        }

        if (CustomerSeedingTriggered || !HasCompany || !HasServiceProvider)
        {
            return null;
        }

        CustomerSeedingTriggered = true;
        return new SeedDemoCustomersCommand { Count = CustomerCount }.AsSystem(companyId);
    }
}
