using AppointMe.Shared.Authorization.Principals;
using Wolverine;

namespace AppointMe.Shared.Companies;

public static class CascadingMessageExtensions
{
    /// <summary>Runs the message as the system, for the company of the handler that sends it.</summary>
    public static DeliveryMessage<T> AsSystem<T>(this T message)
    {
        return message.WithDeliveryOptions(new DeliveryOptions()).WithSystemCaller();
    }

    public static DeliveryMessage<T> AsSystem<T>(this T message, CompanyId companyId)
    {
        return message.WithTenantId(companyId.ToTenantId()).WithSystemCaller();
    }

    public static DeliveryMessage<T> AsSystem<T>(this DeliveryMessage<T> message, CompanyId companyId)
    {
        return message.WithTenantId(companyId.ToTenantId()).WithSystemCaller();
    }

    public static DeliveryMessage<T> AsSystem<T>(this T message, Guid companyId)
    {
        return message.AsSystem(new CompanyId(companyId));
    }

    public static DeliveryMessage<T> AsSystem<T>(this DeliveryMessage<T> message, Guid companyId)
    {
        return message.AsSystem(new CompanyId(companyId));
    }

    private static DeliveryMessage<T> WithSystemCaller<T>(this DeliveryMessage<T> message)
    {
        message.Options.WithHeader(SystemCaller.Header, SystemCaller.Value);
        return message;
    }
}
