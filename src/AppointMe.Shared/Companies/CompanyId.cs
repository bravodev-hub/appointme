using AppointMe.Shared.Domain;

namespace AppointMe.Shared.Companies;

public readonly record struct CompanyId(Guid Value) : IId
{
    public static string Prefix => "com";
}
