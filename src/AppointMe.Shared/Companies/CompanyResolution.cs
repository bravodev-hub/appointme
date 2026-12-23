namespace AppointMe.Shared.Companies;

public sealed record ResolvedCompany(CompanyId CompanyId);

public sealed record WithoutCompany;

public sealed record UnresolvedCompany;

public readonly union CompanyResolution(ResolvedCompany, WithoutCompany, UnresolvedCompany);
