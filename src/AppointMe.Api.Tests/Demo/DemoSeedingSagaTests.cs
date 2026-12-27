using AppointMe.Api.Demo;
using AppointMe.Booking.Contracts.Appointments.Commands;
using AppointMe.Booking.Contracts.Attendees.Events;
using AppointMe.Booking.Contracts.ServiceProviders.Events;
using AppointMe.Crm.Contracts.Customers.Commands;
using AppointMe.Organizations.Contracts.Companies.Events;
using Microsoft.Extensions.Configuration;
using Wolverine;

namespace AppointMe.Api.Tests.Demo;

public class DemoSeedingSagaTests
{
    private static readonly Guid CompanyId = Guid.CreateVersion7();
    private static readonly CompanyRegistered Company = new(
        CompanyId,
        "Acme Inc.",
        "Europe/London",
        Guid.CreateVersion7()
    );
    private static readonly ServiceProviderProjected ServiceProvider = new(Guid.CreateVersion7(), CompanyId);

    private readonly DemoSeedingSaga _saga = new();

    [Fact]
    public void should_create_customers_once_the_service_provider_follows_the_company()
    {
        Assert.Null(_saga.StartOrHandle(Company, DemoMode(enabled: true)));

        AssertCreatesCustomers(_saga.StartOrHandle(ServiceProvider, DemoMode(enabled: true)));
    }

    [Fact]
    public void should_create_customers_once_the_company_follows_the_service_provider()
    {
        Assert.Null(_saga.StartOrHandle(ServiceProvider, DemoMode(enabled: true)));

        AssertCreatesCustomers(_saga.StartOrHandle(Company, DemoMode(enabled: true)));
    }

    [Fact]
    public void should_create_customers_only_once()
    {
        _saga.StartOrHandle(Company, DemoMode(enabled: true));
        _saga.StartOrHandle(ServiceProvider, DemoMode(enabled: true));

        Assert.Null(_saga.StartOrHandle(ServiceProvider, DemoMode(enabled: true)));
    }

    [Fact]
    public void should_add_appointments_for_each_customer_and_then_complete()
    {
        _saga.StartOrHandle(Company, DemoMode(enabled: true));
        var customers = AssertCreatesCustomers(_saga.StartOrHandle(ServiceProvider, DemoMode(enabled: true)));

        for (var i = 0; i < customers.Count; i++)
        {
            Assert.False(_saga.IsCompleted());
            Assert.IsType<DeliveryMessage<SeedDemoAppointmentsCommand>>(_saga.Handle(NewAttendee()));
        }

        Assert.True(_saga.IsCompleted());
    }

    [Fact]
    public void should_not_add_appointments_when_only_a_service_provider_is_new()
    {
        _saga.StartOrHandle(ServiceProvider, DemoMode(enabled: true));

        Assert.Null(_saga.Handle(NewAttendee()));
    }

    [Fact]
    public void should_do_nothing_when_demo_mode_is_off()
    {
        Assert.Null(_saga.StartOrHandle(Company, DemoMode(enabled: false)));
        Assert.True(_saga.IsCompleted());
    }

    private static SeedDemoCustomersCommand AssertCreatesCustomers(object? sent)
    {
        var message = Assert.IsType<DeliveryMessage<SeedDemoCustomersCommand>>(sent);
        Assert.Equal(CompanyId.ToString(), message.Options.TenantId);
        return message.Message;
    }

    private static AttendeeProjected NewAttendee() => new(Guid.CreateVersion7(), CompanyId);

    private static IConfiguration DemoMode(bool enabled) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("Demo:Enabled", enabled.ToString())])
            .Build();
}
