namespace AppointMe.Organizations.Companies;

public sealed record CompanyDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string TimeZone { get; init; }
}
