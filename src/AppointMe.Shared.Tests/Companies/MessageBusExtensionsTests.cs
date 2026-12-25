using System.Reflection;
using AppointMe.Shared.Authorization.Principals;
using AppointMe.Shared.Companies;
using Wolverine;

namespace AppointMe.Shared.Tests.Companies;

public class MessageBusExtensionsTests
{
    private readonly IMessageBus _bus = DispatchProxy.Create<IMessageBus, RecordingBus>();

    private DeliveryOptions Options => ((RecordingBus)_bus).Options!;

    [Fact]
    public async Task should_invoke_the_message_as_the_system_for_the_company()
    {
        var companyId = new CompanyId(Guid.CreateVersion7());

        await _bus.InvokeAsSystem(companyId, new SomeCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(companyId.ToTenantId(), Options.TenantId);
        Assert.Equal(SystemCaller.Value, Options.Headers[SystemCaller.Header]);
    }

    [Fact]
    public async Task should_invoke_the_message_as_the_system_and_not_for_the_company_of_the_calling_handler()
    {
        await _bus.InvokeAsSystemWithoutCompany(new SomeCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(TenantIds.WithoutCompany, Options.TenantId);
        Assert.Equal(SystemCaller.Value, Options.Headers[SystemCaller.Header]);
    }

    private sealed record SomeCommand;

    public class RecordingBus : DispatchProxy
    {
        public DeliveryOptions? Options { get; private set; }

        protected override object Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            Options = args!.OfType<DeliveryOptions>().Single();
            return Task.CompletedTask;
        }
    }
}
