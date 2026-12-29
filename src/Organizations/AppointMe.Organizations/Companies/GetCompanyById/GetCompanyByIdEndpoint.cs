namespace AppointMe.Organizations.Companies.GetCompanyById;

internal sealed class GetCompanyByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/companies/{id}", GetCompanyById).WithName(nameof(GetCompanyById)).WithoutCompany();
    }

    internal static async Task<CompanyDto> GetCompanyById(
        ResourceId<CompanyId> id,
        IMessageBus bus,
        CancellationToken cancellationToken
    )
    {
        return await bus.InvokeAsync<CompanyDto>(new GetCompanyByIdQuery { CompanyId = id }, cancellationToken);
    }
}
