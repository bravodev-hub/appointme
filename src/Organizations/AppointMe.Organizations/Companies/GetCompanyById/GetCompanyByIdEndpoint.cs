namespace AppointMe.Organizations.Companies.GetCompanyById;

internal sealed class GetCompanyByIdEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder.MapGet("/companies/{id:guid}", GetCompany).WithName(nameof(GetCompany)).WithoutCompany();
    }

    internal static async Task<CompanyDto> GetCompany(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        return await bus.InvokeAsync<CompanyDto>(new GetCompanyByIdQuery { CompanyId = id }, cancellationToken);
    }
}
