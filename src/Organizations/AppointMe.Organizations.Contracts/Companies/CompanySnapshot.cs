namespace AppointMe.Organizations.Contracts.Companies;

public sealed record CompanySnapshot(Guid CompanyId, string Name, string TimeZone);
