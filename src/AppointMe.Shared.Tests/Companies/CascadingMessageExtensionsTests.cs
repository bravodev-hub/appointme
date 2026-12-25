using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Companies;
using Wolverine;

namespace AppointMe.Shared.Tests.Companies;

public class CascadingMessageExtensionsTests
{
    private sealed record SomeCommand(int Count);

    [Fact]
    public void should_send_the_message_as_the_system_and_leave_the_company_to_the_sending_handler()
    {
        var tagged = new SomeCommand(3).AsSystem();

        Assert.Null(tagged.Options.TenantId);
        Assert.Equal(SystemCaller.Value, tagged.Options.Headers[SystemCaller.Header]);
        Assert.Equal(new SomeCommand(3), tagged.Message);
    }

    [Fact]
    public void should_send_the_message_as_the_system_for_the_company()
    {
        var companyId = new CompanyId(Guid.CreateVersion7());

        var tagged = new SomeCommand(3).AsSystem(companyId);

        Assert.Equal(companyId.ToTenantId(), tagged.Options.TenantId);
        Assert.Equal(SystemCaller.Value, tagged.Options.Headers[SystemCaller.Header]);
        Assert.Equal(new SomeCommand(3), tagged.Message);
    }

    [Fact]
    public void should_send_an_already_configured_message_as_the_system_without_losing_its_options()
    {
        var companyId = new CompanyId(Guid.CreateVersion7());
        var scheduled = new SomeCommand(3).DelayedFor(TimeSpan.FromMinutes(5));

        var tagged = scheduled.AsSystem(companyId);

        Assert.Equal(companyId.ToTenantId(), tagged.Options.TenantId);
        Assert.Equal(SystemCaller.Value, tagged.Options.Headers[SystemCaller.Header]);
        Assert.Equal(TimeSpan.FromMinutes(5), tagged.Options.ScheduleDelay);
    }

    [Fact]
    public void should_send_the_message_as_the_system_when_given_a_raw_company_guid()
    {
        var companyId = Guid.CreateVersion7();

        var tagged = new SomeCommand(3).AsSystem(companyId);

        Assert.Equal(companyId.ToString(), tagged.Options.TenantId);
        Assert.Equal(SystemCaller.Value, tagged.Options.Headers[SystemCaller.Header]);
        Assert.Equal(new SomeCommand(3), tagged.Message);
    }

    [Fact]
    public void should_send_an_already_configured_message_as_the_system_when_given_a_raw_company_guid()
    {
        var companyId = Guid.CreateVersion7();
        var scheduled = new SomeCommand(3).DelayedFor(TimeSpan.FromMinutes(5));

        var tagged = scheduled.AsSystem(companyId);

        Assert.Equal(companyId.ToString(), tagged.Options.TenantId);
        Assert.Equal(SystemCaller.Value, tagged.Options.Headers[SystemCaller.Header]);
        Assert.Equal(TimeSpan.FromMinutes(5), tagged.Options.ScheduleDelay);
    }
}
