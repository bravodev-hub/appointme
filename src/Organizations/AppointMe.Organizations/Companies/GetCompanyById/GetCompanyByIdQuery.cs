namespace AppointMe.Organizations.Companies.GetCompanyById;

public sealed record GetCompanyByIdQuery
{
    public required CompanyId CompanyId { get; init; }
}
