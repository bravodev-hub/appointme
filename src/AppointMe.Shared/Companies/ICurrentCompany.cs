namespace AppointMe.Shared.Companies;

public interface ICurrentCompany
{
    CompanyResolution Resolution { get; }
    IDisposable Change(CompanyResolution resolution);
}
