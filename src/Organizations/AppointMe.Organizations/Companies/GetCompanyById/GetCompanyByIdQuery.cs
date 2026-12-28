namespace AppointMe.Organizations.Companies.GetCompanyById;

public sealed record GetCompanyByIdQuery
{
    public required Guid CompanyId { get; init; }
}
