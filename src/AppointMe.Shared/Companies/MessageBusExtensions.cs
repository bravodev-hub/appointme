using AppointMe.Shared.Authorization.Principals;
using Wolverine;

namespace AppointMe.Shared.Companies;

public static class MessageBusExtensions
{
    extension(IMessageBus bus)
    {
        /// <summary>Runs the message as the system for the company. For code without a user only.</summary>
        public Task InvokeAsSystem(CompanyId companyId, object message,
            CancellationToken cancellationToken = default)
        {
            return bus.InvokeAsync(message, SystemOptions(companyId), cancellationToken);
        }

        /// <summary>Runs the message as the system for the company. For code without a user only.</summary>
        public Task<T> InvokeAsSystem<T>(CompanyId companyId, object message,
            CancellationToken cancellationToken = default)
        {
            return bus.InvokeAsync<T>(message, SystemOptions(companyId), cancellationToken);
        }

        public Task InvokeAsSystem(Guid companyId, object message,
            CancellationToken cancellationToken = default)
        {
            return bus.InvokeAsSystem(new CompanyId(companyId), message, cancellationToken);
        }

        public Task<T> InvokeAsSystem<T>(Guid companyId, object message,
            CancellationToken cancellationToken = default)
        {
            return bus.InvokeAsSystem<T>(new CompanyId(companyId), message, cancellationToken);
        }

        /// <summary>Runs the message as the system, with no company. For code without a user only.</summary>
        public Task InvokeAsSystemWithoutCompany(object message, CancellationToken cancellationToken = default)
        {
            return bus.InvokeAsync(message, SystemOptions(companyId: null), cancellationToken);
        }

        /// <summary>
        /// Runs the message on every node, as the system for the company. A node can miss it. For code without a user only.
        /// </summary>
        public ValueTask BroadcastAsSystem(CompanyId companyId, object message)
        {
            return bus.BroadcastToAllNodesAsync(message, SystemOptions(companyId));
        }
    }

    private static DeliveryOptions SystemOptions(CompanyId? companyId)
    {
        // Wolverine fills in a missing tenant id from the calling handler, so "no company" is said explicitly.
        var options = new DeliveryOptions
        {
            TenantId = companyId?.ToTenantId() ?? TenantIds.WithoutCompany
        };
        return options.WithHeader(SystemCaller.Header, SystemCaller.Value);
    }
}
