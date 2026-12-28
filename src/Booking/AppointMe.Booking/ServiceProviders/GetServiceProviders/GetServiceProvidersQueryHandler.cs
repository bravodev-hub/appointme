using AppointMe.Booking.Appointments;
using AppointMe.Booking.ServiceProviders.Database;

namespace AppointMe.Booking.ServiceProviders.GetServiceProviders;

public sealed class GetServiceProvidersQueryHandler(ServiceProvidersRepository repository)
{
    public async Task<GetServiceProvidersResponse> HandleAsync(
        GetServiceProvidersQuery query,
        CompanyId companyId,
        Principal principal,
        CancellationToken cancellationToken
    )
    {
        principal.Require(AppointmentPermissions.View);

        var providers = await repository.GetAll(companyId, cancellationToken);
        return new GetServiceProvidersResponse
        {
            ServiceProviders = [.. providers.Select(provider => provider.Enrich())],
        };
    }
}
